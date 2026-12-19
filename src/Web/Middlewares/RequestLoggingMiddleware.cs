

using System.Diagnostics;
using FTI.SQMS.Web.SharedKernel.Interfaces;

namespace FTI.SQMS.Web.Middlewares;

internal sealed class RequestLoggingMiddleware
{
    private static readonly string[] IgnoredPrefixes =
        ["/css/", "/js/", "/lib/", "/images/", "/_framework/", "/_vs/", "/favicon"];

    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;
    private readonly ITrafficMetricsService _trafficMetrics;
    private readonly IExceptionTrackerService _exceptionTracker;

    public RequestLoggingMiddleware(
        RequestDelegate next,
        ILogger<RequestLoggingMiddleware> logger,
        ITrafficMetricsService trafficMetrics,
        IExceptionTrackerService exceptionTracker)
    {
        _next = next;
        _logger = logger;
        _trafficMetrics = trafficMetrics;
        _exceptionTracker = exceptionTracker;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();
        var failed = false;

        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            failed = true;
            _exceptionTracker.Record(
                ex,
                context.Request.Method,
                context.Request.Path.Value ?? "/",
                context.User?.Identity?.Name,
                Activity.Current?.Id ?? context.TraceIdentifier);

            throw;
        }
        finally
        {
            sw.Stop();
            var path = context.Request.Path.Value ?? "/";
            var statusCode = failed ? StatusCodes.Status500InternalServerError : context.Response.StatusCode;

            if (!IsStaticAsset(path))
            {
                _trafficMetrics.Record(
                    context.Request.Method,
                    path,
                    statusCode,
                    sw.ElapsedMilliseconds,
                    context.Connection.RemoteIpAddress?.ToString(),
                    context.User?.Identity?.Name);
            }

            _logger.LogInformation(
                "{Method} {Path} responded {StatusCode} in {ElapsedMs} ms",
                context.Request.Method,
                context.Request.Path,
                statusCode,
                sw.ElapsedMilliseconds);
        }
    }

    private static bool IsStaticAsset(string path)
    {
        foreach (var prefix in IgnoredPrefixes)
        {
            if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return Path.HasExtension(path);
    }
}