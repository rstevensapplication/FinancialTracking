using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Models.Database;
using FinancialTrackingAPI.Models.DTOs;
using FinancialTrackingAPI.Services;
using Microsoft.EntityFrameworkCore;

namespace FinancialTrackingAPITests.Services
{
    public class ExpenseHandlerTests : IDisposable
    {
        private readonly TestDatabase _db = new();

        public void Dispose() => _db.Dispose();

        private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

        private static ExpenseEntryDto CreateDto(BudgetCategory category = BudgetCategory.Bill, string name = "Power", decimal amount = 90.5M, DateOnly? date = null) => new()
        {
            Category = category,
            Name = name,
            Description = "desc",
            Amount = amount,
            EntryDate = date
        };

        private async Task<Expense> SeedExpenseAsync(BudgetCategory category, string name, long cents, DateOnly date)
        {
            var expense = new Expense { Category = category, Name = name, Description = "", AmountCents = cents, EntryDate = date };
            using var context = _db.CreateContext();
            context.Expenses.Add(expense);
            await context.SaveChangesAsync();
            return expense;
        }

        private async Task<BudgetedExpense> SeedSubscriptionAsync(int? day, DateOnly? start, string name = "Netflix", long cents = 1_599, BudgetCategory category = BudgetCategory.Subscription, params DateOnly[] existingCharges)
        {
            var subscription = new BudgetedExpense { Category = category, Name = name, AmountCents = cents, AutomaticApplicationDay = day, AutomaticApplicationStart = start };
            foreach (var date in existingCharges)
                subscription.Expenses.Add(new Expense { Category = category, Name = name, Description = "", AmountCents = cents, EntryDate = date });
            using var context = _db.CreateContext();
            context.Budget.Add(subscription);
            await context.SaveChangesAsync();
            return subscription;
        }

        private async Task ApplyAsync()
        {
            using var context = _db.CreateContext();
            await new ExpenseHandler(context).ApplyAutomaticExpensesAsync(CancellationToken.None);
        }

        private List<DateOnly> ChargeDates(Guid subscriptionId)
        {
            using var context = _db.CreateContext();
            return context.Expenses.Where(e => e.BudgetedExpenseId == subscriptionId).Select(e => e.EntryDate).AsEnumerable().Order().ToList();
        }

        /// <summary>
        /// One charge per calendar month on the subscription's day (the last day of shorter months), from the start date through today.
        /// Worked out per month rather than stepping from one charge to the next, so it's independent of the handler's logic.
        /// </summary>
        private static List<DateOnly> ExpectedCharges(int day, DateOnly start, DateOnly today)
        {
            var result = new List<DateOnly>();
            for (var month = new DateOnly(start.Year, start.Month, 1); month <= today; month = month.AddMonths(1))
            {
                var charge = new DateOnly(month.Year, month.Month, Math.Min(day, DateTime.DaysInMonth(month.Year, month.Month)));
                if (charge >= start && charge <= today) result.Add(charge);
            }
            return result;
        }


        [Theory]
        [InlineData(1)]
        [InlineData(15)]
        [InlineData(28)]
        [InlineData(29)]
        [InlineData(30)]
        [InlineData(31)]
        public async Task ApplyAutomaticExpensesAsync_ChargesEveryMonthSinceStart(int day)
        {
            var start = new DateOnly(2024, 1, 1); // covers a leap February (2024) and normal ones
            var subscription = await SeedSubscriptionAsync(day, start);

            await ApplyAsync();

            var charges = ChargeDates(subscription.Id);
            Assert.Multiple(
                () => Assert.Equal(ExpectedCharges(day, start, Today), charges),
                () => Assert.Contains(new DateOnly(2024, 2, Math.Min(day, 29)), charges),
                () => Assert.Contains(new DateOnly(2025, 2, Math.Min(day, 28)), charges));
        }

        [Fact]
        public async Task ApplyAutomaticExpensesAsync_StartAfterChargeDay_StartsNextMonth()
        {
            var subscription = await SeedSubscriptionAsync(15, new DateOnly(2025, 1, 20));

            await ApplyAsync();

            Assert.Equal(new DateOnly(2025, 2, 15), ChargeDates(subscription.Id).First());
        }

        [Fact]
        public async Task ApplyAutomaticExpensesAsync_StartOnChargeDay_ChargesThatDay()
        {
            var subscription = await SeedSubscriptionAsync(15, new DateOnly(2025, 1, 15));

            await ApplyAsync();

            Assert.Equal(new DateOnly(2025, 1, 15), ChargeDates(subscription.Id).First());
        }

        [Fact]
        public async Task ApplyAutomaticExpensesAsync_DueToday_ChargesToday()
        {
            var subscription = await SeedSubscriptionAsync(Today.Day, Today);

            await ApplyAsync();

            Assert.Equal([Today], ChargeDates(subscription.Id));
        }

        [Fact]
        public async Task ApplyAutomaticExpensesAsync_StartInFuture_ChargesNothing()
        {
            var subscription = await SeedSubscriptionAsync(Today.Day, Today.AddDays(1));

            await ApplyAsync();

            Assert.Empty(ChargeDates(subscription.Id));
        }

        [Fact]
        public async Task ApplyAutomaticExpensesAsync_WithoutStart_ChargesOnlyLatestOccurrence()
        {
            var subscription = await SeedSubscriptionAsync(1, null);

            await ApplyAsync();

            Assert.Equal([new DateOnly(Today.Year, Today.Month, 1)], ChargeDates(subscription.Id));
        }

        [Fact]
        public async Task ApplyAutomaticExpensesAsync_ContinuesFromLatestExistingCharge()
        {
            // an existing charge moved before the usual day still gets that month's regular charge
            var start = new DateOnly(2025, 1, 1);
            var edited = new DateOnly(2025, 1, 10);
            var subscription = await SeedSubscriptionAsync(15, start, existingCharges: edited);

            await ApplyAsync();

            Assert.Equal([edited, .. ExpectedCharges(15, start, Today)], ChargeDates(subscription.Id));
        }

        [Fact]
        public async Task ApplyAutomaticExpensesAsync_RunTwice_DoesNotDuplicate()
        {
            var start = new DateOnly(2025, 6, 1);
            var subscription = await SeedSubscriptionAsync(31, start);

            await ApplyAsync();
            await ApplyAsync();

            Assert.Equal(ExpectedCharges(31, start, Today), ChargeDates(subscription.Id));
        }

        [Fact]
        public async Task ApplyAutomaticExpensesAsync_CopiesSubscriptionValuesAndLinksCharge()
        {
            var subscription = await SeedSubscriptionAsync(1, new DateOnly(Today.Year, Today.Month, 1), "Spotify", 1_099);

            await ApplyAsync();

            using var context = _db.CreateContext();
            var charge = await context.Expenses.SingleAsync();
            Assert.Multiple(
                () => Assert.Equal(subscription.Id, charge.BudgetedExpenseId),
                () => Assert.Equal(BudgetCategory.Subscription, charge.Category),
                () => Assert.Equal("Spotify", charge.Name),
                () => Assert.Equal(1_099, charge.AmountCents),
                () => Assert.Equal("Automatically applied subscription", charge.Description));
        }

        [Fact]
        public async Task ApplyAutomaticExpensesAsync_IgnoresNonAutomaticAndNonSubscriptions()
        {
            var start = new DateOnly(2025, 1, 1);
            await SeedSubscriptionAsync(null, start, "Manual");
            await SeedSubscriptionAsync(1, start, "Power", category: BudgetCategory.Bill);

            await ApplyAsync();

            using var context = _db.CreateContext();
            Assert.False(context.Expenses.Any());
        }

        [Fact]
        public async Task ApplyAutomaticExpensesAsync_HandlesSeveralSubscriptions()
        {
            var start = new DateOnly(2025, 3, 1);
            var netflix = await SeedSubscriptionAsync(5, start, "Netflix");
            var spotify = await SeedSubscriptionAsync(20, start, "Spotify");

            await ApplyAsync();

            Assert.Multiple(
                () => Assert.Equal(ExpectedCharges(5, start, Today), ChargeDates(netflix.Id)),
                () => Assert.Equal(ExpectedCharges(20, start, Today), ChargeDates(spotify.Id)));
        }


        [Fact]
        public async Task BulkAddAsync_StoresAllAndReturnsSavedValues()
        {
            var dtos = new List<ExpenseEntryDto>
            {
                CreateDto(BudgetCategory.Bill, "Power", 90.5M, new DateOnly(2026, 1, 5)),
                CreateDto(BudgetCategory.Emergency, "Car", 1200M, new DateOnly(2026, 1, 6)),
            };

            List<ExpenseEntryDto> result;
            using (var context = _db.CreateContext())
                result = await new ExpenseHandler(context).BulkAddAsync(dtos, CancellationToken.None);

            using (var context = _db.CreateContext())
            {
                var stored = await context.Expenses.OrderBy(e => e.EntryDate).ToListAsync();
                Assert.Multiple(
                    () => Assert.Equal([9_050, 120_000], stored.Select(e => e.AmountCents)),
                    () => Assert.Equal([BudgetCategory.Bill, BudgetCategory.Emergency], stored.Select(e => e.Category)),
                    () => Assert.All(stored, e => Assert.NotEqual(Guid.Empty, e.Id)),
                    () => Assert.All(stored, e => Assert.Null(e.BudgetedExpenseId)),
                    () => Assert.Equivalent(stored.Select(e => new ExpenseEntryDto { Id = e.Id, Category = e.Category, Name = e.Name, Description = e.Description, Amount = e.AmountCents / 100M, EntryDate = e.EntryDate }), result, strict: true));
            }
        }

        [Fact]
        public async Task BulkAddAsync_WithoutDate_UsesToday()
        {
            using (var context = _db.CreateContext())
                await new ExpenseHandler(context).BulkAddAsync([CreateDto(date: null)], CancellationToken.None);

            using (var context = _db.CreateContext())
                Assert.Equal(Today, (await context.Expenses.SingleAsync()).EntryDate);
        }

        [Fact]
        public async Task BulkAddAsync_IgnoresClientSuppliedId()
        {
            var existing = await SeedExpenseAsync(BudgetCategory.Bill, "Water", 100, new DateOnly(2026, 1, 1));
            var dto = CreateDto(date: new DateOnly(2026, 1, 2));
            dto.Id = existing.Id;

            List<ExpenseEntryDto> result;
            using (var context = _db.CreateContext())
                result = await new ExpenseHandler(context).BulkAddAsync([dto], CancellationToken.None);

            using (var context = _db.CreateContext())
                Assert.Multiple(
                    () => Assert.NotEqual(existing.Id, Assert.Single(result).Id),
                    () => Assert.Equal(2, context.Expenses.Count()));
        }

        [Fact]
        public async Task BulkAddAsync_WithOneInvalidAmount_SavesNothing()
        {
            using (var context = _db.CreateContext())
                await Assert.ThrowsAsync<ArgumentException>(() => new ExpenseHandler(context).BulkAddAsync([CreateDto(amount: 1M), CreateDto(amount: 1.005M)], CancellationToken.None));

            using (var context = _db.CreateContext())
                Assert.False(context.Expenses.Any());
        }

        [Fact]
        public async Task BulkAddAsync_WithAmountTooLargeForCents_Throws()
        {
            using var context = _db.CreateContext();
            await Assert.ThrowsAsync<ArgumentException>(() => new ExpenseHandler(context).BulkAddAsync([CreateDto(amount: 92233720368547759M)], CancellationToken.None));
        }

        [Fact]
        public async Task BulkAddAsync_AllowsNegativeAmounts()
        {
            using (var context = _db.CreateContext())
                await new ExpenseHandler(context).BulkAddAsync([CreateDto(amount: -12.34M)], CancellationToken.None);

            using (var context = _db.CreateContext())
                Assert.Equal(-1_234, (await context.Expenses.SingleAsync()).AmountCents);
        }


        [Fact]
        public async Task UpdateAsync_UpdatesValuesAndKeepsSubscriptionLink()
        {
            var subscription = await SeedSubscriptionAsync(1, new DateOnly(2026, 1, 1), existingCharges: new DateOnly(2026, 1, 1));
            Guid chargeId;
            using (var context = _db.CreateContext())
                chargeId = (await context.Expenses.SingleAsync()).Id;

            var dto = CreateDto(BudgetCategory.Subscription, "Netflix", 17.99M, new DateOnly(2026, 1, 3));
            dto.Id = chargeId;
            dto.Description = "price rise";
            using (var context = _db.CreateContext())
                await new ExpenseHandler(context).UpdateAsync(dto, CancellationToken.None);

            using (var context = _db.CreateContext())
            {
                var stored = await context.Expenses.SingleAsync();
                Assert.Multiple(
                    () => Assert.Equal(1_799, stored.AmountCents),
                    () => Assert.Equal(new DateOnly(2026, 1, 3), stored.EntryDate),
                    () => Assert.Equal("price rise", stored.Description),
                    () => Assert.Equal(subscription.Id, stored.BudgetedExpenseId));
            }
        }

        [Fact]
        public async Task UpdateAsync_WhenMissing_ThrowsKeyNotFound()
        {
            var dto = CreateDto(date: Today);
            dto.Id = Guid.NewGuid();
            using var context = _db.CreateContext();
            await Assert.ThrowsAsync<KeyNotFoundException>(() => new ExpenseHandler(context).UpdateAsync(dto, CancellationToken.None));
        }

        [Fact]
        public async Task UpdateAsync_WithMoreThanTwoDecimals_ThrowsAndKeepsValue()
        {
            var existing = await SeedExpenseAsync(BudgetCategory.Bill, "Power", 100, Today);
            var dto = CreateDto(amount: 1.005M, date: Today);
            dto.Id = existing.Id;

            using (var context = _db.CreateContext())
                await Assert.ThrowsAsync<ArgumentException>(() => new ExpenseHandler(context).UpdateAsync(dto, CancellationToken.None));

            using (var context = _db.CreateContext())
                Assert.Equal(100, (await context.Expenses.SingleAsync()).AmountCents);
        }


        [Fact]
        public async Task DeleteAsync_RemovesExpense()
        {
            var keep = await SeedExpenseAsync(BudgetCategory.Bill, "Water", 1, Today);
            var remove = await SeedExpenseAsync(BudgetCategory.Bill, "Power", 1, Today);

            using (var context = _db.CreateContext())
                await new ExpenseHandler(context).DeleteAsync(remove.Id, CancellationToken.None);

            using (var context = _db.CreateContext())
                Assert.Equal(keep.Id, (await context.Expenses.SingleAsync()).Id);
        }

        [Fact]
        public async Task DeleteAsync_WhenMissing_ThrowsKeyNotFound()
        {
            using var context = _db.CreateContext();
            await Assert.ThrowsAsync<KeyNotFoundException>(() => new ExpenseHandler(context).DeleteAsync(Guid.NewGuid(), CancellationToken.None));
        }


        [Theory]
        [InlineData("id", new[] { "PowerJan" })]
        [InlineData("start", new[] { "PowerFeb", "NetflixFeb", "PowerMar" })]
        [InlineData("end", new[] { "PowerJan", "PowerFeb", "NetflixFeb" })]
        [InlineData("range", new[] { "PowerFeb", "NetflixFeb" })]
        [InlineData("category", new[] { "NetflixFeb" })]
        [InlineData("name", new[] { "PowerJan", "PowerFeb", "PowerMar" })]
        [InlineData("name+range", new[] { "PowerFeb" })]
        public async Task SearchAsync_FiltersOnEveryCriterion(string criteria, string[] expected)
        {
            var seeded = new Dictionary<string, Expense>
            {
                ["PowerJan"] = await SeedExpenseAsync(BudgetCategory.Bill, "Power", 1, new DateOnly(2026, 1, 31)),
                ["PowerFeb"] = await SeedExpenseAsync(BudgetCategory.Bill, "Power", 2, new DateOnly(2026, 2, 1)),
                ["NetflixFeb"] = await SeedExpenseAsync(BudgetCategory.Subscription, "Netflix", 3, new DateOnly(2026, 2, 28)),
                ["PowerMar"] = await SeedExpenseAsync(BudgetCategory.Bill, "Power", 4, new DateOnly(2026, 3, 1)),
            };
            Guid? id = criteria == "id" ? seeded["PowerJan"].Id : null;
            DateOnly? start = criteria is "start" or "range" or "name+range" ? new DateOnly(2026, 2, 1) : null; // inclusive
            DateOnly? end = criteria is "end" or "range" or "name+range" ? new DateOnly(2026, 2, 28) : null;   // inclusive
            BudgetCategory? category = criteria == "category" ? BudgetCategory.Subscription : null;
            string? name = criteria is "name" or "name+range" ? "Power" : null;

            using var context = _db.CreateContext();
            var result = await new ExpenseHandler(context).SearchAsync(id, start, end, category, name, CancellationToken.None);

            Assert.Equal(expected.Select(k => seeded[k].Id).Order(), result.Select(r => r.Id).Order());
        }

        [Fact]
        public async Task SearchAsync_ConvertsToDto()
        {
            var expense = await SeedExpenseAsync(BudgetCategory.Bill, "Power", 9_050, new DateOnly(2026, 1, 5));

            using var context = _db.CreateContext();
            var result = await new ExpenseHandler(context).SearchAsync(expense.Id, null, null, null, null, CancellationToken.None);

            Assert.Equivalent(new[] { new ExpenseEntryDto { Id = expense.Id, Category = BudgetCategory.Bill, Name = "Power", Description = "", Amount = 90.5M, EntryDate = new DateOnly(2026, 1, 5) } }, result, strict: true);
        }


        [Fact]
        public async Task GetRecentCategoryNamesAsync_ReturnsDistinctNamesSinceStart()
        {
            var start = new DateOnly(2026, 2, 1);
            await SeedExpenseAsync(BudgetCategory.Bill, "Water", 1, start.AddDays(-1)); // too old
            await SeedExpenseAsync(BudgetCategory.Bill, "Power", 1, start);            // inclusive
            await SeedExpenseAsync(BudgetCategory.Bill, "Power", 1, start.AddDays(5));
            await SeedExpenseAsync(BudgetCategory.Subscription, "Netflix", 1, start.AddDays(5));

            using var context = _db.CreateContext();
            var result = await new ExpenseHandler(context).GetRecentCategoryNamesAsync(start, CancellationToken.None);

            Assert.Multiple(
                () => Assert.Equivalent(new[] { BudgetCategory.Bill, BudgetCategory.Subscription }, result.Keys, strict: true),
                () => Assert.Equal(["Power"], result[BudgetCategory.Bill]),
                () => Assert.Equal(["Netflix"], result[BudgetCategory.Subscription]));
        }
    }
}
