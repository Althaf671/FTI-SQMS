using FTI.SQMS.Web.Modules.Queues.Common.Enums;
using FTI.SQMS.Web.Modules.Queues.Common.Errors;
using FTI.SQMS.Web.SharedKernel.Abstractions;

namespace FTI.SQMS.Web.Modules.Queues.Domain;

internal sealed class QueueSession : EntityBase
{
    public QueueSessionStatus SessionStatus { get; private set; }
    public int LastSequenceNumber { get; private set; }
    public DateOnly ServiceDate { get; private set; }
    public DateTimeOffset OpenedAt { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }
    public string DepartmentId { get; private set; } = string.Empty;

    private QueueSession() { }

    private QueueSession(
        string id,
        QueueSessionStatus sessionStatus,
        int lastSequenceNumber,
        DateOnly serviceDate,
        DateTimeOffset openedAt,
        DateTimeOffset? closedAt,
        string departmentId) : base(id)
    {
        SessionStatus = sessionStatus;
        LastSequenceNumber = lastSequenceNumber;
        ServiceDate = serviceDate;
        OpenedAt = openedAt;
        ClosedAt = closedAt;
        DepartmentId = departmentId;
    }

    public static Result<QueueSession> Create(
        DateOnly serviceDate,
        DateTimeOffset openedAt,
        string departmentId)
    {
        var validated = Validate();
        if (validated.IsFailure)
            return Result<QueueSession>.Failure(validated.Error);

        return Result<QueueSession>.Success(
            new QueueSession(
                id: Ulid.NewUlid().ToString(),
                sessionStatus: QueueSessionStatus.Open,
                lastSequenceNumber: 0,
                serviceDate: serviceDate,
                openedAt: openedAt.ToUniversalTime(),
                closedAt: null,
                departmentId: departmentId));
    }

    public Result<int> NextSequence()
    {
        if (SessionStatus == QueueSessionStatus.Close)
            return Result<int>.Failure(QueueSessionErrors.SessionClosed);

        LastSequenceNumber++;

        MarkAsUpdated();

        return Result<int>.Success(LastSequenceNumber);
    }

    public Result Close()
    {
        if (SessionStatus == QueueSessionStatus.Close)
            return Result.Idempotance;

        ClosedAt = DateTimeOffset.UtcNow;
        SessionStatus = QueueSessionStatus.Close;

        MarkAsUpdated();

        return Result.Success;
    }

    public Result SetCloseTime(DateTimeOffset closedAt)
    {
        closedAt = closedAt.ToUniversalTime();

        if (closedAt < OpenedAt)
            return Result.Failure(QueueSessionErrors.CloseDateCantBeEarlierThanOpen);

        if (ClosedAt == closedAt)
            return Result.Idempotance;

        ClosedAt = closedAt;

        MarkAsUpdated();

        return Result.Success;
    }

    public Result ReOpen()
    {
        if (SessionStatus == QueueSessionStatus.Open)
            return Result.Idempotance;

        SessionStatus = QueueSessionStatus.Open;
        ClosedAt = null;

        MarkAsUpdated();

        return Result.Success;
    }

    private static Result Validate()
    {
        return Result.Success;
    }
}