using FinancialTrackingAPI.Models.Database;
using FinancialTrackingAPI.Models.DTOs;
using FinancialTrackingAPI.Services;
using Microsoft.EntityFrameworkCore;

namespace FinancialTrackingAPITests.Services
{
    public class ResourceHandlerTests : IDisposable
    {
        private readonly TestDatabase _db = new();

        public void Dispose() => _db.Dispose();

        private static ResourceDto CreateDto(string name = "Checking", decimal income = 3000.50M, int checkInDays = 7) => new()
        {
            Name = name,
            Income = income,
            CheckInDays = checkInDays
        };

        private async Task<Resource> SeedAsync(string name, int checkInDays = 7, long incomeCents = 0, params (DateTime date, long cents)[] snapshots)
        {
            var resource = new Resource { Name = name, CheckInDays = checkInDays, IncomeCents = incomeCents };
            foreach (var (date, cents) in snapshots)
                resource.ResourceHistory.Add(new ResourceHistory { CheckinDate = date, AmountCents = cents });
            using var context = _db.CreateContext();
            context.Resources.Add(resource);
            await context.SaveChangesAsync();
            return resource;
        }


        [Fact]
        public async Task AddAsync_StoresValuesInCents()
        {
            Guid id;
            using (var context = _db.CreateContext())
                id = await new ResourceHandler(context).AddAsync(CreateDto(income: 3000.50M, checkInDays: 14), CancellationToken.None);

            using (var context = _db.CreateContext())
            {
                var stored = await context.Resources.Include(r => r.ResourceHistory).SingleAsync();
                Assert.Multiple(
                    () => Assert.Equal(id, stored.Id),
                    () => Assert.NotEqual(Guid.Empty, stored.Id),
                    () => Assert.Equal("Checking", stored.Name),
                    () => Assert.Equal(300_050, stored.IncomeCents),
                    () => Assert.Equal(14, stored.CheckInDays),
                    () => Assert.Empty(stored.ResourceHistory));
            }
        }

        [Fact]
        public async Task AddAsync_IgnoresClientSuppliedId()
        {
            var existing = await SeedAsync("Savings");
            var dto = CreateDto();
            dto.Id = existing.Id;

            Guid id;
            using (var context = _db.CreateContext())
                id = await new ResourceHandler(context).AddAsync(dto, CancellationToken.None);

            using (var context = _db.CreateContext())
                Assert.Multiple(
                    () => Assert.NotEqual(existing.Id, id),
                    () => Assert.Equal(2, context.Resources.Count()));
        }

        [Fact]
        public async Task AddAsync_WithMoreThanTwoDecimals_Throws()
        {
            using var context = _db.CreateContext();
            await Assert.ThrowsAsync<ArgumentException>(() => new ResourceHandler(context).AddAsync(CreateDto(income: 1.005M), CancellationToken.None));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task AddAsync_WithNonPositiveCheckInDays_Throws(int checkInDays)
        {
            using var context = _db.CreateContext();
            await Assert.ThrowsAsync<ArgumentException>(() => new ResourceHandler(context).AddAsync(CreateDto(checkInDays: checkInDays), CancellationToken.None));
        }


        [Theory]
        [InlineData("1234.56", 123_456)]
        [InlineData("-250.10", -25_010)]
        [InlineData("0", 0)]
        public async Task CheckInAsync_AddsSnapshotDatedNow(string amount, long expectedCents)
        {
            var resource = await SeedAsync("Checking");
            var before = DateTime.Now;

            using (var context = _db.CreateContext())
                await new ResourceHandler(context).CheckInAsync(resource.Id, decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture), CancellationToken.None);

            var after = DateTime.Now;
            using (var context = _db.CreateContext())
            {
                var snapshot = await context.ResourceHistory.SingleAsync();
                Assert.Multiple(
                    () => Assert.Equal(resource.Id, snapshot.ResourceId),
                    () => Assert.Equal(expectedCents, snapshot.AmountCents),
                    () => Assert.InRange(snapshot.CheckinDate, before, after));
            }
        }

        [Fact]
        public async Task CheckInAsync_KeepsEarlierSnapshots()
        {
            var resource = await SeedAsync("Checking", snapshots: (DateTime.Now.AddDays(-10), 100));

            using (var context = _db.CreateContext())
                await new ResourceHandler(context).CheckInAsync(resource.Id, 2M, CancellationToken.None);

            using (var context = _db.CreateContext())
                Assert.Equal([100, 200], context.ResourceHistory.OrderBy(h => h.CheckinDate).Select(h => h.AmountCents));
        }

        [Fact]
        public async Task CheckInAsync_WhenMissing_ThrowsKeyNotFound()
        {
            using var context = _db.CreateContext();
            await Assert.ThrowsAsync<KeyNotFoundException>(() => new ResourceHandler(context).CheckInAsync(Guid.NewGuid(), 1M, CancellationToken.None));
        }

        [Fact]
        public async Task CheckInAsync_WithMoreThanTwoDecimals_Throws()
        {
            var resource = await SeedAsync("Checking");
            using (var context = _db.CreateContext())
                await Assert.ThrowsAsync<ArgumentException>(() => new ResourceHandler(context).CheckInAsync(resource.Id, 1.005M, CancellationToken.None));

            using (var context = _db.CreateContext())
                Assert.False(context.ResourceHistory.Any());
        }

        [Fact]
        public async Task CheckInAsync_WithAmountTooLargeForCents_Throws()
        {
            var resource = await SeedAsync("Checking");
            using var context = _db.CreateContext();
            await Assert.ThrowsAsync<ArgumentException>(() => new ResourceHandler(context).CheckInAsync(resource.Id, 92233720368547759M, CancellationToken.None));
        }


        [Fact]
        public async Task GetAllAsync_ReturnsLatestSnapshotPerResource()
        {
            var latest = new DateTime(2026, 3, 1, 9, 0, 0, DateTimeKind.Local);
            var checking = await SeedAsync("Checking", 7, 300_000,
                (latest.AddDays(-30), 100_000), (latest, 250_075), (latest.AddDays(-60), 50_000));
            var cash = await SeedAsync("Cash", 30, 0);

            using var context = _db.CreateContext();
            var result = await new ResourceHandler(context).GetAllAsync(CancellationToken.None);

            Assert.Equivalent(new[]
            {
                new ResourceStateDto { Id = checking.Id, Name = "Checking", CheckInDays = 7, Income = 3000M, Amount = 2500.75M, LastCheckin = latest },
                new ResourceStateDto { Id = cash.Id, Name = "Cash", CheckInDays = 30, Income = 0M, Amount = null, LastCheckin = null },
            }, result, strict: true);
        }


        [Fact]
        public async Task GetCheckinReadyAsync_ReturnsNeverCheckedInAndOverdue()
        {
            var now = DateTime.Now;
            var never = await SeedAsync("Never", 7);
            var overdue = await SeedAsync("Overdue", 7, 0, (now.AddDays(-8), 1));
            var dueToday = await SeedAsync("DueToday", 7, 0, (now.AddDays(-7), 1));
            await SeedAsync("Recent", 7, 0, (now.AddDays(-6), 1));
            // an old snapshot doesn't make a resource due once a newer one exists
            await SeedAsync("RecentWithOld", 7, 0, (now.AddDays(-30), 1), (now.AddDays(-1), 2));

            using var context = _db.CreateContext();
            var result = await new ResourceHandler(context).GetCheckinReadyAsync(CancellationToken.None);

            Assert.Equal(new[] { never.Id, overdue.Id, dueToday.Id }.Order(), result.Select(r => r.Id).Order());
        }

        [Fact]
        public async Task GetCheckinReadyAsync_UsesCalendarDaysNotTimeOfDay()
        {
            // checked in late in the day 7 days ago: due today even though fewer than 7 * 24 hours may have passed
            var lateSevenDaysAgo = DateTime.Today.AddDays(-7).AddHours(23).AddMinutes(59);
            var resource = await SeedAsync("Checking", 7, 0, (lateSevenDaysAgo, 1));

            using var context = _db.CreateContext();
            var result = await new ResourceHandler(context).GetCheckinReadyAsync(CancellationToken.None);

            Assert.Equal(resource.Id, Assert.Single(result).Id);
        }


        [Fact]
        public async Task UpdateAsync_UpdatesValuesAndKeepsHistory()
        {
            var resource = await SeedAsync("Checking", 7, 100, (DateTime.Now.AddDays(-1), 500));
            var dto = CreateDto("Main checking", 4000M, 14);
            dto.Id = resource.Id;

            using (var context = _db.CreateContext())
                await new ResourceHandler(context).UpdateAsync(dto, CancellationToken.None);

            using (var context = _db.CreateContext())
            {
                var stored = await context.Resources.Include(r => r.ResourceHistory).SingleAsync();
                Assert.Multiple(
                    () => Assert.Equal("Main checking", stored.Name),
                    () => Assert.Equal(400_000, stored.IncomeCents),
                    () => Assert.Equal(14, stored.CheckInDays),
                    () => Assert.Equal(500, Assert.Single(stored.ResourceHistory).AmountCents));
            }
        }

        [Fact]
        public async Task UpdateAsync_WhenMissing_ThrowsKeyNotFound()
        {
            var dto = CreateDto();
            dto.Id = Guid.NewGuid();
            using var context = _db.CreateContext();
            await Assert.ThrowsAsync<KeyNotFoundException>(() => new ResourceHandler(context).UpdateAsync(dto, CancellationToken.None));
        }


        [Fact]
        public async Task DeleteAsync_RemovesResourceAndItsHistory()
        {
            var keep = await SeedAsync("Savings", 7, 0, (DateTime.Now, 1));
            var remove = await SeedAsync("Checking", 7, 0, (DateTime.Now, 2), (DateTime.Now.AddDays(-1), 3));

            using (var context = _db.CreateContext())
                await new ResourceHandler(context).DeleteAsync(remove.Id, CancellationToken.None);

            using (var context = _db.CreateContext())
                Assert.Multiple(
                    () => Assert.Equal(keep.Id, context.Resources.Single().Id),
                    () => Assert.Equal(keep.Id, context.ResourceHistory.Single().ResourceId));
        }

        [Fact]
        public async Task DeleteAsync_WhenMissing_ThrowsKeyNotFound()
        {
            using var context = _db.CreateContext();
            await Assert.ThrowsAsync<KeyNotFoundException>(() => new ResourceHandler(context).DeleteAsync(Guid.NewGuid(), CancellationToken.None));
        }
    }
}
