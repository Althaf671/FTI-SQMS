using System.Diagnostics;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FTI.SQMS.Web.Infrastructures.Outbox;

internal sealed class OutboxRetentionWorker : BackgroundService
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<OutboxRetentionWorker> _logger;
    private readonly OutboxOptions _options;
    private readonly IJobTrackerService _jobTracker;

    public OutboxRetentionWorker(
        IServiceScopeFactory serviceScopeFactory,
        ILogger<OutboxRetentionWorker> logger,
        IOptions<OutboxOptions> options,
        IJobTrackerService jobTracker)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
        _options = options.Value;
        _jobTracker = jobTracker;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(_options.CleanupIntervalHours));

        do
        {
            var sw = Stopwatch.StartNew();
            try
            {
                var deleted = await CleanUpAsync(stoppingToken);
                sw.Stop();
                _jobTracker.Record(nameof(OutboxRetentionWorker), sw.Elapsed.TotalMilliseconds, deleted);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                sw.Stop();
                _jobTracker.Record(nameof(OutboxRetentionWorker), sw.Elapsed.TotalMilliseconds, 0, isFailed: true, ex.Message);
                _logger.LogWarning(ex, "Outbox: pembersihan outbox messages gagal.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task<int> CleanUpAsync(CancellationToken ct)
    {
        await using var scope = _serviceScopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        var cutOff = DateTimeOffset.UtcNow.AddDays(-_options.RetentionDays);

        var deleted = await db.OutboxMessages
            .Where(x => x.ProcessedAt != null && x.ProcessedAt < cutOff)
            .ExecuteDeleteAsync(ct);

        if (deleted > 0)
        {
            _logger.LogInformation(
                "Outbox retention: {DeletedCount} pesan outbox lama berhasil dihapus.",
                deleted);
        }

        return deleted;
    }
}
