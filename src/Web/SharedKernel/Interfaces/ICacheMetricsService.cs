using FTI.SQMS.Web.Infrastructures.Observability.CacheObserver;

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface ICacheMetricsService
{
    public CacheSnapshot GetSnapshot();
    public void EvictKey(string key);
    public int FlushAll();
}