namespace FTI.SQMS.Web.Infrastructures.Observability.JobObserver;

public sealed record JobExecutionEntry
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N")[..8];
    public DateTimeOffset TimestampUtc { get; init; }
    public string JobName { get; init; } = string.Empty;
    public double DurationMs { get; init; }
    public int ItemProcessed { get; init; }
    public bool IsFailed { get; init; }
    public string? ErrorMessage { get; init; }
}

public sealed record WorkerStatusSummary
{
    public string JobName { get; init; } = string.Empty;
    public long TotalRuns { get; init; }
    public long FailedRuns { get; init; }
    public long TotalItemsProcessed { get; init; }
    public double AverageDurationMs { get; init; }
    public DateTimeOffset? LastRunUtc { get; init; }
    public bool LastRunFailed { get; init; }
    public string? LastError { get; init; }
}

public sealed record JobSnapshot
{
    public DateTimeOffset CollectedAtUtc { get; init; }
    public DateTimeOffset StartedAtUtc { get; init; }
    public long TotalExecutions { get; init; }
    public long TotalFailures { get; init; }
    public int BufferCount { get; init; }
    public int BufferCapacity { get; init; }
    public IReadOnlyList<WorkerStatusSummary> Workers { get; init; } = [];
    public IReadOnlyList<JobExecutionEntry> RecentExecutions { get; init; } = [];
}