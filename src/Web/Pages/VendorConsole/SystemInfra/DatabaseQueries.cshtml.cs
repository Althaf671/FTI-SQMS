using FTI.SQMS.Web.Infrastructures.Observability;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.SharedKernel.Models.Views;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FTI.SQMS.Web.Pages.VendorConsole.SystemInfra;

public sealed class DatabaseQueriesModel(
    IQueryMetricsService queryMetrics) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string VolumeRange { get; set; } = "1h";

    [BindProperty(SupportsGet = true)]
    public string LatencyRange { get; set; } = "1h";

    public QuerySnapshot Snapshot { get; private set; } = new();
    public TimeSeriesChartViewModel VolumeChart { get; private set; } = new();
    public TimeSeriesChartViewModel LatencyChart { get; private set; } = new();

    public void OnGet()
    {
        VolumeRange = string.Equals(VolumeRange, "24h", StringComparison.OrdinalIgnoreCase) ? "24h" : "1h";
        LatencyRange = string.Equals(LatencyRange, "24h", StringComparison.OrdinalIgnoreCase) ? "24h" : "1h";

        Snapshot = queryMetrics.GetSnapshot();
        VolumeChart = BuildVolumeChart(Snapshot, VolumeRange, LatencyRange);
        LatencyChart = BuildLatencyChart(Snapshot, VolumeRange, LatencyRange);
    }

    private static (List<string> Labels, List<double> Totals, List<double> Slows, List<double> AvgDurations) AggregateBuckets(
        QuerySnapshot snapshot,
        bool is24h)
    {
        var nowLocal = DateTimeOffset.UtcNow.ToLocalTime();
        var labels = new List<string>();
        var totals = new List<double>();
        var slows = new List<double>();
        var avgDurations = new List<double>();

        var allQueries = snapshot.WriteQueries
            .Concat(snapshot.RecentQueries)
            .Concat(snapshot.AuthQueries);

        if (is24h)
        {
            var endHour = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, nowLocal.Hour, 0, 0);
            var startHour = endHour.AddHours(-23);

            var grouped = allQueries
                .GroupBy(q =>
                {
                    var local = q.TimestampUtc.ToLocalTime();
                    return new DateTime(local.Year, local.Month, local.Day, local.Hour, 0, 0);
                })
                .ToDictionary(g => g.Key, g => g.ToArray());

            for (var h = startHour; h <= endHour; h = h.AddHours(1))
            {
                labels.Add(h.ToString("HH:00"));
                if (grouped.TryGetValue(h, out var items))
                {
                    totals.Add(items.Length);
                    slows.Add(items.Count(x => x.IsSlow));
                    avgDurations.Add(Math.Round(items.Average(x => x.DurationMs), 2));
                }
                else
                {
                    totals.Add(0);
                    slows.Add(0);
                    avgDurations.Add(0);
                }
            }
        }
        else
        {
            var flooredMinute = (nowLocal.Minute / 5) * 5;
            var endSlot = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, nowLocal.Hour, flooredMinute, 0);
            var startSlot = endSlot.AddMinutes(-55);

            var grouped = allQueries
                .GroupBy(q =>
                {
                    var local = q.TimestampUtc.ToLocalTime();
                    return new DateTime(local.Year, local.Month, local.Day, local.Hour, (local.Minute / 5) * 5, 0);
                })
                .ToDictionary(g => g.Key, g => g.ToArray());

            for (var s = startSlot; s <= endSlot; s = s.AddMinutes(5))
            {
                labels.Add(s.ToString("HH:mm"));
                if (grouped.TryGetValue(s, out var items))
                {
                    totals.Add(items.Length);
                    slows.Add(items.Count(x => x.IsSlow));
                    avgDurations.Add(Math.Round(items.Average(x => x.DurationMs), 2));
                }
                else
                {
                    totals.Add(0);
                    slows.Add(0);
                    avgDurations.Add(0);
                }
            }
        }

        return (labels, totals, slows, avgDurations);
    }

    private static TimeSeriesChartViewModel BuildVolumeChart(QuerySnapshot snapshot, string volumeRange, string latencyRange)
    {
        var is24h = volumeRange == "24h";
        var (labels, totals, slows, _) = AggregateBuckets(snapshot, is24h);

        return new TimeSeriesChartViewModel
        {
            Title = "Volume Query & Slow Query",
            Subtitle = is24h ? "Per jam (24 jam terakhir)." : "Per 5 menit (1 jam terakhir).",
            HeightPx = 260,
            Labels = labels,
            Ranges =
            [
                new TimeSeriesRangeOption("1 Jam", $"/vendor-console/system/database-queries?volumeRange=1h&latencyRange={latencyRange}", !is24h),
                new TimeSeriesRangeOption("24 Jam", $"/vendor-console/system/database-queries?volumeRange=24h&latencyRange={latencyRange}", is24h)
            ],
            Series =
            [
                new TimeSeriesDataset
                {
                    Name = "Total Query",
                    Data = totals,
                    Color = "#3d6b52",
                    Type = "line",
                    ShowArea = true,
                    YAxisIndex = 0
                },
                new TimeSeriesDataset
                {
                    Name = "Slow Query",
                    Data = slows,
                    Color = "#b42318",
                    Type = "bar",
                    YAxisIndex = 0
                }
            ]
        };
    }

    private static TimeSeriesChartViewModel BuildLatencyChart(QuerySnapshot snapshot, string volumeRange, string latencyRange)
    {
        var is24h = latencyRange == "24h";
        var (labels, _, _, avgDurations) = AggregateBuckets(snapshot, is24h);

        return new TimeSeriesChartViewModel
        {
            Title = "Rata-rata Durasi SQL (ms)",
            Subtitle = $"Threshold slow query: {snapshot.SlowThresholdMs:0} ms.",
            HeightPx = 260,
            Labels = labels,
            Ranges =
            [
                new TimeSeriesRangeOption("1 Jam", $"/vendor-console/system/database-queries?volumeRange={volumeRange}&latencyRange=1h", !is24h),
                new TimeSeriesRangeOption("24 Jam", $"/vendor-console/system/database-queries?volumeRange={volumeRange}&latencyRange=24h", is24h)
            ],
            Series =
            [
                new TimeSeriesDataset
                {
                    Name = "Durasi (ms)",
                    Data = avgDurations,
                    Color = "#d97706",
                    Type = "line",
                    ShowArea = true,
                    YAxisIndex = 0,
                    Unit = "ms"
                }
            ]
        };
    }

    public static string GetCommandBadgeClass(string commandType) => commandType switch
    {
        "SELECT" => "bg-body-secondary text-body",
        "INSERT" => "bg-success-subtle text-success-emphasis",
        "UPDATE" => "bg-warning-subtle text-warning-emphasis",
        "DELETE" => "bg-danger-subtle text-danger-emphasis",
        _ => "bg-info-subtle text-info-emphasis"
    };

    public static string GetSqlPreview(string sql)
    {
        var statements = sql.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var primary = statements.FirstOrDefault(s =>
            !(s.TrimStart().StartsWith("INSERT", StringComparison.OrdinalIgnoreCase) &&
              (s.Contains("audit_log", StringComparison.OrdinalIgnoreCase) ||
               s.Contains("outbox", StringComparison.OrdinalIgnoreCase))))
            ?? sql;

        var singleLine = string.Join(' ', primary.Split(['\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries));
        return singleLine.Length > 90 ? singleLine[..90] + "..." : singleLine;
    }
}
