using FTI.SQMS.Web.Modules.Analytics.Interfaces;
using FTI.SQMS.Web.Modules.Queues.Common.Enums;
using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.Modules.Analytics.Models;
using Microsoft.EntityFrameworkCore;

namespace FTI.SQMS.Web.Modules.Analytics.Services;

internal sealed class AnalyticsQueryService : IAnalyticsQueryService
{
    private readonly IApplicationDbContext _dbContext;

    public AnalyticsQueryService(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<QueueReportResponse>> GetQueueReportAsync(
        string departmentFilter,
        int rangeDays,
        CancellationToken cancellationToken)
    {
        var normalizedFilter = string.IsNullOrWhiteSpace(departmentFilter)
            ? "ALL"
            : departmentFilter.Trim().ToUpperInvariant();

        var safeRangeDays = rangeDays is 1 or 7 or 30 ? rangeDays : 7;

        var departments = await _dbContext.Departments
            .AsNoTracking()
            .ToDictionaryAsync(d => d.Id, cancellationToken);

        string? filterDeptId = null;
        var departmentLabel = "Semua Program Studi";

        if (!string.Equals(normalizedFilter, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var matched = departments.Values.FirstOrDefault(d =>
                string.Equals(d.Code, normalizedFilter, StringComparison.OrdinalIgnoreCase));

            if (matched is not null)
            {
                filterDeptId = matched.Id;
                departmentLabel = matched.Name;
            }
        }

        var todayWib = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).DateTime);
        var startDate = todayWib.AddDays(-(safeRangeDays - 1));

        var sessionsQuery = _dbContext.QueueSessions
            .AsNoTracking()
            .Where(s => s.ServiceDate >= startDate && s.ServiceDate <= todayWib);

        if (filterDeptId is not null)
            sessionsQuery = sessionsQuery.Where(s => s.DepartmentId == filterDeptId);

        var sessions = await sessionsQuery.ToListAsync(cancellationToken);
        var sessionMap = sessions.ToDictionary(s => s.Id);
        var sessionIds = sessions.Select(s => s.Id).ToList();

        var tickets = sessionIds.Count > 0
            ? await _dbContext.QueueTickets
                .AsNoTracking()
                .Where(t => sessionIds.Contains(t.QueueSessionId))
                .ToListAsync(cancellationToken)
            : [];

        var total = tickets.Count;
        var completed = tickets.Count(t => t.TicketStatus == QueueTicketStatus.Completed);
        var skipped = tickets.Count(t => t.TicketStatus == QueueTicketStatus.Skipped);
        var cancelled = tickets.Count(t => t.TicketStatus == QueueTicketStatus.Cancelled);
        var waiting = tickets.Count(t => t.TicketStatus is QueueTicketStatus.Waiting or QueueTicketStatus.Called or QueueTicketStatus.Serving);

        var durations = tickets
            .Where(t => t.TicketStatus == QueueTicketStatus.Completed && t.StartedAt is not null && t.CompletedAt is not null)
            .Select(t => (t.CompletedAt!.Value - t.StartedAt!.Value).TotalMinutes)
            .Where(m => m >= 0)
            .ToList();

        var avgMinutes = durations.Count > 0 ? Math.Round(durations.Average(), 1) : 0;
        var completionRate = total > 0 ? Math.Round((double)completed / total * 100, 1) : 0;

        var hourlyGroups = tickets
            .GroupBy(t => t.IssuedAt.ToOffset(TimeSpan.FromHours(7)).Hour)
            .ToDictionary(g => g.Key, g => g.Count());

        var hourlyDistribution = Enumerable.Range(7, 11)
            .Select(h => new HourlyBucket
            {
                Hour = h,
                Label = $"{h:D2}:00",
                Count = hourlyGroups.TryGetValue(h, out var count) ? count : 0
            })
            .ToList();

        var peakBucket = hourlyDistribution.OrderByDescending(b => b.Count).FirstOrDefault();
        var peakHourLabel = peakBucket is not null && peakBucket.Count > 0
            ? $"{peakBucket.Hour:D2}:00 - {peakBucket.Hour + 1:D2}:00"
            : "-";

        var dailyRows = tickets
            .GroupBy(t => new
            {
                Date = sessionMap.TryGetValue(t.QueueSessionId, out var s) ? s.ServiceDate : todayWib,
                t.DepartmentId
            })
            .Select(g =>
            {
                departments.TryGetValue(g.Key.DepartmentId, out var dept);
                var rowDurations = g
                    .Where(t => t.TicketStatus == QueueTicketStatus.Completed && t.StartedAt is not null && t.CompletedAt is not null)
                    .Select(t => (t.CompletedAt!.Value - t.StartedAt!.Value).TotalMinutes)
                    .Where(m => m >= 0)
                    .ToList();

                return new DailyReportRow
                {
                    Date = g.Key.Date,
                    DepartmentCode = dept?.Code ?? "-",
                    DepartmentName = dept?.Name ?? "-",
                    TotalTickets = g.Count(),
                    CompletedCount = g.Count(t => t.TicketStatus == QueueTicketStatus.Completed),
                    SkippedOrCancelledCount = g.Count(t => t.TicketStatus is QueueTicketStatus.Skipped or QueueTicketStatus.Cancelled),
                    AverageServiceMinutes = rowDurations.Count > 0 ? Math.Round(rowDurations.Average(), 1) : 0
                };
            })
            .OrderByDescending(r => r.Date)
            .ThenBy(r => r.DepartmentCode)
            .ToList();

        return Result<QueueReportResponse>.Success(new QueueReportResponse
        {
            DepartmentFilter = normalizedFilter,
            DepartmentLabel = departmentLabel,
            RangeDays = safeRangeDays,
            TotalTickets = total,
            CompletedCount = completed,
            SkippedCount = skipped,
            CancelledCount = cancelled,
            WaitingCount = waiting,
            AverageServiceMinutes = avgMinutes,
            CompletionRatePercent = completionRate,
            PeakHourLabel = peakHourLabel,
            HourlyDistribution = hourlyDistribution,
            DailyRows = dailyRows
        });
    }
}
