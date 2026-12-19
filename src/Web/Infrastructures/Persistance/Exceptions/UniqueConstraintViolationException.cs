

using FTI.SQMS.Web.SharedKernel.Enums;

namespace FTI.SQMS.Web.Infrastructures.Persistance.Exceptions;

internal sealed class UniqueConstraintViolationException : DbExceptionBase
{
    public UniqueConstraintViolationException(string message) : base(message)
    {
    }

    public override ErrorType ErrorType => ErrorType.Conflict;
}