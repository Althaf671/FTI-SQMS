using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.Infrastructures.Identity;
using FTI.SQMS.Web.Modules.Queues.Common.Enums;
using FTI.SQMS.Web.Modules.Queues.Interfaces;
using FTI.SQMS.Web.SharedKernel.Extensions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.Modules.Queues.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FTI.SQMS.Web.Pages.Dashboard.Admin.Queues;

[Authorize(Policy = AppPermissions.Queues.Read)]
public sealed class IndexModel : DashboardPageModel
{
    private readonly IQueuesQueryService _queuesQueryService;
    private readonly IQueueService _queueService;

    public IndexModel(
        IUserContext userContext,
        INotyfService toast,
        IAuthorizationService authorizationService,
        IQueuesQueryService queuesQueryService,
        IQueueService queueService)
        : base(userContext, toast, authorizationService)
    {
        _queuesQueryService = queuesQueryService;
        _queueService = queueService;
    }

    [BindProperty(SupportsGet = true)]
    public string? Dept { get; set; }

    public string ActiveDepartmentCode { get; private set; } = string.Empty;
    public string DepartmentName { get; private set; } = string.Empty;
    public bool IsSuperAdmin => _userContext.IsInRole(AppRoles.SuperAdmin);

    public IReadOnlyList<QueueTicketResponse> Tickets { get; private set; } = [];
    public int WaitingCount { get; private set; }
    public int ActiveServingCount { get; private set; }
    public int CompletedCount { get; private set; }
    public int SkippedOrCancelledCount { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        if (IsSuperAdmin)
        {
            if (!string.IsNullOrWhiteSpace(Dept))
            {
                ActiveDepartmentCode = Dept.Trim().ToUpperInvariant();
                Response.Cookies.Append("fti_dept_queues", ActiveDepartmentCode, new CookieOptions
                {
                    HttpOnly = true,
                    IsEssential = true,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UtcNow.AddDays(7)
                });
            }
            else
            {
                var saved = Request.Cookies["fti_dept_queues"];
                ActiveDepartmentCode = !string.IsNullOrWhiteSpace(saved) && saved != "ALL" ? saved : "IF";
            }
        }
        else
        {
            ActiveDepartmentCode = _userContext.DepartmentCode ?? "IF";
        }

        var result = await _queuesQueryService.GetTodayTicketsByDepartmentAsync(ActiveDepartmentCode, cancellationToken);
        if (result.IsFailure || result.Value is null)
            return;

        DepartmentName = result.Value.DepartmentName;
        Tickets = result.Value.Tickets;
        WaitingCount = result.Value.WaitingCount;
        ActiveServingCount = result.Value.ActiveServingCount;
        CompletedCount = result.Value.CompletedCount;
        SkippedOrCancelledCount = result.Value.SkippedOrCancelledCount;
    }

    public async Task<IActionResult> OnPostIssueWalkInAsync(string departmentCode, CancellationToken cancellationToken)
    {
        var result = await _queueService.IssueTicketAsync(new IssueTicketRequest
        {
            DepartmentCode = departmentCode,
            SourceChannel = TicketSourceChannel.WalkIn
        }, cancellationToken);

        if (result.IsFailure)
            _toast.ToastError("Gagal Terbitkan Tiket", result.Error.Description ?? "Loket sedang tutup.");
        else
            _toast.ToastInfo("Tiket Diterbitkan", $"Nomor antrean {result.Value!.TicketNumber} berhasil dibuat.");

        return RedirectToPage(new { dept = departmentCode });
    }
}
