

using FTI.SQMS.Web.SharedKernel.Enums;

namespace FTI.SQMS.Web.SharedKernel.Models.Views;

public sealed record MetricResponse
{
    public long Value { get; init; }
    public long ValueLimit { get; init; }
    public long TrendValue { get; init; }
    public long PreviousTrendValue { get; init; }
}

public sealed record MetricViewModel
{
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string? Subtitle { get; init; }
    public string Value { get; init; } = string.Empty;
    public string? ValueLimit { get; init; }
    public string Icon { get; init; } = string.Empty;
    public MetricTrend Trend { get; init; }
    public string TrendValue { get; init; } = string.Empty;
    public string Color { get; init; } = "secondary";
    public string? Accent { get; init; }
    public string? FilterKey { get; init; }
    public string? FilterValue { get; init; }
    public bool ShowDetailAction { get; init; }
    public bool ShowDetailFooter { get; init; } = true;
}