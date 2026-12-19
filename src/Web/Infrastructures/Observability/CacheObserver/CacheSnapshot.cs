namespace FTI.SQMS.Web.Infrastructures.Observability.CacheObserver;

public sealed record CacheEventEntry
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N")[..8];
    public DateTimeOffset TimestampUtc { get; init; }
    public string Operation { get; init; } = string.Empty;
    public string Key { get; init; } = string.Empty;
    public string Caller { get; init; } = "Background";
}

public sealed record ActiveCacheKeySummary
{
    public string Key { get; init; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; init; }
    public DateTimeOffset? LastAccessedUtc { get; init; }
    public long HitCount { get; init; }
}

public sealed record CacheSnapshot
{
    public DateTimeOffset CollectedAtUtc { get; init; }
    public DateTimeOffset StartedAtUtc { get; init; }
    public long TotalHits { get; init; }
    public long TotalMisses { get; init; }
    public long TotalSets { get; init; }
    public long TotalRemoves { get; init; }
    public double HitRatioPercent { get; init; }
    public int ActiveKeyCount { get; init; }
    public int BufferCount { get; init; }
    public int BufferCapacity { get; init; }
    public IReadOnlyList<ActiveCacheKeySummary> ActiveKeys { get; init; } = [];
    public IReadOnlyList<CacheEventEntry> RecentEvents { get; init; } = [];
}