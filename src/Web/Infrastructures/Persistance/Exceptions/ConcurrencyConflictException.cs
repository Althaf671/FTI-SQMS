

using FTI.SQMS.Web.SharedKernel.Enums;

namespace FTI.SQMS.Web.Infrastructures.Persistance.Exceptions;

internal sealed class ConcurrencyConflictException : DbExceptionBase
{
    public ConcurrencyConflictException(string message) : base(message)
    {
    }

    public override ErrorType ErrorType => ErrorType.Conflict;
}