using FTI.SQMS.Web.SharedKernel.Interfaces;

namespace FTI.SQMS.Web.Infrastructures.Observability;

internal sealed class ExceptionTrackerService : IExceptionTrackerService
{
    private const int MaxStackTraceLength = 4000;

    private readonly RingBuffer<ExceptionEntry> _recentExceptions = new(100);
    private readonly DateTimeOffset _startedAtUtc = DateTimeOffset.UtcNow;

    private long _totalExceptions;

    public void Record(
        Exception exception,
        string method,
        string path,
        string? userName,
        string? traceId)
    {
        var stackTrace = exception.StackTrace;
        if (stackTrace is not null && stackTrace.Length > MaxStackTraceLength)
        {
            stackTrace = stackTrace[..MaxStackTraceLength] + "\n... (dipotong)";
        }

        var inner = exception.InnerException is not null
            ? $"{exception.InnerException.GetType().Name}: {exception.InnerException.Message}"
            : null;

        _recentExceptions.Add(new ExceptionEntry
        {
            TimestampUtc = DateTimeOffset.UtcNow,
            ExceptionType = exception.GetType().Name,
            FullTypeName = exception.GetType().FullName ?? exception.GetType().Name,
            Message = exception.Message,
            InnerException = inner,
            StackTrace = stackTrace,
            Method = method,
            Path = path,
            UserName = userName,
            TraceId = traceId
        });

        Interlocked.Increment(ref _totalExceptions);
    }

    public ExceptionSnapshot GetSnapshot()
    {
        var total = Interlocked.Read(ref _totalExceptions);
        var recent = _recentExceptions.GetSnapshot();

        var topExceptions = recent
            .GroupBy(e => (e.ExceptionType, e.Path))
            .Select(g => new ExceptionGroupSummary
            {
                ExceptionType = g.Key.ExceptionType,
                Path = g.Key.Path,
                Count = g.Count(),
                LastOccuredUtc = g.Max(x => x.TimestampUtc),
                LastMessage = g.First().Message
            })
            .OrderByDescending(x => x.Count)
            .ThenByDescending(x => x.LastOccuredUtc)
            .Take(10)
            .ToArray();

        return new ExceptionSnapshot
        {
            CollectedAtUtc = DateTimeOffset.UtcNow,
            StartedAtUtc = _startedAtUtc,
            TotalExceptions = total,
            UniqueTypeCount = recent.Select(e => e.ExceptionType).Distinct().Count(),
            LastOccuredUtc = recent.Count > 0 ? recent[0].TimestampUtc : null,
            BufferCount = recent.Count,
            BufferCapacity = _recentExceptions.Capacity,
            TopExceptions = topExceptions,
            RecentExceptions = recent
        };
    }
}
