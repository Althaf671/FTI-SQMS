using FTI.SQMS.Web.Infrastructures.Observability.OutgoingRequestObserver;

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IOutgoingRequestTrackerService
{
    public void Record(
        string method,
        string host,
        string path,
        int? statusCode,
        double durationInMs,
        bool isFailed = false,
        string? errorMessage = null,
        string? caller = null);

    public OutgoingRequestSnapshot GetSnapshot();
}