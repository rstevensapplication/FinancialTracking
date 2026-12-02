using FinancialTrackingAPI.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FinancialTrackingAPITests
{
    public class MigrationTests : IDisposable
    {
        private readonly SqliteConnection _connection = new("Data Source=:memory:");

        public MigrationTests() => _connection.Open();

        public void Dispose() => _connection.Dispose();

        private FinancialTrackingContext CreateContext()
            => new(new DbContextOptionsBuilder<FinancialTrackingContext>().UseSqlite(_connection).Options);

        [Fact]
        public void Model_HasNoChangesMissingAMigration()
        {
            using var context = CreateContext();

            // Fails when an entity or the context configuration changed without running `dotnet ef migrations add`.
            Assert.False(context.Database.HasPendingModelChanges());
        }

        [Fact]
        public async Task Migrations_ApplyToEmptyDatabase()
        {
            using (var context = CreateContext())
                await context.Database.MigrateAsync();

            // Querying each table proves it exists with the columns the model expects.
            using var assertContext = CreateContext();
            var pending = await assertContext.Database.GetPendingMigrationsAsync();
            var users = await assertContext.Users.ToListAsync();
            var resources = await assertContext.Resources.ToListAsync();
            var resourceHistory = await assertContext.ResourceHistory.ToListAsync();
            var budget = await assertContext.Budget.ToListAsync();
            var expenses = await assertContext.Expenses.ToListAsync();

            Assert.Multiple(
                () => Assert.Empty(pending),
                () => Assert.Empty(users),
                () => Assert.Empty(resources),
                () => Assert.Empty(resourceHistory),
                () => Assert.Empty(budget),
                () => Assert.Empty(expenses));
        }
    }
}
