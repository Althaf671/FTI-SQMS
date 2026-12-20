using Microsoft.ML.Data;

namespace FTI.SQMS.Web.Infrastructures.MachineLearning;

public sealed class WaitingTimeInput
{
    public string DepartmentCode { get; set; } = string.Empty;
    public float HourOfDay { get; set; }
    public float DayOfWeek { get; set; }
    public float WaitingAheadCount { get; set; }
    public float ActiveDeskCount { get; set; }
    public float RecentAvgDuration { get; set; }
    public float ActualWaitMinutes { get; set; }
}

public sealed class WaitTimePrediction
{
    [ColumnName("Score")]
    public float PredictedWaitMinutes { get; set; }
}

public sealed record WaitTimeModelMetrics(
    bool IsTrained,
    int SampleCount,
    double MeanAbsoluteError,
    double RootMeanSquaredError,
    DateTimeOffset? LastTrainedAt,
    string CurrentStage = "ColdStart",
    DateTimeOffset? NextRunAtUtc = null);