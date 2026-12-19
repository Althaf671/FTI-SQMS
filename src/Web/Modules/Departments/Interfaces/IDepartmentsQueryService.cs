using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.Modules.Departments.Models;

namespace FTI.SQMS.Web.Modules.Departments.Interfaces;

public interface IDepartmentsQueryService
{
    public Task<Result<DepartmentStatusOverviewResponse>> GetStatusOverviewAsync(
        string departmentFilter,
        CancellationToken cancellationToken);
}
