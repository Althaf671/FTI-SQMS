using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.Infrastructures.MachineLearning;
using FTI.SQMS.Web.Infrastructures.RateLimiting;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FTI.SQMS.Web.Pages.Dashboard.Settings.MachineLearning;

[EnableRateLimiting(RateLimitingPolicies.LowRateResource)]
public sealed class IndexModel : DashboardPageModel
{
    private readonly IWaitTimeTrainingService _trainingService;

    public IndexModel(
        IUserContext userContext,
        INotyfService notyfService,
        IAuthorizationService authorizationService,
        IWaitTimeTrainingService trainingService)
        : base(userContext, notyfService, authorizationService)
    {
        _trainingService = trainingService;
    }

    public WaitTimeModelMetrics Metrics { get; private set; } = new(false, 0, 0, 0, null);
    public int MinimumSamples { get; } = 20;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await _trainingService.GetLiveSnapshotAsync(cancellationToken);
        if (result.IsSuccess && result.Value is not null)
        {
            Metrics = result.Value;
        }

        return Page();
    }
}
