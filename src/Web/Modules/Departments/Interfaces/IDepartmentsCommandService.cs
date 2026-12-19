using FTI.SQMS.Web.SharedKernel.Abstractions;

namespace FTI.SQMS.Web.Modules.Departments.Interfaces;

public interface IDepartmentsCommandService
{
    public Task<Result<string>> OpenDeskAsync(
        string serviceDeskId,
        string departmentCode,
        CancellationToken cancellationToken);

    public Task<Result<string>> PauseDeskAsync(
        string serviceDeskId,
        string departmentCode,
        CancellationToken cancellationToken);

    public Task<Result<string>> CloseDeskAndClearTodayTicketsAsync(
        string serviceDeskId,
        string departmentCode,
        CancellationToken cancellationToken);

    public Task<Result<string>> AssignAdminAsync(
        string serviceDeskId,
        string? assignedAdminUserId,
        CancellationToken cancellationToken);
}
