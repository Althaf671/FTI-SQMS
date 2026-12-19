using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.Modules.Queues.Models;

namespace FTI.SQMS.Web.Modules.Queues.Interfaces;

public interface IQueueService
{
    public Task<Result<IssueTicketResponse>> IssueTicketAsync(
        IssueTicketRequest request,
        CancellationToken cancellationToken);

    public Task<Result<QueueTicketResponse>> CallNextAsync(
        string departmentCode,
        string serviceDeskId,
        CancellationToken cancellationToken);

    public Task<Result<QueueTicketResponse>> RecallAsync(
        string ticketId,
        CancellationToken cancellationToken);

    public Task<Result> StartServingAsync(
        string ticketId,
        CancellationToken cancellationToken);

    public Task<Result> CompleteAsync(
        string ticketId,
        CancellationToken cancellationToken);

    public Task<Result> SkipAsync(
        string ticketId,
        CancellationToken cancellationToken);

    public Task<Result> CancelAsync(
        string ticketId,
        CancellationToken cancellationToken);

    public Task<Result<DisplayBoardResponse>> GetDisplayBoardAsync(
        CancellationToken cancellationToken);

    public Task<Result<DepartmentQueueBoardResponse>> GetDepartmentBoardAsync(
        CancellationToken cancellationToken);
}