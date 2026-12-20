using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.Infrastructures.Identity;
using FTI.SQMS.Web.Infrastructures.MachineLearning;
using FTI.SQMS.Web.Modules.Analytics.Interfaces;
using FTI.SQMS.Web.Modules.Departments.Common.Enums;
using FTI.SQMS.Web.Modules.Queues.Interfaces;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.Modules.Analytics.Models;
using FTI.SQMS.Web.Modules.Queues.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FTI.SQMS.Web.Pages.Dashboard;

public sealed class IndexModel : DashboardPageModel
{
    private readonly IQueueService _queueService;
    private readonly IAnalyticsQueryService _analyticsQueryService;
    private readonly IWaitTimePredictor _waitTimePredictor;

    public IndexModel(
        IUserContext userContext,
        INotyfService toast,
        IAuthorizationService authorizationService,
        IQueueService queueService,
        IAnalyticsQueryService analyticsQueryService,
        IWaitTimePredictor waitTimePredictor)
        : base(userContext, toast, authorizationService)
    {
        _queueService = queueService;
        _analyticsQueryService = analyticsQueryService;
        _waitTimePredictor = waitTimePredictor;
    }

    public DisplayBoardResponse Board { get; private set; } = new();
    public QueueReportResponse TodayReport { get; private set; } = new();
    public WaitTimeModelMetrics MlMetrics { get; private set; } = new(false, 0, 0, 0, null);
    public int TotalWaiting { get; private set; }
    public int OpenDesksCount { get; private set; }
    public string BusiestDepartmentName { get; private set; } = "Informatika";

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!User.IsInRole(AppRoles.SuperAdmin))
            return Redirect("/dashboard/admin/desk");

        var metricsResult = _waitTimePredictor.GetMetrics();
        if (metricsResult.IsSuccess && metricsResult.Value is not null)
            MlMetrics = metricsResult.Value;

        var boardResult = await _queueService.GetDisplayBoardAsync(cancellationToken);
        if (boardResult.IsSuccess && boardResult.Value is not null)
        {
            Board = boardResult.Value;
            TotalWaiting = Board.Departments.Sum(d => d.WaitingCount);
            OpenDesksCount = Board.Departments.Count(d => d.DeskStatus == ServiceDeskStatus.Open);

            var busiest = Board.Departments
                .OrderByDescending(d => d.WaitingCount + d.CompletedTodayCount)
                .FirstOrDefault();

            if (busiest is not null)
                BusiestDepartmentName = busiest.DepartmentName;
        }

        var reportResult = await _analyticsQueryService.GetQueueReportAsync("ALL", 1, cancellationToken);
        if (reportResult.IsSuccess && reportResult.Value is not null)
            TodayReport = reportResult.Value;

        return Page();
    }
}
