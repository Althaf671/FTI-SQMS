using FTI.SQMS.Web.Modules.Queues.Common.Enums;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FTI.SQMS.Web.Infrastructures.MachineLearning;

internal sealed class WaitTimeRetrainWorker : BackgroundService
{
    private static readonly TimeSpan RetrainInterval = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan WibOffset = TimeSpan.FromHours(7);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IWaitTimePredictor _predictor;
    private readonly ILogger<WaitTimeRetrainWorker> _logger;

    public WaitTimeRetrainWorker(
        IServiceScopeFactory scopeFactory,
        IWaitTimePredictor predictor,
        ILogger<WaitTimeRetrainWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _predictor = predictor;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(RetrainInterval);

        do
        {
            try
            {
                await RetrainFromDatabaseAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Gagal memuat data historis untuk retrain ML.NET.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RetrainFromDatabaseAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        var departments = await dbContext.Departments
            .AsNoTracking()
            .ToDictionaryAsync(d => d.Id, d => d.Code, cancellationToken);

        var completedTickets = await dbContext.QueueTickets
            .AsNoTracking()
            .Where(t => t.TicketStatus == QueueTicketStatus.Completed
                && t.StartedAt.HasValue
                && t.CompletedAt.HasValue)
            .OrderByDescending(t => t.IssuedAt)
            .Take(1000)
            .ToListAsync(cancellationToken);

        if (completedTickets.Count == 0)
            return;

        var samples = new List<WaitingTimeInput>(completedTickets.Count);
        foreach (var ticket in completedTickets)
        {
            if (!departments.TryGetValue(ticket.DepartmentId, out var deptCode))
                continue;

            var issuedWib = ticket.IssuedAt.ToOffset(WibOffset);
            var actualWait = (float)Math.Clamp((ticket.StartedAt!.Value - ticket.IssuedAt).TotalMinutes, 0, 180);
            var serviceDuration = (float)Math.Clamp((ticket.CompletedAt!.Value - ticket.StartedAt.Value).TotalMinutes, 1, 60);

            samples.Add(new WaitingTimeInput
            {
                DepartmentCode = deptCode,
                HourOfDay = issuedWib.Hour,
                DayOfWeek = (float)issuedWib.DayOfWeek,
                WaitingAheadCount = Math.Max(0, ticket.SequenceNumber - 1),
                ActiveDeskCount = 1,
                RecentAvgDuration = serviceDuration,
                ActualWaitMinutes = actualWait
            });
        }

        _predictor.Retrain(samples);
    }
}
