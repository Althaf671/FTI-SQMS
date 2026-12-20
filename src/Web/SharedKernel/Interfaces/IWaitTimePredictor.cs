using FTI.SQMS.Web.Infrastructures.MachineLearning;
using FTI.SQMS.Web.SharedKernel.Abstractions;

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IWaitTimePredictor
{
    public Result<int?> PredictWaitMinutes(WaitingTimeInput input);
    public Result<WaitTimeModelMetrics> GetMetrics();
    public Result Retrain(IReadOnlyList<WaitingTimeInput> samples);
    public void UpdatePipelineState(string stage, DateTimeOffset? nextRunAtUtc, int? sampleCount = null);
}