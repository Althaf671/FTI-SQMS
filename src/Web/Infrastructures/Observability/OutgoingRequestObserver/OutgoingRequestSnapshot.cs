namespace FTI.SQMS.Web.Infrastructures.Observability.OutgoingRequestObserver;

public sealed record OutgoingRequestEntry
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N")[..8];
    public DateTimeOffset TimestampUtc { get; init; }
    public string Method { get; init; } = string.Empty;
    public string Host { get; init; } = string.Empty;
    public string Path { get; init; } = string.Empty;
    public int? StatusCode { get; init; }
    public double DurationMs { get; init; }
    public bool IsFailed { get; init; }
    public string? ErrorMessage { get; init; }
    public string Caller { get; init; } = string.Empty;
}

public sealed record OutgoingHostSummary
{
    public string Host { get; init; } = string.Empty;
    public int HitCount { get; init; }
    public double AverageDurationInMs { get; init; }
    public int ErrorCount { get; init; }
}

public sealed record OutgoingRequestSnapshot
{
    public DateTimeOffset CollectedAtUtc { get; init; }
    public DateTimeOffset StartedAtUtc { get; init; }
    public long TotalRequests { get; init; }
    public long FailedCount { get; init; }
    public double AverageDurationInMs { get; init; }
    public int BufferCount { get; init; }
    public int BufferCapacity { get; init; }
    public IReadOnlyList<OutgoingHostSummary> TopHosts { get; init; } = [];
    public IReadOnlyList<OutgoingRequestEntry> RecentRequests { get; init; } = [];
}