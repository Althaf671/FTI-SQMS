

using FTI.SQMS.Web.SharedKernel.Abstractions;

namespace FTI.SQMS.Web.Infrastructures.Persistance.Exceptions;

internal abstract class DbExceptionBase : ExceptionBase
{
    protected DbExceptionBase(string message) : base(message)
    {
    }

    public override string Domain => "Database";
}