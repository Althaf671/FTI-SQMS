namespace FTI.SQMS.Web.Infrastructures.Observability;

public sealed record QueryMetricEntry
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N")[..8];
    public DateTimeOffset TimestampUtc { get; init; }
    public string CommandType { get; init; } = string.Empty;
    public string? TargetTable { get; init; }
    public string? Caller { get; init; }
    public string CommandText { get; init; } = string.Empty;
    public double DurationMs { get; init; }
    public bool IsSlow { get; init; }
    public bool IsFailed { get; init; }
    public string? ErrorMessage { get; init; }
}

public sealed record QuerySnapshot
{
    public DateTimeOffset CollectedAtUtc { get; init; }
    public DateTimeOffset StartedAtUtc { get; init; }
    public long TotalQueries { get; init; }
    public long SlowQueryCount { get; init; }
    public long FailedQueryCount { get; init; }
    public double AverageDurationMs { get; init; }
    public double SlowThresholdMs { get; init; }
    public int BufferCount { get; init; }
    public int BufferCapacity { get; init; }
    public int WriteBufferCapacity { get; init; }
    public int AuthBufferCapacity { get; init; }
    public int OutboxBufferCapacity { get; init; }
    public IReadOnlyList<QueryMetricEntry> SlowestQueries { get; init; } = [];
    public IReadOnlyList<QueryMetricEntry> WriteQueries { get; init; } = [];
    public IReadOnlyList<QueryMetricEntry> RecentQueries { get; init; } = [];
    public IReadOnlyList<QueryMetricEntry> AuthQueries { get; init; } = [];
    public IReadOnlyList<QueryMetricEntry> OutboxQueries { get; init; } = [];
}