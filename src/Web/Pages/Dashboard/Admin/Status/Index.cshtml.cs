using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.Infrastructures.Identity;
using FTI.SQMS.Web.Modules.Departments.Interfaces;
using FTI.SQMS.Web.Modules.Devices.Common.Enums;
using FTI.SQMS.Web.Modules.Devices.Interfaces;
using FTI.SQMS.Web.SharedKernel.Extensions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.Modules.Departments.Models;
using FTI.SQMS.Web.Modules.Devices.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FTI.SQMS.Web.Pages.Dashboard.Admin.Status;

[Authorize(Policy = AppPermissions.Queues.ManageDesk)]
public sealed class IndexModel : DashboardPageModel
{
    private readonly IDepartmentsQueryService _departmentsQueryService;
    private readonly IDepartmentsCommandService _departmentsCommandService;
    private readonly IDevicesQueryService _devicesQueryService;

    public IndexModel(
        IUserContext userContext,
        INotyfService toast,
        IAuthorizationService authorizationService,
        IDepartmentsQueryService departmentsQueryService,
        IDepartmentsCommandService departmentsCommandService,
        IDevicesQueryService devicesQueryService)
        : base(userContext, toast, authorizationService)
    {
        _departmentsQueryService = departmentsQueryService;
        _departmentsCommandService = departmentsCommandService;
        _devicesQueryService = devicesQueryService;
    }

    [BindProperty(SupportsGet = true)]
    public string? Dept { get; set; }

    public string ActiveDepartmentCode { get; private set; } = string.Empty;
    public bool IsSuperAdmin => _userContext.IsInRole(AppRoles.SuperAdmin);

    public IReadOnlyList<ServiceDeskSummaryResponse> Desks { get; private set; } = [];
    public IReadOnlyList<KioskDeviceSummaryResponse> Devices { get; private set; } = [];
    public IReadOnlyList<AdminOptionResponse> AdminOptions { get; private set; } = [];

    public int OpenDeskCount { get; private set; }
    public int PausedDeskCount { get; private set; }
    public int OnlineDeviceCount { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        if (IsSuperAdmin)
        {
            if (!string.IsNullOrWhiteSpace(Dept))
            {
                ActiveDepartmentCode = Dept.Trim().ToUpperInvariant();
                Response.Cookies.Append("fti_dept_status", ActiveDepartmentCode, new CookieOptions
                {
                    HttpOnly = true,
                    IsEssential = true,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UtcNow.AddDays(7)
                });
            }
            else
            {
                var saved = Request.Cookies["fti_dept_status"];
                ActiveDepartmentCode = !string.IsNullOrWhiteSpace(saved) ? saved : "ALL";
            }
        }
        else
        {
            ActiveDepartmentCode = _userContext.DepartmentCode ?? "IF";
        }

        var deptResult = await _departmentsQueryService.GetStatusOverviewAsync(ActiveDepartmentCode, cancellationToken);
        if (deptResult.IsSuccess && deptResult.Value is not null)
        {
            Desks = deptResult.Value.Desks;
            AdminOptions = deptResult.Value.AdminOptions;
            OpenDeskCount = deptResult.Value.OpenDeskCount;
            PausedDeskCount = deptResult.Value.PausedDeskCount;
        }

        var devResult = await _devicesQueryService.GetAllDevicesAsync(cancellationToken);
        if (devResult.IsSuccess && devResult.Value is not null)
        {
            Devices = devResult.Value;
            OnlineDeviceCount = Devices.Count(d => d.Status == DeviceStatus.Online);
        }
    }

    public async Task<IActionResult> OnPostAssignAdminAsync(
        string serviceDeskId,
        string? assignedAdminUserId,
        string? dept,
        CancellationToken cancellationToken)
    {
        if (!IsSuperAdmin)
            return Forbid();

        var result = await _departmentsCommandService.AssignAdminAsync(serviceDeskId, assignedAdminUserId, cancellationToken);
        if (result.IsFailure)
            _toast.ToastError("Gagal", result.Error.Description ?? "Gagal menugaskan admin.");
        else
            _toast.ToastInfo("Admin Diperbarui", $"Penugasan admin untuk {result.Value} berhasil disimpan.");

        return RedirectToPage(new { dept });
    }

    public async Task<IActionResult> OnPostToggleStatusAsync(
        string serviceDeskId,
        string targetStatus,
        string departmentCode,
        string? dept,
        CancellationToken cancellationToken)
    {
        var result = targetStatus switch
        {
            "Open" => await _departmentsCommandService.OpenDeskAsync(serviceDeskId, departmentCode, cancellationToken),
            "Paused" => await _departmentsCommandService.PauseDeskAsync(serviceDeskId, departmentCode, cancellationToken),
            "Closed" => await _departmentsCommandService.CloseDeskAndClearTodayTicketsAsync(serviceDeskId, departmentCode, cancellationToken),
            _ => SharedKernel.Abstractions.Result<string>.Success(string.Empty)
        };

        if (result.IsFailure)
            _toast.ToastError("Gagal", result.Error.Description ?? "Gagal mengubah status loket.");
        else
            _toast.ToastInfo("Status Diperbarui", $"{result.Value} diubah menjadi {targetStatus}.");

        return RedirectToPage(new { dept });
    }
}
