using FTI.SQMS.Web.Modules.Analytics.Models;
using FTI.SQMS.Web.SharedKernel.Models.Storages;

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IQueueReportCsvGenerator
{
    public Task<GeneratedDocumentResponse> GenerateAsync(
        QueueReportResponse report,
        CancellationToken cancellationToken);
}

public interface IQueueReportPdfGenerator
{
    public Task<GeneratedDocumentResponse> GenerateAsync(
        QueueReportResponse report,
        CancellationToken cancellationToken);
}
