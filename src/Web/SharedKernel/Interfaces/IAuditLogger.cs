using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Models.Auditing;

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IAuditLogger
{
    void Log(
        string action,
        string entityType,
        string? entityId = null,
        string? description = null);

    Task<Result<AuditLogListResponse>> GetAuditLogListAsync(
        int page = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default);
}
