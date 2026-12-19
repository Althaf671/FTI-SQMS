namespace FTI.SQMS.Web.Modules.Analytics.Models;

public sealed record DailyReportRow
{
    public DateOnly Date { get; init; }
    public string DepartmentCode { get; init; } = string.Empty;
    public string DepartmentName { get; init; } = string.Empty;
    public int TotalTickets { get; init; }
    public int CompletedCount { get; init; }
    public int SkippedOrCancelledCount { get; init; }
    public double AverageServiceMinutes { get; init; }
}

public sealed record HourlyBucket
{
    public int Hour { get; init; }
    public string Label { get; init; } = string.Empty;
    public int Count { get; init; }
}

public sealed record QueueReportResponse
{
    public string DepartmentFilter { get; init; } = string.Empty;
    public string DepartmentLabel { get; init; } = string.Empty;
    public int RangeDays { get; init; }
    public int TotalTickets { get; init; }
    public int CompletedCount { get; init; }
    public int SkippedCount { get; init; }
    public int CancelledCount { get; init; }
    public int WaitingCount { get; init; }
    public double AverageServiceMinutes { get; init; }
    public double CompletionRatePercent { get; init; }
    public string PeakHourLabel { get; init; } = "-";
    public IReadOnlyList<HourlyBucket> HourlyDistribution { get; init; } = [];
    public IReadOnlyList<DailyReportRow> DailyRows { get; init; } = [];
}
