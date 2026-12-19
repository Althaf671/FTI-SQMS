

using FTI.SQMS.Web.SharedKernel.Abstractions;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace FTI.SQMS.Web.Infrastructures.Outbox;

internal sealed class OutboxSaveChangesInterceptor : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var dbContext = eventData.Context;
        if (dbContext is null)
            return base.SavingChangesAsync(eventData, result, cancellationToken);

        var entities = dbContext.ChangeTracker
            .Entries<EntityBase>()
            .Select(e => e.Entity)
            .Where(e => e.DomainEvents.Count > 0)
            .ToList();

        if (entities.Count == 0)
            return base.SavingChangesAsync(eventData, result, cancellationToken);

        var outboxMessages = entities
            .SelectMany(e => e.DomainEvents)
            .Select(OutboxMessage.From)
            .ToList();

        foreach (var entity in entities)
            entity.ClearDomainEvents();

        dbContext.Set<OutboxMessage>().AddRange(outboxMessages);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
