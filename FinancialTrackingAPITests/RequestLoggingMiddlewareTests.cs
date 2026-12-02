using FinancialTrackingAPI;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace FinancialTrackingAPITests
{
    public class RequestLoggingMiddlewareTests
    {
        private sealed record LogEntry(LogLevel Level, string Message, Exception? Exception);

        private sealed class CapturingLogger<T>(LogLevel minimumLevel) : ILogger<T>
        {
            public List<LogEntry> Entries { get; } = [];
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => logLevel >= minimumLevel;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (IsEnabled(logLevel)) Entries.Add(new(logLevel, formatter(state, exception), exception));
            }
        }

        private static async Task<List<LogEntry>> RunAsync(int statusCode, LogLevel minimumLevel = LogLevel.Debug, Action<HttpContext>? arrange = null)
        {
            var logger = new CapturingLogger<RequestLoggingMiddleware>(minimumLevel);
            var middleware = new RequestLoggingMiddleware(ctx => { ctx.Response.StatusCode = statusCode; return Task.CompletedTask; }, logger);
            var context = new DefaultHttpContext();
            context.Request.Method = "GET";
            context.Request.Path = "/api/Expenses/Search";
            arrange?.Invoke(context);

            await middleware.InvokeAsync(context);
            return logger.Entries;
        }

        [Fact]
        public async Task Success_LogsOnlyDebug()
        {
            var entries = await RunAsync(StatusCodes.Status200OK);

            var entry = Assert.Single(entries);
            Assert.Equal(LogLevel.Debug, entry.Level);
            Assert.Contains("/api/Expenses/Search", entry.Message);
        }

        [Theory]
        [InlineData(StatusCodes.Status400BadRequest)]
        [InlineData(StatusCodes.Status404NotFound)]
        public async Task BadRequestOrNotFound_LogsWarning(int statusCode)
        {
            var entries = await RunAsync(statusCode);

            var warning = Assert.Single(entries, e => e.Level == LogLevel.Warning);
            Assert.Contains(statusCode.ToString(), warning.Message);
            Assert.DoesNotContain(entries, e => e.Level == LogLevel.Error);
        }

        [Theory]
        [InlineData(StatusCodes.Status401Unauthorized)]
        [InlineData(StatusCodes.Status500InternalServerError)]
        [InlineData(StatusCodes.Status503ServiceUnavailable)]
        public async Task UnauthorizedOrServerError_LogsError(int statusCode)
        {
            var entries = await RunAsync(statusCode);

            var error = Assert.Single(entries, e => e.Level == LogLevel.Error);
            Assert.Contains(statusCode.ToString(), error.Message);
            Assert.DoesNotContain(entries, e => e.Level == LogLevel.Warning);
        }

        [Theory]
        [InlineData(StatusCodes.Status201Created)]
        [InlineData(StatusCodes.Status403Forbidden)]
        [InlineData(StatusCodes.Status409Conflict)]
        public async Task OtherStatusCodes_LogNoWarningOrError(int statusCode)
        {
            var entries = await RunAsync(statusCode);

            Assert.DoesNotContain(entries, e => e.Level >= LogLevel.Warning);
        }

        [Fact]
        public async Task UnhandledException_LogsErrorAndRethrows()
        {
            var logger = new CapturingLogger<RequestLoggingMiddleware>(LogLevel.Debug);
            var thrown = new InvalidOperationException("boom");
            var middleware = new RequestLoggingMiddleware(_ => throw thrown, logger);

            var caught = await Assert.ThrowsAsync<InvalidOperationException>(() => middleware.InvokeAsync(new DefaultHttpContext()));

            Assert.Same(thrown, caught);
            var error = Assert.Single(logger.Entries);
            Assert.Equal(LogLevel.Error, error.Level);
            Assert.Same(thrown, error.Exception);
        }

        [Fact]
        public async Task Debug_RedactsSensitiveHeaders()
        {
            var entries = await RunAsync(StatusCodes.Status200OK, arrange: ctx =>
            {
                ctx.Request.Headers.Cookie = "auth=secret-cookie";
                ctx.Request.Headers.Authorization = "Bearer secret-token";
                ctx.Request.Headers.Accept = "application/json";
            });

            var debug = Assert.Single(entries, e => e.Level == LogLevel.Debug);
            Assert.Multiple(
                () => Assert.DoesNotContain("secret-cookie", debug.Message),
                () => Assert.DoesNotContain("secret-token", debug.Message),
                () => Assert.Contains("[redacted]", debug.Message),
                () => Assert.Contains("application/json", debug.Message));
        }

        [Fact]
        public async Task DebugDisabled_LogsNothingForSuccess()
        {
            var entries = await RunAsync(StatusCodes.Status200OK, LogLevel.Information);

            Assert.Empty(entries);
        }
    }
}
