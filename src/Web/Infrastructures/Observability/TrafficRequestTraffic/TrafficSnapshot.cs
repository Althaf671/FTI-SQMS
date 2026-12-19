namespace FTI.SQMS.Web.Infrastructures.Observability;

public sealed record RequestMetricEntry
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N")[..8];
    public DateTimeOffset TimestampUtc { get; init; }
    public string Method { get; init; } = string.Empty;
    public string Path { get; init; } = string.Empty;
    public int StatusCode { get; init; }
    public long DurationInMs { get; init; }
    public string? ClientIp { get; init; }
    public string? UserName { get; init; }
}

public sealed record EndpointMetricSummary
{
    public string Method { get; init; } = string.Empty;
    public string Path { get; init; } = string.Empty;
    public long HitCount { get; init; }
    public double AverageLatencyMs { get; init; }
    public long ErrorCount { get; init; }
}

public sealed record TrafficSnapshot
{
    public DateTimeOffset CollectedAtUtc { get; init; }
    public DateTimeOffset StartedAtUtc { get; init; }
    public long TotalRequests { get; init; }
    public long SuccessCount { get; init; }
    public long ClientErrorCount { get; init; }
    public long ServerErrorCount { get; init; }
    public long RateLimitedCount { get; init; }
    public double AverageLatencyMs { get; init; }
    public double ErrorRatePercent { get; init; }
    public int BufferCount { get; init; }
    public int BufferCapacity { get; init; }
    public int AuthBufferCapacity { get; init; }
    public int RateLimitBufferCapacity { get; init; }
    public IReadOnlyList<EndpointMetricSummary> TopEndpoints { get; init; } = [];
    public IReadOnlyList<RequestMetricEntry> RecentRequests { get; init; } = [];
    public IReadOnlyList<RequestMetricEntry> AuthRequests { get; init; } = [];
    public IReadOnlyList<RequestMetricEntry> RateLimitedRequests { get; init; } = [];
}