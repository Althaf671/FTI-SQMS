using FTI.SQMS.Web.Infrastructures.MachineLearning;
using FTI.SQMS.Web.Modules.Queues.Hubs;
using FTI.SQMS.Web.Modules.Queues.Models;

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IQueueHubClient
{
    public Task QueueUpdated(DisplayBoardResponse board);
    public Task TicketCalled(TicketCalledNotification notification);
    public Task MlPipelineUpdated(WaitTimeModelMetrics metrics);
}