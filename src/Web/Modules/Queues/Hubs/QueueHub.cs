using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace FTI.SQMS.Web.Modules.Queues.Hubs;

public sealed class QueueHub : Hub<IQueueHubClient>
{
    public const string DisplayGroup = "display:all";

    public static string DepartmentGroup(string departmentCode)
        => $"dept:{departmentCode.Trim().ToUpperInvariant()}";

    public Task JoinDisplayGroup()
        => Groups.AddToGroupAsync(Context.ConnectionId, DisplayGroup);

    public Task JoinDepartmentGroup(string departmentCode)
        => Groups.AddToGroupAsync(Context.ConnectionId, DepartmentGroup(departmentCode));
}