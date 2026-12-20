using FTI.SQMS.Web.Infrastructures.MachineLearning;
using FTI.SQMS.Web.Modules.Departments.Common.Enums;
using FTI.SQMS.Web.Modules.Departments.Common.Errors;
using FTI.SQMS.Web.Modules.Devices.Common.Errors;
using FTI.SQMS.Web.Modules.Queues.Common.Enums;
using FTI.SQMS.Web.Modules.Queues.Common.Errors;
using FTI.SQMS.Web.Modules.Queues.Domain;
using FTI.SQMS.Web.Modules.Queues.Hubs;
using FTI.SQMS.Web.Modules.Queues.Interfaces;
using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.Modules.Queues.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace FTI.SQMS.Web.Modules.Queues.Services;

internal sealed class QueueService : IQueueService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IUserContext _userContext;
    private readonly IHubContext<QueueHub, IQueueHubClient> _hubContext;
    private readonly IWaitTimePredictor _waitTimePredictor;

    public QueueService(
        IApplicationDbContext dbContext,
        IUserContext userContext,
        IHubContext<QueueHub, IQueueHubClient> hubContext,
        IWaitTimePredictor waitTimePredictor)
    {
        _dbContext = dbContext;
        _userContext = userContext;
        _hubContext = hubContext;
        _waitTimePredictor = waitTimePredictor;
    }

    public async Task<Result<QueueTicketResponse>> CallNextAsync(
        string departmentCode,
        string serviceDeskId,
        CancellationToken cancellationToken)
    {
        var normalizedDeptCode = departmentCode.Trim().ToUpperInvariant();

        var department = await _dbContext.Departments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Code == normalizedDeptCode, cancellationToken);

        if (department is null)
            return Result<QueueTicketResponse>.Failure(DepartmentErrors.NotFound);

        var desk = await _dbContext.ServiceDesks
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == serviceDeskId && d.DepartmentId == department.Id, cancellationToken);

        if (desk is null)
            return Result<QueueTicketResponse>.Failure(ServiceDeskErrors.NotFound);

        if (desk.DeskStatus != ServiceDeskStatus.Open)
            return Result<QueueTicketResponse>.Failure(ServiceDeskErrors.DeskNotOpen);

        var today = GetTodayWib();
        var session = await _dbContext.QueueSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.DepartmentId == department.Id && s.ServiceDate == today, cancellationToken);

        if (session is null)
            return Result<QueueTicketResponse>.Failure(QueueTicketErrors.NotFound);

        var nextTicket = await _dbContext.QueueTickets
            .Where(t => t.QueueSessionId == session.Id && t.TicketStatus == QueueTicketStatus.Waiting)
            .OrderBy(t => t.SequenceNumber)
            .FirstOrDefaultAsync(cancellationToken);

        if (nextTicket is null)
            return Result<QueueTicketResponse>.Failure(QueueTicketErrors.NotFound);

        var callResult = nextTicket.Call(desk.Id, _userContext.UserId ?? "SYSTEM");
        if (callResult.IsFailure)
            return Result<QueueTicketResponse>.Failure(callResult.Error);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await BroadcastTicketCalledAsync(nextTicket, department.Code, department.Name, desk.Name, isRecall: false);
        await BroadcastQueueUpdatedAsync(department.Code, cancellationToken);

        return Result<QueueTicketResponse>.Success(MapTicket(nextTicket, department.Code, desk.Name));
    }

    public async Task<Result> CancelAsync(
        string ticketId,
        CancellationToken cancellationToken)
    {
        var ticket = await _dbContext.QueueTickets
            .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);

        if (ticket is null)
            return Result.Failure(QueueTicketErrors.NotFound);

        var result = ticket.Cancel();
        if (result.IsFailure)
            return result;

        await _dbContext.SaveChangesAsync(cancellationToken);
        await BroadcastByDepartmentIdAsync(ticket.DepartmentId, cancellationToken);

        var liveCompleted = await _dbContext.QueueTickets
            .AsNoTracking()
            .CountAsync(t => t.TicketStatus == QueueTicketStatus.Completed
                && t.StartedAt.HasValue
                && t.CompletedAt.HasValue, cancellationToken);
        var currentMetrics = _waitTimePredictor.GetMetrics();
        if (currentMetrics.IsSuccess && currentMetrics.Value is not null)
        {
            _waitTimePredictor.UpdatePipelineState(
                currentMetrics.Value.CurrentStage,
                currentMetrics.Value.NextRunAtUtc,
                liveCompleted);
            var updated = _waitTimePredictor.GetMetrics();
            if (updated.IsSuccess && updated.Value is not null)
            {
                await _hubContext.Clients
                    .Group(QueueHub.MlMonitorGroup)
                    .MlPipelineUpdated(updated.Value);
            }
        }

        return Result.Success;
    }

    public async Task<Result> CompleteAsync(
        string ticketId,
        CancellationToken cancellationToken)
    {
        var ticket = await _dbContext.QueueTickets
            .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);

        if (ticket is null)
            return Result.Failure(QueueTicketErrors.NotFound);

        if (!await IsDepartmentDeskOpenAsync(ticket.DepartmentId, cancellationToken))
            return Result.Failure(ServiceDeskErrors.DeskNotOpen);

        var result = ticket.Complete();
        if (result.IsFailure)
            return result;

        await _dbContext.SaveChangesAsync(cancellationToken);
        await BroadcastByDepartmentIdAsync(ticket.DepartmentId, cancellationToken);

        var liveCompleted = await _dbContext.QueueTickets
            .AsNoTracking()
            .CountAsync(t => t.TicketStatus == QueueTicketStatus.Completed
                && t.StartedAt.HasValue
                && t.CompletedAt.HasValue, cancellationToken);
        var currentMetrics = _waitTimePredictor.GetMetrics();
        if (currentMetrics.IsSuccess && currentMetrics.Value is not null)
        {
            _waitTimePredictor.UpdatePipelineState(
                currentMetrics.Value.CurrentStage,
                currentMetrics.Value.NextRunAtUtc,
                liveCompleted);
            var updated = _waitTimePredictor.GetMetrics();
            if (updated.IsSuccess && updated.Value is not null)
            {
                await _hubContext.Clients
                    .Group(QueueHub.MlMonitorGroup)
                    .MlPipelineUpdated(updated.Value);
            }
        }

        return Result.Success;
    }

    public async Task<Result<DepartmentQueueBoardResponse>> GetDepartmentBoardAsync(
        CancellationToken cancellationToken)
    {
        var deptCode = _userContext.DepartmentCode;
        if (string.IsNullOrWhiteSpace(deptCode))
            return Result<DepartmentQueueBoardResponse>.Failure(DepartmentErrors.NotFound);

        var boardResult = await GetDisplayBoardAsync(cancellationToken);
        if (boardResult.IsFailure)
            return Result<DepartmentQueueBoardResponse>.Failure(boardResult.Error);

        var deptBoard = boardResult.Value!.Departments
            .FirstOrDefault(d => string.Equals(d.DepartmentCode, deptCode, StringComparison.OrdinalIgnoreCase));

        if (deptBoard is null)
            return Result<DepartmentQueueBoardResponse>.Failure(DepartmentErrors.NotFound);

        return Result<DepartmentQueueBoardResponse>.Success(deptBoard);
    }

    public async Task<Result<DisplayBoardResponse>> GetDisplayBoardAsync(
        CancellationToken cancellationToken)
    {
        var today = GetTodayWib();

        var departments = await _dbContext.Departments
            .AsNoTracking()
            .Where(d => d.IsActive)
            .OrderBy(d => d.Code)
            .ToListAsync(cancellationToken);

        var desks = await _dbContext.ServiceDesks
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var deskMap = desks.ToDictionary(d => d.Id, d => d.Name);

        var sessionIds = await _dbContext.QueueSessions
            .AsNoTracking()
            .Where(s => s.ServiceDate == today)
            .Select(s => s.Id)
            .ToListAsync(cancellationToken);

        var tickets = sessionIds.Count > 0
            ? await _dbContext.QueueTickets
                .AsNoTracking()
                .Where(t => sessionIds.Contains(t.QueueSessionId))
                .OrderBy(t => t.SequenceNumber)
                .ToListAsync(cancellationToken)
            : [];

        var deptBoards = new List<DepartmentQueueBoardResponse>(departments.Count);

        foreach (var dept in departments)
        {
            var deptDesks = desks.Where(d => d.DepartmentId == dept.Id).ToList();
            var primaryDesk = deptDesks.FirstOrDefault(d => d.DeskStatus == ServiceDeskStatus.Open)
                ?? deptDesks.FirstOrDefault();

            var deptTickets = tickets.Where(t => t.DepartmentId == dept.Id).ToList();

            var currentTicket = deptTickets
                .Where(t => t.TicketStatus is QueueTicketStatus.Called or QueueTicketStatus.Serving)
                .OrderByDescending(t => t.CalledAt)
                .FirstOrDefault();

            var waitingList = deptTickets
                .Where(t => t.TicketStatus == QueueTicketStatus.Waiting)
                .Select(t => MapTicket(t, dept.Code, ResolveDeskName(t.ServiceDeskId, deskMap)))
                .ToList();

            var skippedList = deptTickets
                .Where(t => t.TicketStatus == QueueTicketStatus.Skipped)
                .Select(t => MapTicket(t, dept.Code, ResolveDeskName(t.ServiceDeskId, deskMap)))
                .ToList();

            var completedToday = deptTickets.Count(t => t.TicketStatus == QueueTicketStatus.Completed);
            var avgMinutes = await CalculateAverageServiceMinutesAsync(dept.Id, cancellationToken);
            var openDesksCount = deptDesks.Count(d => d.DeskStatus == ServiceDeskStatus.Open);
            var estimatedWait = waitingList.Count == 0
                ? 0
                : EstimateWaitMinutes(dept.Code, waitingList.Count, avgMinutes, openDesksCount);

            deptBoards.Add(new DepartmentQueueBoardResponse
            {
                DepartmentId = dept.Id,
                DepartmentCode = dept.Code,
                DepartmentName = dept.Name,
                ActiveServiceDeskId = primaryDesk?.Id,
                ActiveServiceDeskName = primaryDesk?.Name,
                DeskStatus = primaryDesk?.DeskStatus ?? ServiceDeskStatus.Closed,
                CurrentTicket = currentTicket is not null
                    ? MapTicket(currentTicket, dept.Code, ResolveDeskName(currentTicket.ServiceDeskId, deskMap))
                    : null,
                WaitingList = waitingList,
                SkippedList = skippedList,
                WaitingCount = waitingList.Count,
                CompletedTodayCount = completedToday,
                EstimatedWaitMinutes = estimatedWait,
                CrowdingLevel = DetermineCrowdingLevel(waitingList.Count)
            });
        }

        return Result<DisplayBoardResponse>.Success(new DisplayBoardResponse
        {
            ServiceDate = today,
            GeneratedAt = DateTimeOffset.UtcNow,
            Departments = deptBoards
        });
    }

    public async Task<Result<IssueTicketResponse>> IssueTicketAsync(
        IssueTicketRequest request,
        CancellationToken cancellationToken)
    {
        var departmentCode = request.DepartmentCode.Trim().ToUpperInvariant();
        var deviceCode = request.DeviceCode?.Trim().ToUpperInvariant();

        var existingDept = await _dbContext.Departments
            .Where(x => x.Code == departmentCode && x.IsActive)
            .FirstOrDefaultAsync(cancellationToken);
        if (existingDept is null)
            return Result<IssueTicketResponse>.Failure(DepartmentErrors.NotFound);

        var hasAvailableDesk = await _dbContext.ServiceDesks
            .AnyAsync(
                d => d.DepartmentId == existingDept.Id && d.DeskStatus != ServiceDeskStatus.Closed,
                cancellationToken);
        if (!hasAvailableDesk)
            return Result<IssueTicketResponse>.Failure(ServiceDeskErrors.AllDesksClosed);

        string? kioskDeviceId = null;
        if (!string.IsNullOrWhiteSpace(deviceCode))
        {
            var kioskDeviceQuery = await _dbContext.KioskDevices
                .AsNoTracking()
                .Where(d => d.DeviceCode == deviceCode)
                .Select(d => d.Id)
                .FirstOrDefaultAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(kioskDeviceQuery))
                return Result<IssueTicketResponse>.Failure(KioskDeviceErrors.NotFound);

            kioskDeviceId = kioskDeviceQuery;
        }

        var today = DateOnly
            .FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).DateTime);

        var todaysSession = await _dbContext.QueueSessions
            .Where(x => x.DepartmentId == existingDept.Id && x.ServiceDate == today)
            .FirstOrDefaultAsync(cancellationToken);
        if (todaysSession is null)
        {
            var session = QueueSession.Create(
                today,
                DateTimeOffset.UtcNow.ToUniversalTime(),
                existingDept.Id);
            if (session.IsFailure)
                return Result<IssueTicketResponse>.Failure(session.Error);

            todaysSession = session.Value!;
            _dbContext.QueueSessions.Add(session.Value!);
        }

        var nextSequence = todaysSession.NextSequence();
        if (nextSequence.IsFailure)
            return Result<IssueTicketResponse>.Failure(nextSequence.Error);

        var waitingAhead = await _dbContext.QueueTickets
            .CountAsync(t =>
                t.QueueSessionId == todaysSession.Id
                && t.TicketStatus == QueueTicketStatus.Waiting,
                cancellationToken);

        var avgServiceMinutes = await CalculateAverageServiceMinutesAsync(existingDept.Id, cancellationToken);
        var estimatedWaitMinutes = EstimateWaitMinutes(existingDept.Code, waitingAhead, avgServiceMinutes, activeDeskCount: 1);
        var crowdingLevel = DetermineCrowdingLevel(waitingAhead + 1);

        var prefix = string.IsNullOrWhiteSpace(existingDept.TicketPrefix)
            ? existingDept.Code
            : existingDept.TicketPrefix;

        var ticketResult = QueueTicket.Create(
            queueSessionId: todaysSession.Id,
            departmentId: existingDept.Id,
            ticketPrefix: prefix,
            sequenceNumber: nextSequence.Value,
            sourceChannel: request.SourceChannel,
            serviceCategory: request.ServiceCategory,
            estimatedWaitMinutes: estimatedWaitMinutes,
            kioskDeviceId: kioskDeviceId);

        if (ticketResult.IsFailure)
            return Result<IssueTicketResponse>.Failure(ticketResult.Error);

        var ticket = ticketResult.Value!;
        _dbContext.QueueTickets.Add(ticket);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await BroadcastQueueUpdatedAsync(existingDept.Code, cancellationToken);

        return Result<IssueTicketResponse>.Success(new IssueTicketResponse
        {
            TicketId = ticket.Id,
            TicketNumber = ticket.TicketNumber,
            SequenceNumber = ticket.SequenceNumber,
            DepartmentCode = existingDept.Code,
            DepartmentName = existingDept.Name,
            WaitingAheadCount = waitingAhead,
            EstimatedWaitMinutes = estimatedWaitMinutes,
            CrowdingLevel = crowdingLevel,
            IssuedAt = ticket.IssuedAt
        });
    }

    public async Task<Result<QueueTicketResponse>> RecallAsync(
        string ticketId,
        CancellationToken cancellationToken)
    {
        var ticket = await _dbContext.QueueTickets
            .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);

        if (ticket is null)
            return Result<QueueTicketResponse>.Failure(QueueTicketErrors.NotFound);

        if (!await IsDepartmentDeskOpenAsync(ticket.DepartmentId, cancellationToken))
            return Result<QueueTicketResponse>.Failure(ServiceDeskErrors.DeskNotOpen);

        var recallResult = ticket.Recall();
        if (recallResult.IsFailure)
            return Result<QueueTicketResponse>.Failure(recallResult.Error);

        await _dbContext.SaveChangesAsync(cancellationToken);

        var department = await _dbContext.Departments
            .AsNoTracking()
            .FirstAsync(d => d.Id == ticket.DepartmentId, cancellationToken);

        var deskName = ticket.ServiceDeskId is not null
            ? await _dbContext.ServiceDesks
                .AsNoTracking()
                .Where(d => d.Id == ticket.ServiceDeskId)
                .Select(d => d.Name)
                .FirstOrDefaultAsync(cancellationToken) ?? "Loket"
            : "Loket";

        await BroadcastTicketCalledAsync(ticket, department.Code, department.Name, deskName, isRecall: true);
        await BroadcastQueueUpdatedAsync(department.Code, cancellationToken);

        return Result<QueueTicketResponse>.Success(MapTicket(ticket, department.Code, deskName));
    }

    public async Task<Result> SkipAsync(
        string ticketId,
        CancellationToken cancellationToken)
    {
        var ticket = await _dbContext.QueueTickets
            .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);

        if (ticket is null)
            return Result.Failure(QueueTicketErrors.NotFound);

        if (!await IsDepartmentDeskOpenAsync(ticket.DepartmentId, cancellationToken))
            return Result.Failure(ServiceDeskErrors.DeskNotOpen);

        var result = ticket.Skip();
        if (result.IsFailure)
            return result;

        await _dbContext.SaveChangesAsync(cancellationToken);
        await BroadcastByDepartmentIdAsync(ticket.DepartmentId, cancellationToken);

        var liveCompleted = await _dbContext.QueueTickets
            .AsNoTracking()
            .CountAsync(t => t.TicketStatus == QueueTicketStatus.Completed
                && t.StartedAt.HasValue
                && t.CompletedAt.HasValue, cancellationToken);
        var currentMetrics = _waitTimePredictor.GetMetrics();
        if (currentMetrics.IsSuccess && currentMetrics.Value is not null)
        {
            _waitTimePredictor.UpdatePipelineState(
                currentMetrics.Value.CurrentStage,
                currentMetrics.Value.NextRunAtUtc,
                liveCompleted);
            var updated = _waitTimePredictor.GetMetrics();
            if (updated.IsSuccess && updated.Value is not null)
            {
                await _hubContext.Clients
                    .Group(QueueHub.MlMonitorGroup)
                    .MlPipelineUpdated(updated.Value);
            }
        }

        return Result.Success;
    }

    public async Task<Result> StartServingAsync(
        string ticketId,
        CancellationToken cancellationToken)
    {
        var ticket = await _dbContext.QueueTickets
            .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);

        if (ticket is null)
            return Result.Failure(QueueTicketErrors.NotFound);

        if (!await IsDepartmentDeskOpenAsync(ticket.DepartmentId, cancellationToken))
            return Result.Failure(ServiceDeskErrors.DeskNotOpen);

        var result = ticket.StartServing();
        if (result.IsFailure)
            return result;

        await _dbContext.SaveChangesAsync(cancellationToken);
        await BroadcastByDepartmentIdAsync(ticket.DepartmentId, cancellationToken);

        var liveCompleted = await _dbContext.QueueTickets
            .AsNoTracking()
            .CountAsync(t => t.TicketStatus == QueueTicketStatus.Completed
                && t.StartedAt.HasValue
                && t.CompletedAt.HasValue, cancellationToken);
        var currentMetrics = _waitTimePredictor.GetMetrics();
        if (currentMetrics.IsSuccess && currentMetrics.Value is not null)
        {
            _waitTimePredictor.UpdatePipelineState(
                currentMetrics.Value.CurrentStage,
                currentMetrics.Value.NextRunAtUtc,
                liveCompleted);
            var updated = _waitTimePredictor.GetMetrics();
            if (updated.IsSuccess && updated.Value is not null)
            {
                await _hubContext.Clients
                    .Group(QueueHub.MlMonitorGroup)
                    .MlPipelineUpdated(updated.Value);
            }
        }

        return Result.Success;
    }

    private int EstimateWaitMinutes(
        string departmentCode,
        int waitingAhead,
        int avgServiceMinutes,
        int activeDeskCount)
    {
        var nowWib = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7));
        var prediction = _waitTimePredictor.PredictWaitMinutes(new WaitingTimeInput
        {
            DepartmentCode = departmentCode,
            HourOfDay = nowWib.Hour,
            DayOfWeek = (float)nowWib.DayOfWeek,
            WaitingAheadCount = waitingAhead,
            ActiveDeskCount = Math.Max(1, activeDeskCount),
            RecentAvgDuration = avgServiceMinutes
        });

        if (prediction.IsSuccess && prediction.Value.HasValue)
            return prediction.Value.Value;

        return waitingAhead * avgServiceMinutes;
    }

    private Task<bool> IsDepartmentDeskOpenAsync(
        string departmentId,
        CancellationToken cancellationToken)
    {
        return _dbContext.ServiceDesks
            .AsNoTracking()
            .AnyAsync(d => d.DepartmentId == departmentId && d.DeskStatus == ServiceDeskStatus.Open, cancellationToken);
    }

    private async Task<int> CalculateAverageServiceMinutesAsync(
        string departmentId,
        CancellationToken cancellationToken)
    {
        var completed = await _dbContext.QueueTickets
            .AsNoTracking()
            .Where(t => t.DepartmentId == departmentId
                && t.TicketStatus == QueueTicketStatus.Completed
                && t.StartedAt != null
                && t.CompletedAt != null)
            .OrderByDescending(t => t.CompletedAt)
            .Take(20)
            .Select(t => new { t.StartedAt, t.CompletedAt })
            .ToListAsync(cancellationToken);

        if (completed.Count == 0)
            return 5;

        var avg = completed.Average(x => (x.CompletedAt!.Value - x.StartedAt!.Value).TotalMinutes);
        return Math.Max(1, (int)Math.Round(avg));
    }

    private async Task BroadcastQueueUpdatedAsync(
        string departmentCode,
        CancellationToken cancellationToken)
    {
        var boardResult = await GetDisplayBoardAsync(cancellationToken);
        if (boardResult.IsFailure)
            return;

        await _hubContext.Clients
            .Groups(QueueHub.DisplayGroup, QueueHub.DepartmentGroup(departmentCode))
            .QueueUpdated(boardResult.Value!);
    }

    private Task BroadcastTicketCalledAsync(
        QueueTicket ticket,
        string departmentCode,
        string departmentName,
        string serviceDeskName,
        bool isRecall)
    {
        var notification = new TicketCalledNotification
        {
            TicketNumber = ticket.TicketNumber,
            DepartmentCode = departmentCode,
            DepartmentName = departmentName,
            ServiceDeskName = serviceDeskName,
            IsRecall = isRecall,
            CalledAt = ticket.CalledAt ?? DateTimeOffset.UtcNow
        };

        return _hubContext.Clients
            .Groups(QueueHub.DisplayGroup, QueueHub.DepartmentGroup(departmentCode))
            .TicketCalled(notification);
    }

    private async Task BroadcastByDepartmentIdAsync(string departmentId, CancellationToken cancellationToken)
    {
        var deptCode = await _dbContext.Departments
            .AsNoTracking()
            .Where(d => d.Id == departmentId)
            .Select(d => d.Code)
            .FirstOrDefaultAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(deptCode))
            await BroadcastQueueUpdatedAsync(deptCode, cancellationToken);
    }

    private static string DetermineCrowdingLevel(int waitingCount) => waitingCount switch
    {
        <= 3 => "Sepi",
        <= 8 => "Normal",
        _ => "Padat"
    };

    private static DateOnly GetTodayWib() =>
        DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).DateTime);

    private static string? ResolveDeskName(string? serviceDeskId, Dictionary<string, string> deskMap) =>
        serviceDeskId is not null && deskMap.TryGetValue(serviceDeskId, out var name) 
            ? name 
            : null;

    private static QueueTicketResponse MapTicket(QueueTicket ticket, string departmentCode, string? serviceDeskName) =>
        new()
        {
            Id = ticket.Id,
            TicketNumber = ticket.TicketNumber,
            SequenceNumber = ticket.SequenceNumber,
            DepartmentCode = departmentCode,
            Status = ticket.TicketStatus,
            SourceChannel = ticket.SourceChannel,
            ServiceCategory = ticket.ServiceCategory,
            EstimatedWaitMinutes = ticket.EstimatedWaitMinutes,
            RecallCount = ticket.RecallCount,
            ServiceDeskId = ticket.ServiceDeskId,
            ServiceDeskName = serviceDeskName,
            IssuedAt = ticket.IssuedAt,
            CalledAt = ticket.CalledAt,
            StartedAt = ticket.StartedAt,
            CompletedAt = ticket.CompletedAt
        };
}