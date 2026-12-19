namespace FTI.SQMS.Web.Modules.Queues.Hubs;

public sealed record TicketCalledNotification
{
    public string TicketNumber { get; init; } = string.Empty;
    public string DepartmentCode { get; init; } = string.Empty;
    public string DepartmentName { get; init; } = string.Empty;
    public string ServiceDeskName { get; init; } = string.Empty;
    public bool IsRecall { get; init; }
    public DateTimeOffset CalledAt { get; init; }
}