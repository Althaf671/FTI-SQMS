using FTI.SQMS.Web.SharedKernel.Interfaces;

namespace FTI.SQMS.Web.Infrastructures.Observability.OutgoingRequestObserver;

internal sealed class OutgoingRequestTrackerService : IOutgoingRequestTrackerService
{
    private const int BufferSize = 100;

    private readonly RingBuffer<OutgoingRequestEntry> _recentRequests = new(BufferSize);
    private readonly DateTimeOffset _startedAtUtc = DateTimeOffset.UtcNow;

    private long _totalRequests;
    private long _failedCount;
    private long _totalDurationTenthsMs;

    public void Record(
        string method,
        string host,
        string path,
        int? statusCode,
        double durationInMs,
        bool isFailed = false,
        string? errorMessage = null,
        string? caller = null)
    {
        var failed = isFailed || statusCode is >= 400;

        _recentRequests.Add(new OutgoingRequestEntry
        {
            TimestampUtc = DateTimeOffset.UtcNow,
            Method = method,
            Host = host,
            Path = path,
            StatusCode = statusCode,
            DurationMs = Math.Round(durationInMs, 2),
            IsFailed = failed,
            ErrorMessage = errorMessage,
            Caller = caller ?? "Background"
        });

        Interlocked.Increment(ref _totalRequests);
        Interlocked.Add(ref _totalDurationTenthsMs, (long)Math.Round(durationInMs * 10));

        if (failed)
            Interlocked.Increment(ref _failedCount);
    }

    public OutgoingRequestSnapshot GetSnapshot()
    {
        var total = Interlocked.Read(ref _totalRequests);
        var failed = Interlocked.Read(ref _failedCount);
        var totalTenthsMs = Interlocked.Read(ref _totalDurationTenthsMs);

        var recent = _recentRequests.GetSnapshot();

        var topHosts = recent
            .GroupBy(r => r.Host)
            .Select(g => new OutgoingHostSummary
            {
                Host = g.Key,
                HitCount = g.Count(),
                AverageDurationInMs = Math.Round(g.Average(x => x.DurationMs), 1),
                ErrorCount = g.Count(x => x.IsFailed)
            })
            .OrderByDescending(h => h.HitCount)
            .ThenByDescending(h => h.AverageDurationInMs)
            .Take(10)
            .ToArray();

        var avgDuration = total > 0 ? Math.Round(totalTenthsMs / 10.0 / total, 1) : 0;

        return new OutgoingRequestSnapshot
        {
            CollectedAtUtc = DateTimeOffset.UtcNow,
            StartedAtUtc = _startedAtUtc,
            TotalRequests = total,
            FailedCount = failed,
            AverageDurationInMs = avgDuration,
            BufferCount = recent.Count,
            BufferCapacity = _recentRequests.Capacity,
            TopHosts = topHosts,
            RecentRequests = recent
        };
    }
}
