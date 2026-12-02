using System.Diagnostics;

namespace FinancialTrackingAPI
{
    public class RequestLoggingMiddleware
    {
        private static readonly string[] RedactedHeaders = ["Cookie", "Set-Cookie", "Authorization"];

        private readonly RequestDelegate _next;
        private readonly ILogger<RequestLoggingMiddleware> _logger;

        public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var request = context.Request;
            var stopwatch = Stopwatch.StartNew();
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{Method} {Path}{Query} threw after {ElapsedMs}ms",
                    request.Method, request.Path, request.QueryString, stopwatch.ElapsedMilliseconds);
                throw;
            }
            stopwatch.Stop();

            var status = context.Response.StatusCode;
            var user = context.User.Identity?.IsAuthenticated == true ? context.User.Identity.Name : "(anonymous)";

            if (_logger.IsEnabled(LogLevel.Debug)) // skip formatting the headers unless they'll be logged
                _logger.LogDebug(
                    "{Method} {Path}{Query} -> {StatusCode} in {ElapsedMs}ms | user: {User} | remote: {RemoteIp} | request headers: {RequestHeaders} | response headers: {ResponseHeaders}",
                    request.Method, request.Path, request.QueryString, status, stopwatch.ElapsedMilliseconds,
                    user, context.Connection.RemoteIpAddress,
                    FormatHeaders(request.Headers), FormatHeaders(context.Response.Headers));

            switch (status)
            {
                case StatusCodes.Status400BadRequest:
                case StatusCodes.Status404NotFound:
                    _logger.LogWarning("{Method} {Path}{Query} returned {StatusCode} in {ElapsedMs}ms",
                        request.Method, request.Path, request.QueryString, status, stopwatch.ElapsedMilliseconds);
                    break;
                case StatusCodes.Status401Unauthorized:
                case >= StatusCodes.Status500InternalServerError:
                    _logger.LogError("{Method} {Path}{Query} returned {StatusCode} in {ElapsedMs}ms (user: {User}, remote: {RemoteIp})",
                        request.Method, request.Path, request.QueryString, status, stopwatch.ElapsedMilliseconds,
                        user, context.Connection.RemoteIpAddress);
                    break;
            }
        }

        private static string FormatHeaders(IHeaderDictionary headers)
            => string.Join(", ", headers.Select(h =>
                $"{h.Key}={(RedactedHeaders.Contains(h.Key, StringComparer.OrdinalIgnoreCase) ? "[redacted]" : h.Value.ToString())}"));
    }
}
