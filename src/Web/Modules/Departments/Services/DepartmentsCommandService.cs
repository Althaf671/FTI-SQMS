using FTI.SQMS.Web.Infrastructures.Identity;
using FTI.SQMS.Web.Modules.Departments.Common.Errors;
using FTI.SQMS.Web.Modules.Departments.Interfaces;
using FTI.SQMS.Web.Modules.Queues.Common.Enums;
using FTI.SQMS.Web.Modules.Queues.Hubs;
using FTI.SQMS.Web.Modules.Queues.Interfaces;
using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace FTI.SQMS.Web.Modules.Departments.Services;

internal sealed class DepartmentsCommandService : IDepartmentsCommandService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IUserContext _userContext;
    private readonly IQueueService _queueService;
    private readonly IHubContext<QueueHub, IQueueHubClient> _hubContext;

    public DepartmentsCommandService(
        IApplicationDbContext dbContext,
        IUserContext userContext,
        IQueueService queueService,
        IHubContext<QueueHub, IQueueHubClient> hubContext)
    {
        _dbContext = dbContext;
        _userContext = userContext;
        _queueService = queueService;
        _hubContext = hubContext;
    }

    public async Task<Result<string>> OpenDeskAsync(
        string serviceDeskId,
        string departmentCode,
        CancellationToken cancellationToken)
    {
        var desk = await _dbContext.ServiceDesks
            .FirstOrDefaultAsync(d => d.Id == serviceDeskId, cancellationToken);

        if (desk is null)
            return Result<string>.Failure(ServiceDeskErrors.NotFound);

        var assignedUserId = _userContext.IsInRole(AppRoles.SuperAdmin) ? null : _userContext.UserId;
        var result = desk.Open(assignedUserId);
        if (result.IsFailure)
            return Result<string>.Failure(result.Error);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await BroadcastBoardAsync(departmentCode, cancellationToken);

        return Result<string>.Success(desk.Name);
    }

    public async Task<Result<string>> PauseDeskAsync(
        string serviceDeskId,
        string departmentCode,
        CancellationToken cancellationToken)
    {
        var desk = await _dbContext.ServiceDesks
            .FirstOrDefaultAsync(d => d.Id == serviceDeskId, cancellationToken);

        if (desk is null)
            return Result<string>.Failure(ServiceDeskErrors.NotFound);

        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).DateTime);
        var todaysSession = await _dbContext.QueueSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.DepartmentId == desk.DepartmentId && s.ServiceDate == today, cancellationToken);

        if (todaysSession is not null)
        {
            var hasServingTicket = await _dbContext.QueueTickets
                .AnyAsync(t => t.QueueSessionId == todaysSession.Id
                    && t.TicketStatus == QueueTicketStatus.Serving, cancellationToken);

            if (hasServingTicket)
                return Result<string>.Failure(ServiceDeskErrors.ServingInProgress);
        }

        var result = desk.Pause();
        if (result.IsFailure)
            return Result<string>.Failure(result.Error);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await BroadcastBoardAsync(departmentCode, cancellationToken);

        return Result<string>.Success(desk.Name);
    }

    public async Task<Result<string>> CloseDeskAndClearTodayTicketsAsync(
        string serviceDeskId,
        string departmentCode,
        CancellationToken cancellationToken)
    {
        var desk = await _dbContext.ServiceDesks
            .FirstOrDefaultAsync(d => d.Id == serviceDeskId, cancellationToken);

        if (desk is null)
            return Result<string>.Failure(ServiceDeskErrors.NotFound);

        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).DateTime);
        var todaysSession = await _dbContext.QueueSessions
            .FirstOrDefaultAsync(s => s.DepartmentId == desk.DepartmentId && s.ServiceDate == today, cancellationToken);

        if (todaysSession is not null)
        {
            var hasActiveTickets = await _dbContext.QueueTickets
                .AnyAsync(t => t.QueueSessionId == todaysSession.Id
                    && (t.TicketStatus == QueueTicketStatus.Waiting
                        || t.TicketStatus == QueueTicketStatus.Called
                        || t.TicketStatus == QueueTicketStatus.Serving), cancellationToken);

            if (hasActiveTickets)
                return Result<string>.Failure(ServiceDeskErrors.ActiveTicketsExist);
        }

        var result = desk.Close();
        if (result.IsFailure)
            return Result<string>.Failure(result.Error);

        if (todaysSession is not null)
        {
            var todaysTickets = await _dbContext.QueueTickets
                .Where(t => t.QueueSessionId == todaysSession.Id)
                .ToListAsync(cancellationToken);

            if (todaysTickets.Count > 0)
                _dbContext.QueueTickets.RemoveRange(todaysTickets);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await BroadcastBoardAsync(departmentCode, cancellationToken);

        return Result<string>.Success(desk.Name);
    }

    public async Task<Result<string>> AssignAdminAsync(
        string serviceDeskId,
        string? assignedAdminUserId,
        CancellationToken cancellationToken)
    {
        var desk = await _dbContext.ServiceDesks
            .FirstOrDefaultAsync(d => d.Id == serviceDeskId, cancellationToken);

        if (desk is null)
            return Result<string>.Failure(ServiceDeskErrors.NotFound);

        var normalizedAdminId = string.IsNullOrWhiteSpace(assignedAdminUserId) ? null : assignedAdminUserId.Trim();
        var result = desk.AssignAdmin(normalizedAdminId);
        if (result.IsFailure)
            return Result<string>.Failure(result.Error);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result<string>.Success(desk.Name);
    }

    private async Task BroadcastBoardAsync(string departmentCode, CancellationToken cancellationToken)
    {
        var boardResult = await _queueService.GetDisplayBoardAsync(cancellationToken);
        if (boardResult.IsSuccess && boardResult.Value is not null)
        {
            await _hubContext.Clients
                .Groups(QueueHub.DisplayGroup, QueueHub.DepartmentGroup(departmentCode))
                .QueueUpdated(boardResult.Value);
        }
    }
}
