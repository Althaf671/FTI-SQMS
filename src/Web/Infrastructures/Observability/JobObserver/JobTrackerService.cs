using System.Collections.Concurrent;
using FTI.SQMS.Web.SharedKernel.Interfaces;

namespace FTI.SQMS.Web.Infrastructures.Observability.JobObserver;

internal sealed class JobTrackerService : IJobTrackerService
{
    private const int BufferSize = 100;

    private readonly RingBuffer<JobExecutionEntry> _recentExecutions = new(BufferSize);
    private readonly ConcurrentDictionary<string, WorkerStats> _workers = new(StringComparer.Ordinal);
    private readonly DateTimeOffset _startedAtUtc = DateTimeOffset.UtcNow;

    private long _totalExecutions;
    private long _totalFailures;

    public void Record(
        string jobName,
        double durationInMs,
        int itemProcessed = 0,
        bool isFailed = false,
        string? errorMessage = null)
    {
        var now = DateTimeOffset.UtcNow;
        var roundedDuration = Math.Round(durationInMs, 2);

        _recentExecutions.Add(new JobExecutionEntry
        {
            TimestampUtc = now,
            JobName = jobName,
            DurationMs = roundedDuration,
            ItemProcessed = itemProcessed,
            IsFailed = isFailed,
            ErrorMessage = errorMessage
        });

        var stats = _workers.GetOrAdd(jobName, _ => new WorkerStats());
        lock (stats.Sync)
        {
            stats.TotalRuns++;
            stats.TotalItemsProcessed += itemProcessed;
            stats.TotalDurationMs += roundedDuration;
            stats.LastRunUtc = now;
            stats.LastRunFailed = isFailed;
            if (isFailed)
            {
                stats.FailedRuns++;
                stats.LastError = errorMessage;
            }
            else
            {
                stats.LastError = null;
            }
        }

        Interlocked.Increment(ref _totalExecutions);
        if (isFailed)
            Interlocked.Increment(ref _totalFailures);
    }

    public JobSnapshot GetSnapshot()
    {
        var total = Interlocked.Read(ref _totalExecutions);
        var failures = Interlocked.Read(ref _totalFailures);
        var recent = _recentExecutions.GetSnapshot();

        var workers = _workers
            .Select(kvp =>
            {
                var stats = kvp.Value;
                lock (stats.Sync)
                {
                    return new WorkerStatusSummary
                    {
                        JobName = kvp.Key,
                        TotalRuns = stats.TotalRuns,
                        FailedRuns = stats.FailedRuns,
                        TotalItemsProcessed = stats.TotalItemsProcessed,
                        AverageDurationMs = stats.TotalRuns > 0
                            ? Math.Round(stats.TotalDurationMs / stats.TotalRuns, 2)
                            : 0,
                        LastRunUtc = stats.LastRunUtc,
                        LastRunFailed = stats.LastRunFailed,
                        LastError = stats.LastError
                    };
                }
            })
            .OrderBy(w => w.JobName, StringComparer.Ordinal)
            .ToArray();

        return new JobSnapshot
        {
            CollectedAtUtc = DateTimeOffset.UtcNow,
            StartedAtUtc = _startedAtUtc,
            TotalExecutions = total,
            TotalFailures = failures,
            BufferCount = recent.Count,
            BufferCapacity = _recentExecutions.Capacity,
            Workers = workers,
            RecentExecutions = recent
        };
    }

    private sealed class WorkerStats
    {
        public Lock Sync { get; } = new();
        public long TotalRuns;
        public long FailedRuns;
        public long TotalItemsProcessed;
        public double TotalDurationMs;
        public DateTimeOffset? LastRunUtc;
        public bool LastRunFailed;
        public string? LastError;
    }
}
