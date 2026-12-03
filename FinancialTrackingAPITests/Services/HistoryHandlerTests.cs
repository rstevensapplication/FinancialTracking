using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Models.Database;
using FinancialTrackingAPI.Models.DTOs;
using FinancialTrackingAPI.Services;

namespace FinancialTrackingAPITests.Services
{
    public class HistoryHandlerTests : IDisposable
    {
        private readonly TestDatabase _db = new();

        public void Dispose() => _db.Dispose();

        // the graph runs Jan–Apr 2026 in every test unless stated otherwise
        private static readonly DateOnly Start = new(2026, 1, 15);
        private static readonly DateOnly End = new(2026, 4, 10);
        private static readonly DateOnly[] Months = [new(2026, 1, 1), new(2026, 2, 1), new(2026, 3, 1), new(2026, 4, 1)];

        private async Task SeedAsync(params object[] entities)
        {
            using var context = _db.CreateContext();
            context.AddRange(entities);
            await context.SaveChangesAsync();
        }

        private static Expense Spend(BudgetCategory category, string name, long cents, DateOnly date)
            => new() { Category = category, Name = name, Description = "", AmountCents = cents, EntryDate = date };

        private static BudgetedExpense Budget(BudgetCategory category, string name, long cents)
            => new() { Category = category, Name = name, AmountCents = cents };

        private static Resource Account(string name, long incomeCents, params (DateTime date, long cents)[] snapshots)
        {
            var resource = new Resource { Name = name, IncomeCents = incomeCents, CheckInDays = 7 };
            foreach (var (date, cents) in snapshots)
                resource.ResourceHistory.Add(new ResourceHistory { CheckinDate = date, AmountCents = cents });
            return resource;
        }

        private async Task<List<CategoryHistoryDto>> GetAsync(DateOnly projectionDate, DateOnly? start = null, DateOnly? end = null)
        {
            using var context = _db.CreateContext();
            return await new HistoryHandler(context).GetAsync(projectionDate, start ?? Start, end ?? End, CancellationToken.None);
        }

        private static decimal?[] Amounts(IEnumerable<HistoryPointDto> points) => points.Select(p => p.Amount).ToArray();

        private static NameHistoryDto ByName(CategoryHistoryDto category, string name) => Assert.Single(category.ActualByName, n => n.Name == name);


        [Fact]
        public async Task GetAsync_WithNoData_ReturnsEmpty()
            => Assert.Empty(await GetAsync(Start));

        [Fact]
        public async Task GetAsync_EveryListHasOnePointPerMonthInOrder()
        {
            await SeedAsync(
                Spend(BudgetCategory.Bill, "Power", 9_000, new(2026, 2, 5)),
                Budget(BudgetCategory.Subscription, "Netflix", 1_500),
                Account("Checking", 0, (new DateTime(2026, 1, 20), 100_000)));

            var result = await GetAsync(new(2026, 2, 10));

            Assert.All(result, category => Assert.Multiple(
                () => Assert.Equal(Months, category.Actual.Select(p => p.Date)),
                () => Assert.Equal(Months, category.Projected.Select(p => p.Date)),
                () => Assert.All(category.ActualByName, n => Assert.Equal(Months, n.Actual.Select(p => p.Date)))));
        }

        [Fact]
        public async Task GetAsync_SumsSpendingByNameAndMonth()
        {
            await SeedAsync(
                Spend(BudgetCategory.Bill, "Power", 9_000, new(2026, 1, 5)),
                Spend(BudgetCategory.Bill, "Power", 1_000, new(2026, 1, 31)),
                Spend(BudgetCategory.Bill, "Water", 3_000, new(2026, 2, 1)),
                Spend(BudgetCategory.Subscription, "Netflix", 1_599, new(2026, 3, 3)),
                // outside the months shown
                Spend(BudgetCategory.Bill, "Power", 50_000, new(2025, 12, 31)),
                Spend(BudgetCategory.Bill, "Power", 50_000, new(2026, 5, 1)));

            var result = await GetAsync(Start);
            var bill = Assert.Single(result, c => c.Category == BudgetCategory.Bill);
            var subscription = Assert.Single(result, c => c.Category == BudgetCategory.Subscription);

            Assert.Multiple(
                () => Assert.Equal([100M, 0M, 0M, 0M], Amounts(ByName(bill, "Power").Actual)),
                () => Assert.Equal([0M, 30M, 0M, 0M], Amounts(ByName(bill, "Water").Actual)),
                () => Assert.Equal([100M, 30M, 0M, 0M], Amounts(bill.Actual)),
                () => Assert.Equal([0M, 0M, 15.99M, 0M], Amounts(subscription.Actual)),
                () => Assert.DoesNotContain(result, c => c.Category == BudgetCategory.Emergency));
        }

        [Fact]
        public async Task GetAsync_IncludesBudgetedNamesWithoutSpending()
        {
            await SeedAsync(
                Budget(BudgetCategory.Subscription, "Netflix", 1_500),
                Budget(BudgetCategory.Subscription, "Spotify", 1_000),
                Budget(BudgetCategory.Emergency, "Car", 20_000),
                Spend(BudgetCategory.Subscription, "Spotify", 1_000, new(2026, 1, 7)));

            var result = await GetAsync(Start);
            var subscription = Assert.Single(result, c => c.Category == BudgetCategory.Subscription);
            var emergency = Assert.Single(result, c => c.Category == BudgetCategory.Emergency);

            Assert.Multiple(
                // category with spending: the unspent name is added once, the spent one isn't duplicated
                () => Assert.Equal(["Netflix", "Spotify"], subscription.ActualByName.Select(n => n.Name).Order()),
                () => Assert.Equal([0M, 0M, 0M, 0M], Amounts(ByName(subscription, "Netflix").Actual)),
                () => Assert.Equal([10M, 0M, 0M, 0M], Amounts(subscription.Actual)),
                // category without spending
                () => Assert.Equal(["Car"], emergency.ActualByName.Select(n => n.Name)),
                () => Assert.Equal([0M, 0M, 0M, 0M], Amounts(emergency.Actual)));
        }

        [Fact]
        public async Task GetAsync_ExpenseProjection_UsesActualThroughProjectionMonthThenCategoryBudget()
        {
            await SeedAsync(
                Budget(BudgetCategory.Bill, "Power", 10_000),
                Budget(BudgetCategory.Bill, "Water", 2_500),
                Spend(BudgetCategory.Bill, "Power", 9_000, new(2026, 1, 5)),
                Spend(BudgetCategory.Bill, "Power", 11_000, new(2026, 2, 5)),
                Spend(BudgetCategory.Bill, "Power", 99_999, new(2026, 3, 5))); // after the projection month: only in Actual

            var bill = Assert.Single(await GetAsync(new(2026, 2, 20)), c => c.Category == BudgetCategory.Bill);

            Assert.Multiple(
                () => Assert.Equal([90M, 110M, 125M, 125M], Amounts(bill.Projected)),
                () => Assert.Equal([90M, 110M, 999.99M, 0M], Amounts(bill.Actual)));
        }

        [Fact]
        public async Task GetAsync_ProjectionInLastMonth_ProjectedMatchesActual()
        {
            await SeedAsync(
                Budget(BudgetCategory.Bill, "Power", 10_000),
                Spend(BudgetCategory.Bill, "Power", 9_000, new(2026, 2, 5)),
                Account("Checking", 300_000, (new DateTime(2026, 1, 20), 100_000)));

            var result = await GetAsync(End);

            Assert.All(result, c => Assert.Equal(Amounts(c.Actual), Amounts(c.Projected)));
        }

        [Fact]
        public async Task GetAsync_ResourceActual_CarriesLatestSnapshotForwardAndSumsAccounts()
        {
            await SeedAsync(
                Account("Checking", 300_000,
                    (new DateTime(2026, 1, 10, 9, 0, 0), 100_000),
                    (new DateTime(2026, 2, 5, 9, 0, 0), 150_000),
                    (new DateTime(2026, 2, 28, 23, 0, 0), 180_000)), // latest in Feb, late on the last day
                Account("Savings", 50_000, (new DateTime(2026, 3, 3, 9, 0, 0), 500_000)),
                Account("Cash", 99_900)); // no snapshots: left out

            var resource = Assert.Single(await GetAsync(Start), c => c.Category == BudgetCategory.Resource);

            Assert.Multiple(
                () => Assert.Equal(["Checking", "Savings"], resource.ActualByName.Select(n => n.Name).Order()),
                () => Assert.Equal([1000M, 1800M, 1800M, 1800M], Amounts(ByName(resource, "Checking").Actual)),
                () => Assert.Equal([0M, 0M, 5000M, 5000M], Amounts(ByName(resource, "Savings").Actual)),
                () => Assert.Equal([1000M, 1800M, 6800M, 6800M], Amounts(resource.Actual)));
        }

        [Fact]
        public async Task GetAsync_ResourceActual_UsesSnapshotsFromBeforeTheRange()
        {
            await SeedAsync(Account("Checking", 0, (new DateTime(2025, 6, 1), 70_000)));

            var resource = Assert.Single(await GetAsync(Start), c => c.Category == BudgetCategory.Resource);

            Assert.Equal([700M, 700M, 700M, 700M], Amounts(resource.Actual));
        }

        [Fact]
        public async Task GetAsync_ResourceProjection_AddsIncomeOfCheckedInAccountsMinusTotalBudget()
        {
            await SeedAsync(
                Account("Checking", 300_000,
                    (new DateTime(2026, 1, 10), 100_000),
                    (new DateTime(2026, 2, 20), 180_000)),
                Account("Savings", 50_000, (new DateTime(2026, 3, 3), 500_000)),
                Account("Cash", 99_900), // no snapshots: its income isn't counted
                Budget(BudgetCategory.Bill, "Power", 10_000),
                Budget(BudgetCategory.Subscription, "Netflix", 1_500));

            var resource = Assert.Single(await GetAsync(new(2026, 2, 15)), c => c.Category == BudgetCategory.Resource);

            // Jan/Feb: actual. Then +3000 + 500 income − 115 budget = +3385 a month from Feb's 1800.
            Assert.Equal([1000M, 1800M, 5185M, 8570M], Amounts(resource.Projected));
        }

        // last month through two months ahead, relative to the real date
        private static DateOnly ThisMonth => new(DateTime.Today.Year, DateTime.Today.Month, 1);

        [Fact]
        public async Task GetAsync_FutureMonths_ResourceActualIsNull()
        {
            var snapshot = ThisMonth.AddMonths(-1).ToDateTime(new TimeOnly(9, 0)).AddDays(2);
            await SeedAsync(
                Account("Checking", 300_000, (snapshot, 100_000)),
                Account("Savings", 0, (snapshot, 50_000)),
                Budget(BudgetCategory.Bill, "Power", 10_000));

            var resource = Assert.Single(await GetAsync(ThisMonth, ThisMonth.AddMonths(-1), ThisMonth.AddMonths(2)), c => c.Category == BudgetCategory.Resource);

            Assert.Multiple(
                // the current month still has a value; later months don't
                () => Assert.Equal([1000M, 1000M, null, null], Amounts(ByName(resource, "Checking").Actual)),
                () => Assert.Equal([1500M, 1500M, null, null], Amounts(resource.Actual)),
                // the projection still runs on from the current month: +3000 income − 100 budget a month
                () => Assert.Equal([1500M, 1500M, 4400M, 7300M], Amounts(resource.Projected)));
        }

        [Fact]
        public async Task GetAsync_FutureMonths_ExpenseActualIsNull()
        {
            await SeedAsync(
                Budget(BudgetCategory.Bill, "Power", 10_000),
                Budget(BudgetCategory.Subscription, "Netflix", 1_500), // a category with no spending at all
                Spend(BudgetCategory.Bill, "Power", 9_000, ThisMonth.AddMonths(-1)),
                Spend(BudgetCategory.Bill, "Water", 5_000, ThisMonth.AddMonths(2))); // dated in the future: not shown

            var result = await GetAsync(ThisMonth, ThisMonth.AddMonths(-1), ThisMonth.AddMonths(2));
            var bill = Assert.Single(result, c => c.Category == BudgetCategory.Bill);
            var subscription = Assert.Single(result, c => c.Category == BudgetCategory.Subscription);

            Assert.Multiple(
                // up to the current month an empty month is 0; after it, always null
                () => Assert.Equal([90M, 0M, null, null], Amounts(ByName(bill, "Power").Actual)),
                () => Assert.Equal([0M, 0M, null, null], Amounts(ByName(bill, "Water").Actual)),
                () => Assert.Equal([90M, 0M, null, null], Amounts(bill.Actual)),
                () => Assert.Equal([0M, 0M, null, null], Amounts(ByName(subscription, "Netflix").Actual)),
                () => Assert.Equal([0M, 0M, null, null], Amounts(subscription.Actual)),
                // the projection isn't affected: actual through the current month, then the budget
                () => Assert.Equal([90M, 0M, 100M, 100M], Amounts(bill.Projected)),
                () => Assert.Equal([0M, 0M, 15M, 15M], Amounts(subscription.Projected)));
        }

        [Fact]
        public async Task GetAsync_WithoutCheckedInResources_OmitsResourceCategory()
        {
            await SeedAsync(
                Account("Cash", 99_900),
                Budget(BudgetCategory.Bill, "Power", 10_000));

            var result = await GetAsync(Start);

            Assert.Multiple(
                () => Assert.DoesNotContain(result, c => c.Category == BudgetCategory.Resource),
                () => Assert.Contains(result, c => c.Category == BudgetCategory.Bill));
        }

        [Fact]
        public async Task GetAsync_SingleMonthRange_ReturnsOnePoint()
        {
            await SeedAsync(Spend(BudgetCategory.Bill, "Power", 9_000, new(2026, 2, 5)));

            var bill = Assert.Single(await GetAsync(new(2026, 2, 1), new(2026, 2, 1), new(2026, 2, 1)));

            Assert.Multiple(
                () => Assert.Equal([new DateOnly(2026, 2, 1)], bill.Actual.Select(p => p.Date)),
                () => Assert.Equal([90M], Amounts(bill.Actual)));
        }
    }
}
