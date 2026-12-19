using FTI.SQMS.Web.Infrastructures.Observability;

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IExceptionTrackerService
{
    public void Record(
        Exception exception,
        string method,
        string path,
        string? userName,
        string? traceId);

    public ExceptionSnapshot GetSnapshot();
}