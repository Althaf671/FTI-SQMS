using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.Infrastructures.MachineLearning;
using FTI.SQMS.Web.Infrastructures.RateLimiting;
using FTI.SQMS.Web.SharedKernel.Extensions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FTI.SQMS.Web.Pages.Dashboard.Settings.MachineLearning;

[EnableRateLimiting(RateLimitingPolicies.LowRateResource)]
public sealed class WorkflowModel : DashboardPageModel
{
    private readonly IWaitTimeTrainingService _trainingService;
    private readonly INotyfService _notyfService;

    public WorkflowModel(
        IUserContext userContext,
        INotyfService notyfService,
        IAuthorizationService authorizationService,
        IWaitTimeTrainingService trainingService)
        : base(userContext, notyfService, authorizationService)
    {
        _trainingService = trainingService;
        _notyfService = notyfService;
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

    public async Task<IActionResult> OnPostTriggerNowAsync(CancellationToken cancellationToken)
    {
        var result = await _trainingService.TriggerRetrainNowAsync(cancellationToken);
        if (result.IsFailure)
        {
            _notyfService.ToastError(
                "Pelatihan Model Gagal",
                result.Error.Description ?? "Gagal melatih ulang model.");
        }
        else
        {
            _notyfService.ToastSuccess(
                "Model Diperbarui",
                "Model ML.NET FastForest berhasil dilatih ulang.");
        }

        return RedirectToPage();
    }
}
