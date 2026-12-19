

using FTI.SQMS.Web.SharedKernel.Enums;

namespace FTI.SQMS.Web.SharedKernel.Abstractions;

internal abstract class ExceptionBase : Exception
{
    public abstract ErrorType ErrorType { get; }
    public abstract string Domain { get; }

    protected ExceptionBase(string message) : base(message) { }
}