using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.SharedKernel.Models.Auditing;
using Microsoft.EntityFrameworkCore;

namespace FTI.SQMS.Web.Infrastructures.Auditing;

internal sealed class AuditLogger : IAuditLogger
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IUserContext _userContext;
    private readonly IHttpContextAccessor _http;

    public AuditLogger(
        IApplicationDbContext db,
        IUserContext userContext,
        IHttpContextAccessor http)
    {
        _dbContext = db;
        _userContext = userContext;
        _http = http;
    }

    public void Log(
        string action,
        string entityType,
        string? entityId = null,
        string? description = null)
    {
        var actor = _userContext.UserId ?? "anonymous";
        var ip = _http.HttpContext?.Connection.RemoteIpAddress;

        _dbContext.AuditLogs.Add(
            AuditLog.Create(actor, action, entityType, entityId, description, ip));
    }

    public async Task<Result<AuditLogListResponse>> GetAuditLogListAsync(
        int page = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query =
            from auditLog in _dbContext.AuditLogs.AsNoTracking()
            join user in _dbContext.ApplicationUsers.AsNoTracking()
                on auditLog.ActorUserId equals user.Id into users
            from user in users.DefaultIfEmpty()
            orderby
                auditLog.OccurredOn descending,
                auditLog.Id descending
            select new AuditLogResponse
            {
                Id = auditLog.Id,
                ActorUserName = user != null && user.UserName != null
                    ? user.UserName
                    : auditLog.ActorUserId,
                Action = auditLog.Action,
                EntityType = auditLog.EntityType,
                EntityId = auditLog.EntityId,
                Description = auditLog.Description,
                PreviousValues = auditLog.PreviousValues,
                NewValues = auditLog.NewValues,
                IpAddress = auditLog.IpAddress == null ? "-" : auditLog.IpAddress.ToString(),
                OccurredOn = auditLog.OccurredOn
            };

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Result<AuditLogListResponse>.Success(
            new AuditLogListResponse
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            });
    }
}
