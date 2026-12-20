using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Errors;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.ML;

namespace FTI.SQMS.Web.Infrastructures.MachineLearning;

internal sealed class WaitTimePredictor : IWaitTimePredictor
{
    private const int MinimumSamples = 20;

    private readonly MLContext _mlContext;
    private readonly ILogger<WaitTimePredictor> _logger;
    private readonly Lock _syncLock = new();

    private PredictionEngine<WaitingTimeInput, WaitTimePrediction>? _engine;
    private WaitTimeModelMetrics _metrics = new(false, 0, 0, 0, null);

    public WaitTimePredictor(ILogger<WaitTimePredictor> logger)
    {
        _mlContext = new MLContext(seed: 42);
        _logger = logger;
    }

    public Result<WaitTimeModelMetrics> GetMetrics()
    {
        lock (_syncLock)
        {
            return Result<WaitTimeModelMetrics>.Success(_metrics);
        }
    }

    public Result Retrain(IReadOnlyList<WaitingTimeInput> samples)
    {
        if (samples.Count < MinimumSamples)
        {
            var error = MachineLearningErrors.DoesNotMeetMinimumSamples(
                samples.Count,
                MinimumSamples);

            _logger.LogInformation("{Error}", error);
            return Result.Failure(error);
        }

        try
        {
            var dataView = _mlContext.Data.LoadFromEnumerable(samples);
            var split = _mlContext.Data.TrainTestSplit(dataView, testFraction: 0.2, seed: 42);

            var pipeline = _mlContext.Transforms.Categorical
                .OneHotEncoding(
                    outputColumnName: "DepartmentEncoded",
                    inputColumnName: nameof(WaitingTimeInput.DepartmentCode))
                .Append(_mlContext.Transforms.Concatenate(
                    "Features",
                    "DepartmentEncoded",
                    nameof(WaitingTimeInput.HourOfDay),
                    nameof(WaitingTimeInput.DayOfWeek),
                    nameof(WaitingTimeInput.WaitingAheadCount),
                    nameof(WaitingTimeInput.ActiveDeskCount),
                    nameof(WaitingTimeInput.RecentAvgDuration)))
                .Append(_mlContext.Regression.Trainers.FastForest(
                    labelColumnName: nameof(WaitingTimeInput.ActualWaitMinutes),
                    featureColumnName: "Features",
                    numberOfTrees: 50,
                    numberOfLeaves: 16,
                    minimumExampleCountPerLeaf: 2));

            var evalModel = pipeline.Fit(split.TrainSet);
            var evalPreds = evalModel.Transform(split.TestSet);
            var evalMetrics = _mlContext.Regression.Evaluate(
                evalPreds,
                labelColumnName: nameof(WaitingTimeInput.ActualWaitMinutes));

            var fullModel = pipeline.Fit(dataView);
            var newEngine = _mlContext.Model
                .CreatePredictionEngine<WaitingTimeInput, WaitTimePrediction>(fullModel);

            lock (_syncLock)
            {
                _engine?.Dispose();
                _engine = newEngine;
                _metrics = new WaitTimeModelMetrics(
                    IsTrained: true,
                    SampleCount: samples.Count,
                    MeanAbsoluteError: Math.Round(evalMetrics.MeanAbsoluteError, 2),
                    RootMeanSquaredError: Math.Round(evalMetrics.RootMeanSquaredError, 2),
                    LastTrainedAt: DateTimeOffset.UtcNow);
            }

            _logger.LogInformation(
                "ML.NET FastForest dilatih ulang: {Samples} sampel, MAE={Mae} mnt, RMSE={Rmse} mnt.",
                samples.Count, _metrics.MeanAbsoluteError, _metrics.RootMeanSquaredError);

            return Result.Success;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Gagal melatih ulang model ML.NET FastForest.");
            return Result.Failure(MachineLearningErrors.TrainingFailed);
        }
    }

    public void UpdatePipelineState(string stage, DateTimeOffset? nextRunAtUtc, int? sampleCount = null)
    {
        lock (_syncLock)
        {
            _metrics = _metrics with
            {
                CurrentStage = stage,
                NextRunAtUtc = nextRunAtUtc ?? _metrics.NextRunAtUtc,
                SampleCount = sampleCount ?? _metrics.SampleCount
            };
        }
    }

    public Result<int?> PredictWaitMinutes(WaitingTimeInput input)
    {
        lock (_syncLock)
        {
            if (_engine is null)
                return Result<int?>.Failure(MachineLearningErrors.ModelNotTrained);

            var prediction = _engine.Predict(input);
            if (float.IsNaN(prediction.PredictedWaitMinutes)
                || float.IsInfinity(prediction.PredictedWaitMinutes))
                return Result<int?>.Failure(MachineLearningErrors.InvalidPrediction);

            var waitMin = Math.Max(0, (int)Math.Round(prediction.PredictedWaitMinutes));

            return Result<int?>.Success(waitMin);
        }
    }
}