namespace FTI.SQMS.Web.SharedKernel.Models.Views;

public sealed record TimeSeriesDataset
{
    public string Name { get; init; } = string.Empty;
    public IReadOnlyList<double> Data { get; init; } = [];
    public string Color { get; init; } = "#3d6b52";
    public string Type { get; init; } = "line"; // "line" | "bar"
    public bool Smooth { get; init; } = true;
    public bool ShowArea { get; init; }
    public bool Dashed { get; init; }
    public int YAxisIndex { get; init; }
    public string Unit { get; init; } = string.Empty;
}

public sealed record TimeSeriesRangeOption(
    string Label,
    string Url,
    bool IsActive);

public sealed record TimeSeriesChartViewModel
{
    public string Title { get; init; } = string.Empty;
    public string? Subtitle { get; init; }
    public string? Badge { get; init; }
    public int HeightPx { get; init; } = 280;
    public string EmptyMessage { get; init; } = "Belum ada data untuk ditampilkan.";
    public IReadOnlyList<string> Labels { get; init; } = [];
    public IReadOnlyList<TimeSeriesDataset> Series { get; init; } = [];
    public string? SecondaryYAxisUnit { get; init; }
    public IReadOnlyList<TimeSeriesRangeOption> Ranges { get; init; } = [];
}
