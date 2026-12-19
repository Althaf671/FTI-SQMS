using System.Text.Json;
using FTI.SQMS.Web.Infrastructures.Observability.JobObserver;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FTI.SQMS.Web.Pages.VendorConsole.SystemInfra;

public sealed class JobTasksModel(
    IJobTrackerService jobTracker,
    IApplicationDbContext dbContext) : PageModel
{
    public JobSnapshot Snapshot { get; private set; } = new();

    public int OutboxPendingCount { get; private set; }
    public int OutboxProcessedCount { get; private set; }
    public int OutboxFailedCount { get; private set; }
    public int PendingFileCount { get; private set; }

    public IReadOnlyList<OutboxQueueItem> RecentOutboxMessages { get; private set; } = [];
    public IReadOnlyList<PendingFileItem> PendingFiles { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Snapshot = jobTracker.GetSnapshot();

        OutboxPendingCount = await dbContext.OutboxMessages
            .AsNoTracking()
            .CountAsync(x => x.ProcessedAt == null && x.Error == null, cancellationToken);

        OutboxProcessedCount = await dbContext.OutboxMessages
            .AsNoTracking()
            .CountAsync(x => x.ProcessedAt != null, cancellationToken);

        OutboxFailedCount = await dbContext.OutboxMessages
            .AsNoTracking()
            .CountAsync(x => x.ProcessedAt == null && x.Error != null, cancellationToken);

        PendingFileCount = await dbContext.PendingFileDeletions
            .AsNoTracking()
            .CountAsync(cancellationToken);

        RecentOutboxMessages = await dbContext.OutboxMessages
            .AsNoTracking()
            .OrderByDescending(x => x.OccurredOn)
            .Take(25)
            .Select(x => new OutboxQueueItem(
                x.Id,
                x.Type,
                x.Payload,
                x.OccurredOn,
                x.ProcessedAt,
                x.Attempts,
                x.Error))
            .ToListAsync(cancellationToken);

        PendingFiles = await dbContext.PendingFileDeletions
            .AsNoTracking()
            .OrderBy(x => x.ScheduledDeleteAt)
            .Take(25)
            .Select(x => new PendingFileItem(
                x.Id,
                x.PublicId,
                x.MarkedAt,
                x.ScheduledDeleteAt,
                x.RetryCount,
                x.LastError))
            .ToListAsync(cancellationToken);
    }

    public static string ShortTypeName(string fullType)
    {
        var comma = fullType.IndexOf(',');
        var trimmed = comma > 0 ? fullType[..comma] : fullType;
        var lastDot = trimmed.LastIndexOf('.');
        return lastDot >= 0 ? trimmed[(lastDot + 1)..] : trimmed;
    }

    public static string FormatJson(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = true });
        }
        catch
        {
            return json;
        }
    }

    public sealed record OutboxQueueItem(
        string Id,
        string Type,
        string Payload,
        DateTimeOffset OccurredOn,
        DateTimeOffset? ProcessedAt,
        int Attempts,
        string? Error);

    public sealed record PendingFileItem(
        string Id,
        string PublicId,
        DateTimeOffset MarkedAt,
        DateTimeOffset ScheduledDeleteAt,
        int RetryCount,
        string? LastError);
}
