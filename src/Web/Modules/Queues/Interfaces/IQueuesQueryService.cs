using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.Modules.Queues.Models;

namespace FTI.SQMS.Web.Modules.Queues.Interfaces;

public sealed record DepartmentTodayTicketsResponse
{
    public string DepartmentCode { get; init; } = string.Empty;
    public string DepartmentName { get; init; } = string.Empty;
    public IReadOnlyList<QueueTicketResponse> Tickets { get; init; } = [];
    public int WaitingCount { get; init; }
    public int ActiveServingCount { get; init; }
    public int CompletedCount { get; init; }
    public int SkippedOrCancelledCount { get; init; }
}

public interface IQueuesQueryService
{
    public Task<Result<DepartmentTodayTicketsResponse>> GetTodayTicketsByDepartmentAsync(
        string departmentCode,
        CancellationToken cancellationToken);
}
