using FTI.SQMS.Web.Modules.Queues.Common.Enums;
using FTI.SQMS.Web.Modules.Queues.Common.Errors;
using FTI.SQMS.Web.SharedKernel.Abstractions;

namespace FTI.SQMS.Web.Modules.Queues.Domain;

internal sealed class QueueTicket : EntityBase
{
    public int? EstimatedWaitMinutes { get; private set; }
    public TicketSourceChannel SourceChannel { get; private set; }
    public QueueTicketStatus TicketStatus { get; private set; }
    public string? ServiceCategory { get; private set; }
    public int SequenceNumber { get; private set; }
    public string TicketNumber { get; private set; } = string.Empty;
    public int RecallCount { get; private set; }
    public DateTimeOffset IssuedAt { get; private set; }
    public DateTimeOffset? CalledAt { get; private set; }
    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public string? KioskDeviceId { get; private set; }
    public string? ServiceDeskId { get; private set; }
    public string? CalledByUserId { get; private set; }
    public string QueueSessionId { get; private set; } = string.Empty;
    public string DepartmentId { get; private set; } = string.Empty;

    private QueueTicket() { }

    private QueueTicket(
        string id,
        string queueSessionId,
        string departmentId,
        string ticketNumber,
        int sequenceNumber,
        TicketSourceChannel sourceChannel,
        QueueTicketStatus ticketStatus,
        string? serviceCategory,
        int? estimatedWaitMinutes,
        string? kioskDeviceId,
        DateTimeOffset issuedAt) : base(id)
    {
        QueueSessionId = queueSessionId;
        DepartmentId = departmentId;
        TicketNumber = ticketNumber;
        SequenceNumber = sequenceNumber;
        SourceChannel = sourceChannel;
        TicketStatus = ticketStatus;
        ServiceCategory = serviceCategory;
        EstimatedWaitMinutes = estimatedWaitMinutes;
        KioskDeviceId = kioskDeviceId;
        IssuedAt = issuedAt;
        RecallCount = 0;
    }

    public static Result<QueueTicket> Create(
        string queueSessionId,
        string departmentId,
        string ticketPrefix,
        int sequenceNumber,
        TicketSourceChannel sourceChannel,
        string? serviceCategory,
        int? estimatedWaitMinutes,
        string? kioskDeviceId)
    {
        var validated = Validate();
        if (validated.IsFailure)
            return Result<QueueTicket>.Failure(validated.Error);

        var ticketNumber = $"{ticketPrefix.Trim().ToUpperInvariant()}-{sequenceNumber:D3}";
        serviceCategory = string.IsNullOrWhiteSpace(serviceCategory)
            ? null
            : serviceCategory.Trim();

        return Result<QueueTicket>.Success(
            new QueueTicket(
                id: Ulid.NewUlid().ToString(),
                queueSessionId: queueSessionId,
                departmentId: departmentId,
                ticketNumber: ticketNumber,
                sequenceNumber: sequenceNumber,
                sourceChannel: sourceChannel,
                ticketStatus: QueueTicketStatus.Waiting,
                serviceCategory: serviceCategory,
                estimatedWaitMinutes: estimatedWaitMinutes,
                kioskDeviceId: kioskDeviceId,
                issuedAt: DateTimeOffset.UtcNow));
    }

    public Result Call(string serviceDeskId, string calledByUserId)
    {
        if (TicketStatus == QueueTicketStatus.Called
            && string.Equals(ServiceDeskId, serviceDeskId)
            && string.Equals(CalledByUserId, calledByUserId))
            return Result.Idempotance;

        if (TicketStatus is not (QueueTicketStatus.Waiting or QueueTicketStatus.Skipped))
            return Result.Failure(QueueTicketErrors.InvalidStatusTransition);

        TicketStatus = QueueTicketStatus.Called;
        ServiceDeskId = serviceDeskId;
        CalledByUserId = calledByUserId;
        CalledAt = DateTimeOffset.UtcNow.ToUniversalTime();

        MarkAsUpdated();

        return Result.Success;
    }

    public Result Recall()
    {
        if (TicketStatus != QueueTicketStatus.Called)
            return Result.Failure(QueueTicketErrors.InvalidStatusTransition);

        RecallCount++;
        CalledAt = DateTimeOffset.UtcNow;

        MarkAsUpdated();

        return Result.Success;
    }

    public Result StartServing()
    {
        if (TicketStatus == QueueTicketStatus.Serving)
            return Result.Idempotance;

        if (TicketStatus != QueueTicketStatus.Called)
            return Result.Failure(QueueTicketErrors.InvalidStatusTransition);

        TicketStatus = QueueTicketStatus.Serving;
        StartedAt = DateTimeOffset.UtcNow;

        MarkAsUpdated();

        return Result.Success;
    }

    public Result Complete()
    {
        if (TicketStatus == QueueTicketStatus.Completed)
            return Result.Idempotance;

        if (TicketStatus != QueueTicketStatus.Serving)
            return Result.Failure(QueueTicketErrors.InvalidStatusTransition);

        TicketStatus = QueueTicketStatus.Completed;
        CompletedAt = DateTimeOffset.UtcNow;

        MarkAsUpdated();

        return Result.Success;
    }

    public Result Skip()
    {
        if (TicketStatus == QueueTicketStatus.Skipped)
            return Result.Idempotance;

        if (TicketStatus != QueueTicketStatus.Called)
            return Result.Failure(QueueTicketErrors.InvalidStatusTransition);

        TicketStatus = QueueTicketStatus.Skipped;

        MarkAsUpdated();

        return Result.Success;
    }

    public Result Cancel()
    {
        if (TicketStatus == QueueTicketStatus.Cancelled)
            return Result.Idempotance;

        if (TicketStatus is not (QueueTicketStatus.Waiting or QueueTicketStatus.Called or QueueTicketStatus.Skipped))
            return Result.Failure(QueueTicketErrors.InvalidStatusTransition);

        TicketStatus = QueueTicketStatus.Cancelled;

        MarkAsUpdated();

        return Result.Success;
    }

    private static Result Validate()
    {
        return Result.Success;
    }
}