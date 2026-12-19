using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.Modules.Analytics.Models;

namespace FTI.SQMS.Web.Modules.Analytics.Interfaces;

public interface IAnalyticsQueryService
{
    public Task<Result<QueueReportResponse>> GetQueueReportAsync(
        string departmentFilter,
        int rangeDays,
        CancellationToken cancellationToken);
}
