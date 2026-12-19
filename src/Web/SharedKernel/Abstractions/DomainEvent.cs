

using FTI.SQMS.Web.SharedKernel.Interfaces;

namespace FTI.SQMS.Web.SharedKernel.Abstractions;

internal abstract record DomainEvent : IDomainEvent
{
    public string Id { get; init; } = Ulid.NewUlid().ToString();
    public DateTimeOffset OccuredAt { get; init; } = DateTimeOffset.UtcNow;
}