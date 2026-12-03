using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Models.Database;
using FinancialTrackingAPI.Models.DTOs;
using FinancialTrackingAPI.Services;
using FinancialTrackingAPI.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FinancialTrackingAPITests.Services
{
    public class BudgetHandlerTests : IDisposable
    {
        private readonly TestDatabase _db = new();
        // multiplier 1.2, minimum emergency 20%
        private readonly IOptions<FinancialTrackingOptions> _options = Options.Create(Helper.GetDefaultTestOptions());

        public void Dispose() => _db.Dispose();

        private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

        private static ProjectedExpenseDto CreateDto(BudgetCategory category = BudgetCategory.Bill, string name = "Power", decimal amount = 100.25M, int? day = null, DateOnly? start = null) => new()
        {
            Category = category,
            Name = name,
            Amount = amount,
            AutomaticApplicationDay = day,
            AutomaticApplicationStart = start
        };

        private async Task<BudgetedExpense> SeedAsync(BudgetedExpense item)
        {
            using var context = _db.CreateContext();
            context.Budget.Add(item);
            await context.SaveChangesAsync();
            return item;
        }


        [Fact]
        public async Task AddAsync_StoresValuesInCents()
        {
            Guid id;
            using (var context = _db.CreateContext())
                id = await new BudgetHandler(context, _options).AddAsync(CreateDto(amount: 100.25M), CancellationToken.None);

            using (var context = _db.CreateContext())
            {
                var stored = await context.Budget.SingleAsync();
                Assert.Multiple(
                    () => Assert.Equal(id, stored.Id),
                    () => Assert.NotEqual(Guid.Empty, stored.Id),
                    () => Assert.Equal(BudgetCategory.Bill, stored.Category),
                    () => Assert.Equal("Power", stored.Name),
                    () => Assert.Equal(10_025, stored.AmountCents),
                    () => Assert.Null(stored.AutomaticApplicationDay),
                    () => Assert.Null(stored.AutomaticApplicationStart));
            }
        }

        [Fact]
        public async Task AddAsync_IgnoresClientSuppliedId()
        {
            var existing = await SeedAsync(new BudgetedExpense { Category = BudgetCategory.Bill, Name = "Water", AmountCents = 100 });
            var dto = CreateDto();
            dto.Id = existing.Id;

            Guid id;
            using (var context = _db.CreateContext())
                id = await new BudgetHandler(context, _options).AddAsync(dto, CancellationToken.None);

            using (var context = _db.CreateContext())
                Assert.Multiple(
                    () => Assert.NotEqual(existing.Id, id),
                    () => Assert.Equal(2, context.Budget.Count()));
        }

        [Fact]
        public async Task AddAsync_WithAutomaticDayAndNoStart_StartsToday()
        {
            using (var context = _db.CreateContext())
                await new BudgetHandler(context, _options).AddAsync(CreateDto(BudgetCategory.Subscription, "Netflix", 15.99M, day: 5), CancellationToken.None);

            using (var context = _db.CreateContext())
            {
                var stored = await context.Budget.SingleAsync();
                Assert.Multiple(
                    () => Assert.Equal(5, stored.AutomaticApplicationDay),
                    () => Assert.Equal(Today, stored.AutomaticApplicationStart));
            }
        }

        [Fact]
        public async Task AddAsync_WithExplicitStart_KeepsIt()
        {
            var start = new DateOnly(2025, 6, 1);
            using (var context = _db.CreateContext())
                await new BudgetHandler(context, _options).AddAsync(CreateDto(BudgetCategory.Subscription, "Netflix", 15.99M, day: 5, start: start), CancellationToken.None);

            using (var context = _db.CreateContext())
                Assert.Equal(start, (await context.Budget.SingleAsync()).AutomaticApplicationStart);
        }

        [Fact]
        public async Task AddAsync_WithMoreThanTwoDecimals_Throws()
        {
            using var context = _db.CreateContext();
            var ex = await Assert.ThrowsAsync<ArgumentException>(() => new BudgetHandler(context, _options).AddAsync(CreateDto(amount: 1.005M), CancellationToken.None));
            Assert.False(context.Budget.Any());
        }

        [Fact]
        public async Task AddAsync_WithAmountTooLargeForCents_Throws()
        {
            using var context = _db.CreateContext();
            await Assert.ThrowsAsync<ArgumentException>(() => new BudgetHandler(context, _options).AddAsync(CreateDto(amount: 92233720368547759M), CancellationToken.None));
        }

        [Fact]
        public async Task AddAsync_WithNullCategory_Throws()
        {
            var dto = CreateDto();
            dto.Category = null;
            using var context = _db.CreateContext();
            await Assert.ThrowsAsync<ArgumentException>(() => new BudgetHandler(context, _options).AddAsync(dto, CancellationToken.None));
        }


        [Fact]
        public async Task GetAsync_ReturnsAllConvertedToDollars()
        {
            var start = new DateOnly(2026, 1, 1);
            var netflix = await SeedAsync(new BudgetedExpense { Category = BudgetCategory.Subscription, Name = "Netflix", AmountCents = 1_599, AutomaticApplicationDay = 3, AutomaticApplicationStart = start });
            var power = await SeedAsync(new BudgetedExpense { Category = BudgetCategory.Bill, Name = "Power", AmountCents = 10_000 });

            using var context = _db.CreateContext();
            var result = await new BudgetHandler(context, _options).GetAsync(CancellationToken.None);

            Assert.Equivalent(new[]
            {
                new ProjectedExpenseDto { Id = netflix.Id, Category = BudgetCategory.Subscription, Name = "Netflix", Amount = 15.99M, AutomaticApplicationDay = 3, AutomaticApplicationStart = start },
                new ProjectedExpenseDto { Id = power.Id, Category = BudgetCategory.Bill, Name = "Power", Amount = 100M },
            }, result, strict: true);
        }

        [Fact]
        public async Task GetCategoryNamesAsync_GroupsDistinctNamesByCategory()
        {
            await SeedAsync(new BudgetedExpense { Category = BudgetCategory.Subscription, Name = "Netflix", AmountCents = 1 });
            await SeedAsync(new BudgetedExpense { Category = BudgetCategory.Subscription, Name = "Netflix", AmountCents = 2 });
            await SeedAsync(new BudgetedExpense { Category = BudgetCategory.Subscription, Name = "Spotify", AmountCents = 3 });
            await SeedAsync(new BudgetedExpense { Category = BudgetCategory.Bill, Name = "Power", AmountCents = 4 });

            using var context = _db.CreateContext();
            var result = await new BudgetHandler(context, _options).GetCategoryNamesAsync(CancellationToken.None);

            Assert.Multiple(
                () => Assert.Equivalent(new[] { BudgetCategory.Bill, BudgetCategory.Subscription }, result.Keys, strict: true),
                () => Assert.Equal(["Netflix", "Spotify"], result[BudgetCategory.Subscription].Order()),
                () => Assert.Equal(["Power"], result[BudgetCategory.Bill]));
        }

        [Fact]
        public async Task GetCategoryNamesAsync_WhenEmpty_ReturnsEmpty()
        {
            using var context = _db.CreateContext();
            Assert.Empty(await new BudgetHandler(context, _options).GetCategoryNamesAsync(CancellationToken.None));
        }


        [Fact]
        public async Task UpdateAsync_UpdatesValues()
        {
            var existing = await SeedAsync(new BudgetedExpense { Category = BudgetCategory.Bill, Name = "Power", AmountCents = 100 });
            var dto = CreateDto(BudgetCategory.Subscription, "Netflix", 15.99M, day: 20);
            dto.Id = existing.Id;

            using (var context = _db.CreateContext())
                await new BudgetHandler(context, _options).UpdateAsync(dto, CancellationToken.None);

            using (var context = _db.CreateContext())
            {
                var stored = await context.Budget.SingleAsync();
                Assert.Multiple(
                    () => Assert.Equal(BudgetCategory.Subscription, stored.Category),
                    () => Assert.Equal("Netflix", stored.Name),
                    () => Assert.Equal(1_599, stored.AmountCents),
                    () => Assert.Equal(20, stored.AutomaticApplicationDay));
            }
        }

        [Fact]
        public async Task UpdateAsync_KeepsExistingAutomaticApplicationStart()
        {
            var start = new DateOnly(2025, 1, 1);
            var existing = await SeedAsync(new BudgetedExpense { Category = BudgetCategory.Subscription, Name = "Netflix", AmountCents = 100, AutomaticApplicationDay = 5, AutomaticApplicationStart = start });
            var dto = CreateDto(BudgetCategory.Subscription, "Netflix", 2M, day: 5, start: new DateOnly(2026, 6, 1));
            dto.Id = existing.Id;

            using (var context = _db.CreateContext())
                await new BudgetHandler(context, _options).UpdateAsync(dto, CancellationToken.None);

            using (var context = _db.CreateContext())
                Assert.Equal(start, (await context.Budget.SingleAsync()).AutomaticApplicationStart);
        }

        [Fact]
        public async Task UpdateAsync_WhenMissing_ThrowsKeyNotFound()
        {
            var dto = CreateDto();
            dto.Id = Guid.NewGuid();
            using var context = _db.CreateContext();
            await Assert.ThrowsAsync<KeyNotFoundException>(() => new BudgetHandler(context, _options).UpdateAsync(dto, CancellationToken.None));
        }

        [Fact]
        public async Task UpdateAsync_WithMoreThanTwoDecimals_ThrowsAndKeepsValue()
        {
            var existing = await SeedAsync(new BudgetedExpense { Category = BudgetCategory.Bill, Name = "Power", AmountCents = 100 });
            var dto = CreateDto(amount: 1.005M);
            dto.Id = existing.Id;

            using (var context = _db.CreateContext())
                await Assert.ThrowsAsync<ArgumentException>(() => new BudgetHandler(context, _options).UpdateAsync(dto, CancellationToken.None));

            using (var context = _db.CreateContext())
                Assert.Equal(100, (await context.Budget.SingleAsync()).AmountCents);
        }


        [Fact]
        public async Task DeleteAsync_RemovesItem()
        {
            var keep = await SeedAsync(new BudgetedExpense { Category = BudgetCategory.Bill, Name = "Water", AmountCents = 1 });
            var remove = await SeedAsync(new BudgetedExpense { Category = BudgetCategory.Bill, Name = "Power", AmountCents = 1 });

            using (var context = _db.CreateContext())
                await new BudgetHandler(context, _options).DeleteAsync(remove.Id, CancellationToken.None);

            using (var context = _db.CreateContext())
                Assert.Equal(keep.Id, (await context.Budget.SingleAsync()).Id);
        }

        [Fact]
        public async Task DeleteAsync_WithAppliedExpenses_KeepsExpenses()
        {
            var subscription = new BudgetedExpense { Category = BudgetCategory.Subscription, Name = "Netflix", AmountCents = 1_599, AutomaticApplicationDay = 1 };
            subscription.Expenses.Add(new Expense { Category = BudgetCategory.Subscription, Name = "Netflix", Description = "", AmountCents = 1_599, EntryDate = new DateOnly(2026, 1, 1) });
            await SeedAsync(subscription);

            using (var context = _db.CreateContext())
                await new BudgetHandler(context, _options).DeleteAsync(subscription.Id, CancellationToken.None);

            using (var context = _db.CreateContext())
                Assert.Multiple(
                    () => Assert.False(context.Budget.Any()),
                    () => Assert.Null(context.Expenses.Single().BudgetedExpenseId));
        }

        [Fact]
        public async Task DeleteAsync_WhenMissing_ThrowsKeyNotFound()
        {
            using var context = _db.CreateContext();
            await Assert.ThrowsAsync<KeyNotFoundException>(() => new BudgetHandler(context, _options).DeleteAsync(Guid.NewGuid(), CancellationToken.None));
        }


        private const string EmergencyName = "Allocated Emergency Expenses";

        private async Task SeedExpensesAsync(params (BudgetCategory category, string name, long cents, DateOnly date)[] expenses)
        {
            using var context = _db.CreateContext();
            foreach (var (category, name, cents, date) in expenses)
                context.Expenses.Add(new Expense { Category = category, Name = name, Description = "", AmountCents = cents, EntryDate = date });
            await context.SaveChangesAsync();
        }

        private async Task<List<ProjectedExpenseDto>> GetSuggestedAsync(DateOnly start, DateOnly end)
        {
            using var context = _db.CreateContext();
            return await new BudgetHandler(context, _options).GetSuggestedAsync(start, end, CancellationToken.None);
        }

        private static ProjectedExpenseDto Suggestion(BudgetCategory category, string name, decimal amount)
            => new() { Category = category, Name = name, Amount = amount };

        [Fact]
        public async Task GetSuggestedAsync_AveragesEachNameOverTheWholeWindowTimesMultiplier()
        {
            await SeedExpensesAsync(
                (BudgetCategory.Bill, "Power", 10_000, new(2025, 1, 1)),
                (BudgetCategory.Bill, "Power", 14_000, new(2025, 3, 15)),
                (BudgetCategory.Bill, "Water", 1_000, new(2025, 12, 31)),
                (BudgetCategory.Subscription, "Netflix", 6_000, new(2025, 6, 1)),
                // outside the window
                (BudgetCategory.Bill, "Power", 99_999, new(2024, 12, 31)),
                (BudgetCategory.Bill, "Power", 99_999, new(2026, 1, 1)));

            var result = await GetSuggestedAsync(new(2025, 1, 1), new(2025, 12, 31));

            // Power 240 / 12 × 1.2 = 24; Water 10 / 12 × 1.2 = 1; Netflix 60 / 12 × 1.2 = 6.
            // No emergency spending, so emergency is the 20% minimum of 31.
            Assert.Equivalent(new[]
            {
                Suggestion(BudgetCategory.Bill, "Power", 24M),
                Suggestion(BudgetCategory.Bill, "Water", 1M),
                Suggestion(BudgetCategory.Subscription, "Netflix", 6M),
                Suggestion(BudgetCategory.Emergency, EmergencyName, 6.2M),
            }, result, strict: true);
        }

        [Fact]
        public async Task GetSuggestedAsync_CountsMonthsAcrossYearBoundary()
        {
            await SeedExpensesAsync((BudgetCategory.Bill, "Power", 12_000, new(2025, 9, 1)));

            // Jul 2025 – Jun 2026 is 12 months: 120 / 12 × 1.2 = 12
            var result = await GetSuggestedAsync(new(2025, 7, 1), new(2026, 6, 30));

            Assert.Equal(12M, Assert.Single(result, s => s.Name == "Power").Amount);
        }

        [Fact]
        public async Task GetSuggestedAsync_CombinesEmergencySpendingIntoOneEntry_WhenAboveMinimum()
        {
            await SeedExpensesAsync(
                (BudgetCategory.Bill, "Power", 12_000, new(2025, 2, 1)),
                (BudgetCategory.Emergency, "Car", 100_000, new(2025, 4, 1)),
                (BudgetCategory.Emergency, "Medical", 20_000, new(2025, 8, 1)));

            var result = await GetSuggestedAsync(new(2025, 1, 1), new(2025, 12, 31));

            // emergency spending 1200 / 12 × 1.2 = 120, more than 20% of Power's 12
            Assert.Equivalent(new[]
            {
                Suggestion(BudgetCategory.Bill, "Power", 12M),
                Suggestion(BudgetCategory.Emergency, EmergencyName, 120M),
            }, result, strict: true);
        }

        [Fact]
        public async Task GetSuggestedAsync_WithOnlyEmergencySpending_ReturnsOnlyEmergency()
        {
            await SeedExpensesAsync((BudgetCategory.Emergency, "Car", 12_000, new(2025, 4, 1)));

            var result = await GetSuggestedAsync(new(2025, 1, 1), new(2025, 12, 31));

            Assert.Equivalent(new[] { Suggestion(BudgetCategory.Emergency, EmergencyName, 12M) }, result, strict: true);
        }

        [Fact]
        public async Task GetSuggestedAsync_RoundsToCents()
        {
            await SeedExpensesAsync((BudgetCategory.Bill, "Power", 1_000, new(2025, 3, 1)));

            // Jan–Jul 2025: 10 / 7 × 1.2 = 1.714… → 1.71; emergency 20% of 1.71 = 0.342 → 0.34
            var result = await GetSuggestedAsync(new(2025, 1, 1), new(2025, 7, 31));

            Assert.Equivalent(new[]
            {
                Suggestion(BudgetCategory.Bill, "Power", 1.71M),
                Suggestion(BudgetCategory.Emergency, EmergencyName, 0.34M),
            }, result, strict: true);
        }

        [Fact]
        public async Task GetSuggestedAsync_WithNoSpending_ReturnsEmpty()
        {
            await SeedExpensesAsync((BudgetCategory.Bill, "Power", 1_000, new(2024, 3, 1))); // outside the window

            Assert.Empty(await GetSuggestedAsync(new(2025, 1, 1), new(2025, 12, 31)));
        }
    }
}
