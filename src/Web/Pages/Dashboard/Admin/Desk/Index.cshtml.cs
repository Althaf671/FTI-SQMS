using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.Infrastructures.Identity;
using FTI.SQMS.Web.Modules.Departments.Interfaces;
using FTI.SQMS.Web.Modules.Queues.Interfaces;
using FTI.SQMS.Web.SharedKernel.Extensions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.Modules.Queues.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FTI.SQMS.Web.Pages.Dashboard.Admin.Desk;

[Authorize(Policy = AppPermissions.Queues.Read)]
public sealed class IndexModel : DashboardPageModel
{
    private readonly IQueueService _queueService;
    private readonly IDepartmentsCommandService _departmentsCommandService;

    public IndexModel(
        IUserContext userContext,
        INotyfService toast,
        IAuthorizationService authorizationService,
        IQueueService queueService,
        IDepartmentsCommandService departmentsCommandService)
        : base(userContext, toast, authorizationService)
    {
        _queueService = queueService;
        _departmentsCommandService = departmentsCommandService;
    }

    [BindProperty(SupportsGet = true)]
    public string? Dept { get; set; }

    public DepartmentQueueBoardResponse? Board { get; private set; }
    public string ActiveDepartmentCode { get; private set; } = string.Empty;
    public bool IsSuperAdmin => _userContext.IsInRole(AppRoles.SuperAdmin);

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadBoardAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostOpenDeskAsync(string serviceDeskId, string departmentCode, CancellationToken cancellationToken)
    {
        var result = await _departmentsCommandService.OpenDeskAsync(serviceDeskId, departmentCode, cancellationToken);
        if (result.IsFailure)
            _toast.ToastError("Gagal", result.Error.Description ?? "Gagal membuka loket.");
        else
            _toast.ToastInfo("Loket Dibuka", $"{result.Value} sekarang aktif menerima antrean.");

        return RedirectToPage(new { dept = departmentCode });
    }

    public async Task<IActionResult> OnPostPauseDeskAsync(string serviceDeskId, string departmentCode, CancellationToken cancellationToken)
    {
        var result = await _departmentsCommandService.PauseDeskAsync(serviceDeskId, departmentCode, cancellationToken);
        if (result.IsFailure)
            _toast.ToastError("Gagal", result.Error.Description ?? "Gagal menjeda loket.");
        else
            _toast.ToastInfo("Loket Dijeda", $"{result.Value} sedang istirahat.");

        return RedirectToPage(new { dept = departmentCode });
    }

    public async Task<IActionResult> OnPostCloseDeskAsync(string serviceDeskId, string departmentCode, CancellationToken cancellationToken)
    {
        var result = await _departmentsCommandService.CloseDeskAndClearTodayTicketsAsync(serviceDeskId, departmentCode, cancellationToken);
        if (result.IsFailure)
            _toast.ToastError("Gagal", result.Error.Description ?? "Gagal menutup loket.");
        else
            _toast.ToastInfo("Loket Ditutup", $"{result.Value} ditutup dan seluruh tiket hari ini telah dihapus.");

        return RedirectToPage(new { dept = departmentCode });
    }

    public async Task<IActionResult> OnPostCallNextAsync(string departmentCode, string serviceDeskId, CancellationToken cancellationToken)
    {
        var result = await _queueService.CallNextAsync(departmentCode, serviceDeskId, cancellationToken);
        if (result.IsFailure)
            _toast.ToastError("Tidak Dapat Memanggil", result.Error.Description ?? "Tidak ada antrean menunggu.");
        else
            _toast.ToastInfo("Memanggil Antrean", $"Nomor {result.Value!.TicketNumber} dipanggil.");

        return RedirectToPage(new { dept = departmentCode });
    }

    public async Task<IActionResult> OnPostRecallAsync(string ticketId, string departmentCode, CancellationToken cancellationToken)
    {
        var result = await _queueService.RecallAsync(ticketId, cancellationToken);
        if (result.IsFailure)
            _toast.ToastError("Gagal Recall", result.Error.Description ?? "Gagal memanggil ulang.");
        else
            _toast.ToastInfo("Panggil Ulang", $"Nomor {result.Value!.TicketNumber} dipanggil ulang.");

        return RedirectToPage(new { dept = departmentCode });
    }

    public async Task<IActionResult> OnPostStartServingAsync(string ticketId, string departmentCode, CancellationToken cancellationToken)
    {
        var result = await _queueService.StartServingAsync(ticketId, cancellationToken);
        if (result.IsFailure)
            _toast.ToastError("Gagal", result.Error.Description ?? "Gagal memulai layanan.");
        else
            _toast.ToastInfo("Melayani", "Status tiket diubah menjadi Sedang Dilayani.");

        return RedirectToPage(new { dept = departmentCode });
    }

    public async Task<IActionResult> OnPostCompleteAsync(string ticketId, string departmentCode, CancellationToken cancellationToken)
    {
        var result = await _queueService.CompleteAsync(ticketId, cancellationToken);
        if (result.IsFailure)
            _toast.ToastError("Gagal", result.Error.Description ?? "Gagal menyelesaikan tiket.");
        else
            _toast.ToastInfo("Selesai", "Layanan tiket telah selesai.");

        return RedirectToPage(new { dept = departmentCode });
    }

    public async Task<IActionResult> OnPostSkipAsync(string ticketId, string departmentCode, CancellationToken cancellationToken)
    {
        var result = await _queueService.SkipAsync(ticketId, cancellationToken);
        if (result.IsFailure)
            _toast.ToastError("Gagal", result.Error.Description ?? "Gagal melewati tiket.");
        else
            _toast.ToastInfo("Dilewati", "Tiket dipindahkan ke daftar dilewati.");

        return RedirectToPage(new { dept = departmentCode });
    }

    private async Task LoadBoardAsync(CancellationToken cancellationToken)
    {
        if (IsSuperAdmin)
        {
            if (!string.IsNullOrWhiteSpace(Dept))
            {
                ActiveDepartmentCode = Dept.Trim().ToUpperInvariant();
                Response.Cookies.Append("fti_dept_desk", ActiveDepartmentCode, new CookieOptions
                {
                    HttpOnly = true,
                    IsEssential = true,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UtcNow.AddDays(7)
                });
            }
            else
            {
                var saved = Request.Cookies["fti_dept_desk"];
                ActiveDepartmentCode = !string.IsNullOrWhiteSpace(saved) && saved != "ALL" ? saved : "IF";
            }
        }
        else
        {
            ActiveDepartmentCode = _userContext.DepartmentCode ?? "IF";
        }

        var displayResult = await _queueService.GetDisplayBoardAsync(cancellationToken);
        if (displayResult.IsSuccess && displayResult.Value is not null)
        {
            Board = displayResult.Value.Departments
                .FirstOrDefault(d => string.Equals(d.DepartmentCode, ActiveDepartmentCode, StringComparison.OrdinalIgnoreCase));
        }
    }
}
