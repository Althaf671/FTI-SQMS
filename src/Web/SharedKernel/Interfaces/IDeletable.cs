

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IDeletable
{
    public bool IsDeleted { get; }
    public DateTimeOffset? DeletedAt { get; }
}