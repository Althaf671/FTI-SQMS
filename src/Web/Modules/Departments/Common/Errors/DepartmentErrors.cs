using FTI.SQMS.Web.Modules.Departments.Domain;
using FTI.SQMS.Web.SharedKernel.Enums;
using FTI.SQMS.Web.SharedKernel.Errors;

namespace FTI.SQMS.Web.Modules.Departments.Common.Errors;

internal static class DepartmentErrors
{
    private const string Domain = nameof(Department);

    public static readonly Error NotFound =
        Error.Create(
            ErrorType.NotFound,
            $"{Domain}.NotFound",
            "Departemen tidak ditemukan.",
            Domain);
}