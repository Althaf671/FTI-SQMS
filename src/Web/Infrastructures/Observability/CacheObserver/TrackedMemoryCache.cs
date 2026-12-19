using System.Collections.Concurrent;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace FTI.SQMS.Web.Infrastructures.Observability.CacheObserver;

internal sealed class TrackedMemoryCache : IMemoryCache, ICacheMetricsService
{
    private const int BufferSize = 100;

    private readonly IHttpContextAccessor _httpContextAccessor;

    private readonly MemoryCache _inner = new(new MemoryCacheOptions());
    private readonly RingBuffer<CacheEventEntry> _recentEvents = new(BufferSize);
    private readonly ConcurrentDictionary<string, CacheKeyMeta> _activeKeys = new(StringComparer.Ordinal);
    private readonly DateTimeOffset _startedAtUtc = DateTimeOffset.UtcNow;

    private long _hits;
    private long _misses;
    private long _sets;
    private long _removes;

    public TrackedMemoryCache(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private string GetCaller()
    {
        var ctx = _httpContextAccessor.HttpContext;
        if (ctx is null)
            return "Background";

        return $"{ctx.Request.Method} {ctx.Request.Path.Value ?? "/"}";
    }

    public bool TryGetValue(object key, out object? value)
    {
        var keyStr = key.ToString() ?? string.Empty;
        var found = _inner.TryGetValue(key, out value);
        var now = DateTimeOffset.UtcNow;

        if (found)
        {
            Interlocked.Increment(ref _hits);
            if (_activeKeys.TryGetValue(keyStr, out var meta))
            {
                lock (meta.Sync)
                {
                    meta.HitCount++;
                    meta.LastAccessedUtc = now;
                }
            }

            _recentEvents.Add(new CacheEventEntry
            {
                TimestampUtc = now,
                Operation = "HIT",
                Key = keyStr,
                Caller = GetCaller()
            });
        }
        else
        {
            Interlocked.Increment(ref _misses);
            _activeKeys.TryRemove(keyStr, out _);

            _recentEvents.Add(new CacheEventEntry
            {
                TimestampUtc = now,
                Operation = "MISS",
                Key = keyStr,
                Caller = GetCaller()
            });
        }

        return found;
    }

    public ICacheEntry CreateEntry(object key)
    {
        var keyStr = key.ToString() ?? string.Empty;
        var now = DateTimeOffset.UtcNow;
        var entry = _inner.CreateEntry(key);

        entry.RegisterPostEvictionCallback((evictedKey, _, reason, _) =>
        {
            if (reason != EvictionReason.Replaced)
            {
                var k = evictedKey?.ToString() ?? string.Empty;
                _activeKeys.TryRemove(k, out _);
            }
        });

        _activeKeys[keyStr] = new CacheKeyMeta(now);
        Interlocked.Increment(ref _sets);

        _recentEvents.Add(new CacheEventEntry
        {
            TimestampUtc = now,
            Operation = "SET",
            Key = keyStr,
            Caller = GetCaller()
        });

        return entry;
    }

    public void Remove(object key)
    {
        var keyStr = key.ToString() ?? string.Empty;
        _inner.Remove(key);
        _activeKeys.TryRemove(keyStr, out _);
        Interlocked.Increment(ref _removes);

        _recentEvents.Add(new CacheEventEntry
        {
            TimestampUtc = DateTimeOffset.UtcNow,
            Operation = "REMOVE",
            Key = keyStr,
            Caller = GetCaller()
        });
    }

    public void EvictKey(string key)
    {
        if (!string.IsNullOrWhiteSpace(key))
        {
            Remove(key);
        }
    }

    public int FlushAll()
    {
        var keys = _activeKeys.Keys.ToArray();
        foreach (var key in keys)
        {
            Remove(key);
        }

        return keys.Length;
    }

    public CacheSnapshot GetSnapshot()
    {
        var hits = Interlocked.Read(ref _hits);
        var misses = Interlocked.Read(ref _misses);
        var sets = Interlocked.Read(ref _sets);
        var removes = Interlocked.Read(ref _removes);

        var totalLookups = hits + misses;
        var hitRatio = totalLookups > 0 ? Math.Round((double)hits / totalLookups * 100, 1) : 0;

        var activeKeys = _activeKeys
            .Select(kvp =>
            {
                var meta = kvp.Value;
                lock (meta.Sync)
                {
                    return new ActiveCacheKeySummary
                    {
                        Key = kvp.Key,
                        CreatedAtUtc = meta.CreatedAtUtc,
                        LastAccessedUtc = meta.LastAccessedUtc,
                        HitCount = meta.HitCount
                    };
                }
            })
            .OrderByDescending(k => k.HitCount)
            .ThenByDescending(k => k.LastAccessedUtc ?? k.CreatedAtUtc)
            .ToArray();

        var recent = _recentEvents.GetSnapshot();

        return new CacheSnapshot
        {
            CollectedAtUtc = DateTimeOffset.UtcNow,
            StartedAtUtc = _startedAtUtc,
            TotalHits = hits,
            TotalMisses = misses,
            TotalSets = sets,
            TotalRemoves = removes,
            HitRatioPercent = hitRatio,
            ActiveKeyCount = activeKeys.Length,
            BufferCount = recent.Count,
            BufferCapacity = _recentEvents.Capacity,
            ActiveKeys = activeKeys,
            RecentEvents = recent
        };
    }

    public void Dispose()
    {
        _inner.Dispose();
    }

    private sealed class CacheKeyMeta(DateTimeOffset createdAtUtc)
    {
        public Lock Sync { get; } = new();
        public DateTimeOffset CreatedAtUtc { get; } = createdAtUtc;
        public DateTimeOffset? LastAccessedUtc;
        public long HitCount;
    }
}
