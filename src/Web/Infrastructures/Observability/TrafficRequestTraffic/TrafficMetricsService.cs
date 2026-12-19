using FTI.SQMS.Web.SharedKernel.Interfaces;

namespace FTI.SQMS.Web.Infrastructures.Observability;

internal sealed class TrafficMetricsService : ITrafficMetricsService
{
    private readonly RingBuffer<RequestMetricEntry> _recentRequest = new(300);
    private readonly RingBuffer<RequestMetricEntry> _authRequests = new(100);
    private readonly RingBuffer<RequestMetricEntry> _rateLimitedRequests = new(100);
    private readonly DateTimeOffset _startedAtUtc = DateTimeOffset.UtcNow;

    private long _totalRequest;
    private long _successCount;
    private long _clientErrorCount;
    private long _serverErrorCount;
    private long _rateLimitedCount;
    private long _totalDurationMs;

    public TrafficSnapshot GetSnapshot()
    {
        var total = Interlocked.Read(ref _totalRequest);
        var success = Interlocked.Read(ref _successCount);
        var clientErrors = Interlocked.Read(ref _clientErrorCount);
        var serverErrors = Interlocked.Read(ref _serverErrorCount);
        var rateLimited = Interlocked.Read(ref _rateLimitedCount);
        var totalDuration = Interlocked.Read(ref _totalDurationMs);

        var recent = _recentRequest.GetSnapshot();
        var auth = _authRequests.GetSnapshot();

        var topEndpoints = recent
            .Concat(auth)
            .GroupBy(r => (r.Method, r.Path))
            .Select(g => new EndpointMetricSummary
            {
                Method = g.Key.Method,
                Path = g.Key.Path,
                HitCount = g.Count(),
                AverageLatencyMs = Math.Round(g.Average(x => x.DurationInMs), 1),
                ErrorCount = g.Count(x => x.StatusCode >= 400)
            })
            .OrderByDescending(e => e.HitCount)
            .ThenByDescending(e => e.AverageLatencyMs)
            .Take(10)
            .ToArray();

        var totalErrors = clientErrors + serverErrors + rateLimited;
        var avgLatency = total > 0 ? Math.Round((double)totalDuration / total, 1) : 0;
        var errorRate = total > 0 ? Math.Round((double)totalErrors / total * 100, 2) : 0;

        return new TrafficSnapshot
        {
            CollectedAtUtc = DateTimeOffset.UtcNow,
            StartedAtUtc = _startedAtUtc,
            TotalRequests = total,
            SuccessCount = success,
            ClientErrorCount = clientErrors,
            ServerErrorCount = serverErrors,
            RateLimitedCount = rateLimited,
            AverageLatencyMs = avgLatency,
            ErrorRatePercent = errorRate,
            BufferCount = recent.Count,
            BufferCapacity = _recentRequest.Capacity,
            AuthBufferCapacity = _authRequests.Capacity,
            RateLimitBufferCapacity = _rateLimitedRequests.Capacity,
            TopEndpoints = topEndpoints,
            RecentRequests = recent,
            AuthRequests = auth,
            RateLimitedRequests = _rateLimitedRequests.GetSnapshot()
        };
    }

    public void Record(
        string method,
        string path,
        int statusCode,
        long durationMs,
        string? clientIp,
        string? userName = null)
    {
        var entry = new RequestMetricEntry
        {
            TimestampUtc = DateTimeOffset.UtcNow,
            Method = method,
            Path = path,
            StatusCode = statusCode,
            DurationInMs = durationMs,
            ClientIp = clientIp,
            UserName = userName
        };

        if (IsAuthPath(path))
            _authRequests.Add(entry);
        else
            _recentRequest.Add(entry);

        Interlocked.Increment(ref _totalRequest);
        Interlocked.Add(ref _totalDurationMs, durationMs);

        switch (statusCode)
        {
            case StatusCodes.Status429TooManyRequests:
                _rateLimitedRequests.Add(entry);
                Interlocked.Increment(ref _rateLimitedCount);
                break;
            case >= 500:
                Interlocked.Increment(ref _serverErrorCount);
                break;
            case >= 400:
                Interlocked.Increment(ref _clientErrorCount);
                break;
            default:
                Interlocked.Increment(ref _successCount);
                break;
        }
    }

    private static bool IsAuthPath(string path) =>
        path.StartsWith("/identity", StringComparison.OrdinalIgnoreCase)
        || path.Contains("/auth", StringComparison.OrdinalIgnoreCase)
        || path.Contains("/login", StringComparison.OrdinalIgnoreCase)
        || path.Contains("/logout", StringComparison.OrdinalIgnoreCase);
}