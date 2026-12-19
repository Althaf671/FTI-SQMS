

using FTI.SQMS.Web.SharedKernel.Events;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FTI.SQMS.Web.Infrastructures.Storage.Handlers;

internal sealed class FileMarkedForDeletionHandler : IDomainEventHandler<FileMarkedForDeletionEvent>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly StorageOptions _options;
    private readonly ILogger<FileMarkedForDeletionHandler> _logger;

    public FileMarkedForDeletionHandler(
        IApplicationDbContext dbContext,
        StorageOptions options,
        ILogger<FileMarkedForDeletionHandler> logger)
    {
        _dbContext = dbContext;
        _options = options;
        _logger = logger;
    }

    public async Task HandleAsync(
        FileMarkedForDeletionEvent domainEvent,
        CancellationToken cancellationToken)
    {
        var alreadyQueued = await _dbContext.PendingFileDeletions
            .AnyAsync(x => x.PublicId == domainEvent.PublicId, cancellationToken);

        if (alreadyQueued)
        {
            _logger.LogDebug(
                "File '{PublicId}' sudah ada di antrean penghapusan, dilewati.",
                domainEvent.PublicId);
            return;
        }

        var retentionPeriod = TimeSpan.FromDays(_options.Retention.RetentionDays);
        var pending = PendingFileDeletion.Create(
            publicId: domainEvent.PublicId,
            now: DateTimeOffset.UtcNow,
            retentionPeriod: retentionPeriod);

        _dbContext.PendingFileDeletions.Add(pending);

        _logger.LogInformation(
            "File '{PublicId}' dijadwalkan untuk dihapus pada {ScheduledDeleteAt:O}.",
            pending.PublicId,
            pending.ScheduledDeleteAt);
    }
}
