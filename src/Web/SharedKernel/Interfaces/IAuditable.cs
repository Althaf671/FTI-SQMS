

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IAuditable
{
    public DateTimeOffset? UpdatedAt { get; }
    public DateTimeOffset CreatedAt { get; }
}