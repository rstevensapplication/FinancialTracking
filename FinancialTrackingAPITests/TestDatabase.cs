using FinancialTrackingAPI.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FinancialTrackingAPITests
{
    /// <summary>
    /// A private in-memory SQLite database for one test. The database lives only as long as its
    /// connection is open, so this holds the connection and closes it on dispose.
    /// Use <see cref="CreateContext"/> to get fresh contexts on the same data, e.g. one to arrange
    /// and another to assert, so the assert doesn't read from the first context's change tracker.
    /// </summary>
    internal sealed class TestDatabase : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly DbContextOptions<FinancialTrackingContext> _options;

        public TestDatabase()
        {
            _connection = new SqliteConnection("Data Source=:memory:");
            _connection.Open();

            _options = new DbContextOptionsBuilder<FinancialTrackingContext>()
                .UseSqlite(_connection)
                .Options;

            using var context = CreateContext();
            context.Database.EnsureCreated();
        }

        public FinancialTrackingContext CreateContext() => new(_options);

        public void Dispose() => _connection.Dispose();
    }
}
