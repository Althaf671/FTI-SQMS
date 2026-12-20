using FTI.SQMS.Web.Infrastructures.MachineLearning;
using FTI.SQMS.Web.SharedKernel.Abstractions;

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IWaitTimeTrainingService
{
    public Task<Result<WaitTimeModelMetrics>> GetLiveSnapshotAsync(CancellationToken cancellationToken);
    public Task<Result<WaitTimeModelMetrics>> TriggerRetrainNowAsync(
        CancellationToken cancellationToken,
        bool updateNextRunSchedule = false);
}
