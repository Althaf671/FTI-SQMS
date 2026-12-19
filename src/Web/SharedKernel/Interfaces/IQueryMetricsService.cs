using FTI.SQMS.Web.Infrastructures.Observability;

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IQueryMetricsService
{
    public void Record(
        string commandText,
        double durationInMs,
        bool failed = false,
        string? errorMessage = null,
        string? caller = null);

    public QuerySnapshot GetSnapshot();
}