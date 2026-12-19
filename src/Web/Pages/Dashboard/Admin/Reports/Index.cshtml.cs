using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.Infrastructures.Identity;
using FTI.SQMS.Web.Modules.Analytics.Interfaces;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.Modules.Analytics.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FTI.SQMS.Web.Pages.Dashboard.Admin.Reports;

[Authorize(Policy = AppPermissions.Queues.Read)]
public sealed class IndexModel : DashboardPageModel
{
    private readonly IAnalyticsQueryService _analyticsQueryService;
    private readonly IQueueReportCsvGenerator _csvGenerator;
    private readonly IQueueReportPdfGenerator _pdfGenerator;

    public IndexModel(
        IUserContext userContext,
        INotyfService toast,
        IAuthorizationService authorizationService,
        IAnalyticsQueryService analyticsQueryService,
        IQueueReportCsvGenerator csvGenerator,
        IQueueReportPdfGenerator pdfGenerator)
        : base(userContext, toast, authorizationService)
    {
        _analyticsQueryService = analyticsQueryService;
        _csvGenerator = csvGenerator;
        _pdfGenerator = pdfGenerator;
    }

    [BindProperty(SupportsGet = true)]
    public string? Dept { get; set; }

    [BindProperty(SupportsGet = true)]
    public int Range { get; set; } = 7;

    public string ActiveDepartmentCode { get; private set; } = string.Empty;
    public bool IsSuperAdmin => _userContext.IsInRole(AppRoles.SuperAdmin);
    public QueueReportResponse Report { get; private set; } = new();

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        ActiveDepartmentCode = ResolveDepartmentCode();
        var result = await _analyticsQueryService.GetQueueReportAsync(ActiveDepartmentCode, Range, cancellationToken);
        if (result.IsSuccess && result.Value is not null)
            Report = result.Value;
    }

    public async Task<IActionResult> OnGetExportCsvAsync(CancellationToken cancellationToken)
    {
        ActiveDepartmentCode = ResolveDepartmentCode();
        var result = await _analyticsQueryService.GetQueueReportAsync(ActiveDepartmentCode, Range, cancellationToken);
        var report = result.IsSuccess && result.Value is not null ? result.Value : new QueueReportResponse();

        var doc = await _csvGenerator.GenerateAsync(report, cancellationToken);
        return File(doc.Content, doc.ContentType, doc.FileName);
    }

    public async Task<IActionResult> OnGetExportPdfAsync(CancellationToken cancellationToken)
    {
        ActiveDepartmentCode = ResolveDepartmentCode();
        var result = await _analyticsQueryService.GetQueueReportAsync(ActiveDepartmentCode, Range, cancellationToken);
        var report = result.IsSuccess && result.Value is not null ? result.Value : new QueueReportResponse();

        var doc = await _pdfGenerator.GenerateAsync(report, cancellationToken);
        return File(doc.Content, doc.ContentType, doc.FileName);
    }

    private string ResolveDepartmentCode()
    {
        if (!IsSuperAdmin)
            return _userContext.DepartmentCode ?? "IF";

        if (!string.IsNullOrWhiteSpace(Dept))
        {
            var code = Dept.Trim().ToUpperInvariant();
            Response.Cookies.Append("fti_dept_reports", code, new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddDays(7)
            });
            return code;
        }

        var saved = Request.Cookies["fti_dept_reports"];
        return !string.IsNullOrWhiteSpace(saved) ? saved : "ALL";
    }
}
