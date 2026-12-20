using FTI.SQMS.Web.SharedKernel.Interfaces;

namespace FTI.SQMS.Web.Infrastructures.MachineLearning;

internal sealed class WaitTimeRetrainWorker : BackgroundService
{
    private static readonly TimeSpan RetrainInterval = TimeSpan.FromMinutes(5);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WaitTimeRetrainWorker> _logger;

    public WaitTimeRetrainWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<WaitTimeRetrainWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(RetrainInterval);

        do
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var trainingService = scope.ServiceProvider.GetRequiredService<IWaitTimeTrainingService>();
                await trainingService.TriggerRetrainNowAsync(stoppingToken, updateNextRunSchedule: true);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Gagal menjalankan siklus retrain ML.NET.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
