using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace FinancialTrackingAPITests.Services
{
    public class FinancialTrackingContextTests : IDisposable
    {
        private readonly TestDatabase _db = new();

        public void Dispose() => _db.Dispose();

        [Fact]
        public async Task Expenses_SumAndFilterOnCentsAndDates_TranslateToSql()
        {
            using (var context = _db.CreateContext())
            {
                context.Expenses.AddRange(
                    new Expense { Category = BudgetCategory.Bill, Name = "Power", Description = "", AmountCents = 12_345, EntryDate = new DateOnly(2026, 1, 5) },
                    new Expense { Category = BudgetCategory.Bill, Name = "Power", Description = "", AmountCents = 10_000, EntryDate = new DateOnly(2026, 2, 5) },
                    new Expense { Category = BudgetCategory.Subscription, Name = "Netflix", Description = "", AmountCents = 1_599, EntryDate = new DateOnly(2026, 2, 1) });
                await context.SaveChangesAsync();
            }

            using (var context = _db.CreateContext())
            {
                var februaryBills = await context.Expenses
                    .Where(e => e.Category == BudgetCategory.Bill && e.EntryDate >= new DateOnly(2026, 2, 1))
                    .SumAsync(e => e.AmountCents);
                var largest = await context.Expenses.OrderByDescending(e => e.AmountCents).FirstAsync();

                Assert.Equal(10_000, februaryBills);
                Assert.Equal(12_345, largest.AmountCents);
            }
        }

        [Fact]
        public async Task ResourceHistory_RoundTrips_WithLocalKindAndCascadeDelete()
        {
            var checkin = new DateTime(2026, 3, 1, 9, 30, 0, DateTimeKind.Local);
            var resource = new Resource { Name = "Checking", IncomeCents = 500_000, CheckInDays = 14 };
            resource.ResourceHistory.Add(new ResourceHistory { CheckinDate = checkin, AmountCents = 250_000 });

            using (var context = _db.CreateContext())
            {
                context.Resources.Add(resource);
                await context.SaveChangesAsync();
            }

            using (var context = _db.CreateContext())
            {
                var latest = await context.ResourceHistory
                    .Where(h => h.ResourceId == resource.Id)
                    .OrderByDescending(h => h.CheckinDate)
                    .FirstAsync();

                Assert.Equal(checkin, latest.CheckinDate);
                Assert.Equal(DateTimeKind.Local, latest.CheckinDate.Kind);

                context.Resources.Remove(await context.Resources.SingleAsync());
                await context.SaveChangesAsync();
                Assert.False(await context.ResourceHistory.AnyAsync());
            }
        }

        [Fact]
        public async Task Enums_AreStoredByName()
        {
            using var context = _db.CreateContext();
            context.Expenses.Add(new Expense { Category = BudgetCategory.Bill, Name = "Power", Description = "", AmountCents = 100 });
            await context.SaveChangesAsync();

            var stored = await context.Database
                .SqlQueryRaw<string>("SELECT Category AS Value FROM Expenses")
                .SingleAsync();

            Assert.Equal("Bill", stored);
        }

        [Fact]
        public async Task User_CreationDate_ComesBackAsUtc()
        {
            using (var context = _db.CreateContext())
            {
                context.Users.Add(new User { Username = "me", PasswordHash = "hash" });
                await context.SaveChangesAsync();
            }

            using (var context = _db.CreateContext())
            {
                var user = await context.Users.SingleAsync();
                Assert.Equal(DateTimeKind.Utc, user.CreationDateUTC.Kind);
            }
        }

        [Fact]
        public async Task BudgetedExpense_Delete_KeepsExpensesAndClearsLink()
        {
            var budgeted = new BudgetedExpense { Category = BudgetCategory.Subscription, Name = "Netflix", AmountCents = 1_599, AutomaticApplicationDay = 1 };
            budgeted.Expenses.Add(new Expense { Category = BudgetCategory.Subscription, Name = "Netflix", Description = "", AmountCents = 1_599, EntryDate = new DateOnly(2026, 1, 1) });

            using (var context = _db.CreateContext())
            {
                context.Budget.Add(budgeted);
                await context.SaveChangesAsync();
            }

            // delete without loading the expenses, as BudgetHandler.DeleteAsync does; the database must null the link itself
            using (var context = _db.CreateContext())
            {
                context.Budget.Remove(await context.Budget.SingleAsync());
                await context.SaveChangesAsync();
            }

            using (var context = _db.CreateContext())
            {
                var expense = await context.Expenses.SingleAsync();
                Assert.Multiple(
                    () => Assert.False(context.Budget.Any()),
                    () => Assert.Null(expense.BudgetedExpenseId),
                    () => Assert.Equal(1_599, expense.AmountCents));
            }
        }

        [Fact]
        public async Task ChildAddedThroughTrackedParentNavigation_IsInserted()
        {
            Guid resourceId;
            using (var context = _db.CreateContext())
            {
                var resource = new Resource { Name = "Checking", IncomeCents = 0, CheckInDays = 7 };
                context.Resources.Add(resource);
                await context.SaveChangesAsync();
                resourceId = resource.Id;
            }

            // the parent is loaded (tracked) and the child is only reachable through its navigation,
            // as in ResourceHandler.CheckInAsync and ExpenseHandler.ApplyAutomaticExpensesAsync.
            // a preset key would make EF treat the child as an existing row and send an UPDATE.
            using (var context = _db.CreateContext())
            {
                var resource = await context.Resources.SingleAsync(r => r.Id == resourceId);
                resource.ResourceHistory.Add(new ResourceHistory { AmountCents = 12_345 });
                await context.SaveChangesAsync();
            }

            using (var context = _db.CreateContext())
            {
                var history = await context.ResourceHistory.SingleAsync();
                Assert.Multiple(
                    () => Assert.NotEqual(Guid.Empty, history.Id),
                    () => Assert.Equal(resourceId, history.ResourceId),
                    () => Assert.Equal(12_345, history.AmountCents));
            }
        }
    }
}
