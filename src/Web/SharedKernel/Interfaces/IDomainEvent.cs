

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IDomainEvent
{
    public string Id { get; }
    public DateTimeOffset OccuredAt { get; }
}