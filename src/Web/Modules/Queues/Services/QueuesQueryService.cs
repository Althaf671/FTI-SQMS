using FTI.SQMS.Web.Modules.Departments.Common.Errors;
using FTI.SQMS.Web.Modules.Queues.Common.Enums;
using FTI.SQMS.Web.Modules.Queues.Interfaces;
using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.Modules.Queues.Models;
using Microsoft.EntityFrameworkCore;

namespace FTI.SQMS.Web.Modules.Queues.Services;

internal sealed class QueuesQueryService : IQueuesQueryService
{
    private readonly IApplicationDbContext _dbContext;

    public QueuesQueryService(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<DepartmentTodayTicketsResponse>> GetTodayTicketsByDepartmentAsync(
        string departmentCode,
        CancellationToken cancellationToken)
    {
        var normalizedCode = departmentCode.Trim().ToUpperInvariant();
        var department = await _dbContext.Departments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Code == normalizedCode, cancellationToken);

        if (department is null)
            return Result<DepartmentTodayTicketsResponse>.Failure(DepartmentErrors.NotFound);

        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).DateTime);
        var sessionId = await _dbContext.QueueSessions
            .AsNoTracking()
            .Where(s => s.DepartmentId == department.Id && s.ServiceDate == today)
            .Select(s => s.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (sessionId is null)
        {
            return Result<DepartmentTodayTicketsResponse>.Success(new DepartmentTodayTicketsResponse
            {
                DepartmentCode = department.Code,
                DepartmentName = department.Name
            });
        }

        var deskMap = await _dbContext.ServiceDesks
            .AsNoTracking()
            .Where(d => d.DepartmentId == department.Id)
            .ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);

        var rawTickets = await _dbContext.QueueTickets
            .AsNoTracking()
            .Where(t => t.QueueSessionId == sessionId)
            .OrderByDescending(t => t.SequenceNumber)
            .ToListAsync(cancellationToken);

        var tickets = rawTickets.Select(t => new QueueTicketResponse
        {
            Id = t.Id,
            TicketNumber = t.TicketNumber,
            SequenceNumber = t.SequenceNumber,
            DepartmentCode = department.Code,
            Status = t.TicketStatus,
            SourceChannel = t.SourceChannel,
            ServiceCategory = t.ServiceCategory,
            EstimatedWaitMinutes = t.EstimatedWaitMinutes,
            RecallCount = t.RecallCount,
            ServiceDeskId = t.ServiceDeskId,
            ServiceDeskName = t.ServiceDeskId is not null && deskMap.TryGetValue(t.ServiceDeskId, out var name) ? name : null,
            IssuedAt = t.IssuedAt,
            CalledAt = t.CalledAt,
            StartedAt = t.StartedAt,
            CompletedAt = t.CompletedAt
        }).ToList();

        return Result<DepartmentTodayTicketsResponse>.Success(new DepartmentTodayTicketsResponse
        {
            DepartmentCode = department.Code,
            DepartmentName = department.Name,
            Tickets = tickets,
            WaitingCount = rawTickets.Count(t => t.TicketStatus == QueueTicketStatus.Waiting),
            ActiveServingCount = rawTickets.Count(t => t.TicketStatus is QueueTicketStatus.Called or QueueTicketStatus.Serving),
            CompletedCount = rawTickets.Count(t => t.TicketStatus == QueueTicketStatus.Completed),
            SkippedOrCancelledCount = rawTickets.Count(t => t.TicketStatus is QueueTicketStatus.Skipped or QueueTicketStatus.Cancelled)
        });
    }
}
