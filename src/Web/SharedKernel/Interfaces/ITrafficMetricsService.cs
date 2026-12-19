using FTI.SQMS.Web.Infrastructures.Observability;

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface ITrafficMetricsService
{
    public void Record(
        string method,
        string path,
        int statusCode,
        long durationMs,
        string? clientIp,
        string? userName = null);

    public TrafficSnapshot GetSnapshot();
}