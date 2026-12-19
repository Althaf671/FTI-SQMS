using FTI.SQMS.Web.Infrastructures.Observability.JobObserver;

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IJobTrackerService
{
    public void Record(
        string jobName,
        double durationInMs,
        int itemProcessed = 0,
        bool isFailed = false,
        string? errorMessage = null);

    public JobSnapshot GetSnapshot();
}