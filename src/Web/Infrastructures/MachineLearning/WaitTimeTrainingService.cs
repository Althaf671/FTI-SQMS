using FTI.SQMS.Web.Modules.Queues.Common.Enums;
using FTI.SQMS.Web.Modules.Queues.Hubs;
using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Errors;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace FTI.SQMS.Web.Infrastructures.MachineLearning;

internal sealed class WaitTimeTrainingService : IWaitTimeTrainingService
{
    private const int MinimumSamples = 20;
    private static readonly TimeSpan RetrainInterval = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan WibOffset = TimeSpan.FromHours(7);

    private readonly IApplicationDbContext _dbContext;
    private readonly IWaitTimePredictor _predictor;
    private readonly IHubContext<QueueHub, IQueueHubClient> _hubContext;

    public WaitTimeTrainingService(
        IApplicationDbContext dbContext,
        IWaitTimePredictor predictor,
        IHubContext<QueueHub, IQueueHubClient> hubContext)
    {
        _dbContext = dbContext;
        _predictor = predictor;
        _hubContext = hubContext;
    }

    public async Task<Result<WaitTimeModelMetrics>> GetLiveSnapshotAsync(CancellationToken cancellationToken)
    {
        var liveCompletedCount = await _dbContext.QueueTickets
            .AsNoTracking()
            .CountAsync(t => t.TicketStatus == QueueTicketStatus.Completed
                && t.StartedAt.HasValue
                && t.CompletedAt.HasValue, cancellationToken);

        var currentResult = _predictor.GetMetrics();
        if (currentResult.IsFailure || currentResult.Value is null)
            return Result<WaitTimeModelMetrics>.Failure(MachineLearningErrors.ModelNotTrained);

        var current = currentResult.Value;
        var stage = current.IsTrained
            ? current.CurrentStage
            : (liveCompletedCount >= MinimumSamples ? "WaitingNextTick" : "ColdStart");

        _predictor.UpdatePipelineState(stage, current.NextRunAtUtc, liveCompletedCount);
        var updated = _predictor.GetMetrics();
        return updated.IsSuccess && updated.Value is not null
            ? Result<WaitTimeModelMetrics>.Success(updated.Value)
            : Result<WaitTimeModelMetrics>.Failure(MachineLearningErrors.ModelNotTrained);
    }

    public async Task<Result<WaitTimeModelMetrics>> TriggerRetrainNowAsync(
        CancellationToken cancellationToken,
        bool updateNextRunSchedule = false)
    {
        DateTimeOffset? nextRun = updateNextRunSchedule
            ? DateTimeOffset.UtcNow.Add(RetrainInterval)
            : null;
        _predictor.UpdatePipelineState("LoadingData", nextRun);
        await BroadcastMetricsAsync();

        var departments = await _dbContext.Departments
            .AsNoTracking()
            .ToDictionaryAsync(d => d.Id, d => d.Code, cancellationToken);

        var completedTickets = await _dbContext.QueueTickets
            .AsNoTracking()
            .Where(t => t.TicketStatus == QueueTicketStatus.Completed
                && t.StartedAt.HasValue
                && t.CompletedAt.HasValue)
            .OrderByDescending(t => t.IssuedAt)
            .Take(1000)
            .ToListAsync(cancellationToken);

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

        if (samples.Count < MinimumSamples)
        {
            _predictor.UpdatePipelineState("ColdStart", nextRun, samples.Count);
            await BroadcastMetricsAsync();
            return Result<WaitTimeModelMetrics>.Failure(
                MachineLearningErrors.DoesNotMeetMinimumSamples(samples.Count, MinimumSamples));
        }

        _predictor.UpdatePipelineState("Training", nextRun, samples.Count);
        await BroadcastMetricsAsync();

        var retrainResult = _predictor.Retrain(samples);
        var finalStage = retrainResult.IsSuccess ? "WaitingNextTick" : "ColdStart";
        _predictor.UpdatePipelineState(finalStage, nextRun, samples.Count);
        await BroadcastMetricsAsync();

        if (retrainResult.IsFailure)
            return Result<WaitTimeModelMetrics>.Failure(retrainResult.Error);

        var updated = _predictor.GetMetrics();
        return updated.IsSuccess && updated.Value is not null
            ? Result<WaitTimeModelMetrics>.Success(updated.Value)
            : Result<WaitTimeModelMetrics>.Failure(MachineLearningErrors.TrainingFailed);
    }

    private async Task BroadcastMetricsAsync()
    {
        var metricsResult = _predictor.GetMetrics();
        if (metricsResult.IsSuccess && metricsResult.Value is not null)
        {
            await _hubContext.Clients
                .Group(QueueHub.MlMonitorGroup)
                .MlPipelineUpdated(metricsResult.Value);
        }
    }
}
