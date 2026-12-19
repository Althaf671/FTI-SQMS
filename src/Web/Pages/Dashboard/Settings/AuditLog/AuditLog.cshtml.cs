using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.Extensions;
using FTI.SQMS.Web.Infrastructures.RateLimiting;
using FTI.SQMS.Web.SharedKernel.Extensions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.SharedKernel.Models.Auditing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FTI.SQMS.Web.Pages.Dashboard.Settings.AuditLog;

[EnableRateLimiting(RateLimitingPolicies.LowRateResource)]
public class AuditLogModel : DashboardPageModel
{
    private readonly IAuditLogger _auditLogger;

    public AuditLogListResponse Logs { get; private set; } = new();

    public AuditLogModel(
        IUserContext userContext,
        INotyfService notyfService,
        IAuthorizationService authorizationService,
        IAuditLogger auditLogger)
        : base(userContext, notyfService, authorizationService)
    {
        _auditLogger = auditLogger;
    }

    public async Task<IActionResult> OnGetAsync(
        int page = 1,
        int pageSize = 100,
        CancellationToken cancellationToken = default)
    {
        if (!User.IsSuperAdmin())
            return Forbid();

        var res = await _auditLogger.GetAuditLogListAsync(page, pageSize, cancellationToken);
        if (res.IsFailure)
        {
            _toast.ToastError("Gagal", res.Error.Description!);
            return Page();
        }

        Logs = res.Value!;
        return Page();
    }
}
