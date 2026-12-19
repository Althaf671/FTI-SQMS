

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IDomainEventHandler<in TEvent> where TEvent : IDomainEvent
{
    public Task HandleAsync(TEvent domainEvent, CancellationToken ct);
}