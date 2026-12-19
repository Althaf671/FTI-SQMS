

using FTI.SQMS.Web.SharedKernel.Enums;

namespace FTI.SQMS.Web.Infrastructures.Persistance.Exceptions;

internal sealed class RequiredFieldMissingException : DbExceptionBase
{
    public RequiredFieldMissingException(string message) : base(message)
    {
    }

    public override ErrorType ErrorType => ErrorType.BadRequest;
}