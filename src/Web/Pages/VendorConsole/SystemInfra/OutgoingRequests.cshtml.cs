using FTI.SQMS.Web.Infrastructures.Observability.OutgoingRequestObserver;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.SharedKernel.Models.Views;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FTI.SQMS.Web.Pages.VendorConsole.SystemInfra;

public sealed class OutgoingRequestsModel(
    IOutgoingRequestTrackerService tracker) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string Range { get; set; } = "1h";

    public OutgoingRequestSnapshot Snapshot { get; private set; } = new();
    public TimeSeriesChartViewModel OutgoingChart { get; private set; } = new();

    public void OnGet()
    {
        var normalizedRange = string.Equals(Range, "24h", StringComparison.OrdinalIgnoreCase) ? "24h" : "1h";
        Range = normalizedRange;

        Snapshot = tracker.GetSnapshot();
        OutgoingChart = BuildChart(Snapshot, normalizedRange);
    }

    private static TimeSeriesChartViewModel BuildChart(OutgoingRequestSnapshot snapshot, string range)
    {
        var nowLocal = DateTimeOffset.UtcNow.ToLocalTime();
        var is24h = range == "24h";

        var labels = new List<string>();
        var totals = new List<double>();
        var faileds = new List<double>();
        var latencies = new List<double>();

        if (is24h)
        {
            var endHour = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, nowLocal.Hour, 0, 0);
            var startHour = endHour.AddHours(-23);

            var grouped = snapshot.RecentRequests
                .GroupBy(r =>
                {
                    var local = r.TimestampUtc.ToLocalTime();
                    return new DateTime(local.Year, local.Month, local.Day, local.Hour, 0, 0);
                })
                .ToDictionary(g => g.Key, g => g.ToArray());

            for (var h = startHour; h <= endHour; h = h.AddHours(1))
            {
                labels.Add(h.ToString("HH:00"));
                if (grouped.TryGetValue(h, out var items))
                {
                    totals.Add(items.Length);
                    faileds.Add(items.Count(x => x.IsFailed));
                    latencies.Add(Math.Round(items.Average(x => x.DurationMs), 1));
                }
                else
                {
                    totals.Add(0);
                    faileds.Add(0);
                    latencies.Add(0);
                }
            }
        }
        else
        {
            var flooredMinute = (nowLocal.Minute / 5) * 5;
            var endSlot = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, nowLocal.Hour, flooredMinute, 0);
            var startSlot = endSlot.AddMinutes(-55);

            var grouped = snapshot.RecentRequests
                .GroupBy(r =>
                {
                    var local = r.TimestampUtc.ToLocalTime();
                    return new DateTime(local.Year, local.Month, local.Day, local.Hour, (local.Minute / 5) * 5, 0);
                })
                .ToDictionary(g => g.Key, g => g.ToArray());

            for (var s = startSlot; s <= endSlot; s = s.AddMinutes(5))
            {
                labels.Add(s.ToString("HH:mm"));
                if (grouped.TryGetValue(s, out var items))
                {
                    totals.Add(items.Length);
                    faileds.Add(items.Count(x => x.IsFailed));
                    latencies.Add(Math.Round(items.Average(x => x.DurationMs), 1));
                }
                else
                {
                    totals.Add(0);
                    faileds.Add(0);
                    latencies.Add(0);
                }
            }
        }

        return new TimeSeriesChartViewModel
        {
            Title = "Tren Outgoing Requests & Latensi",
            Subtitle = is24h
                ? "Request HTTP keluar, gagal/timeout, dan rata-rata durasi per jam (24 jam terakhir)."
                : "Request HTTP keluar, gagal/timeout, dan rata-rata durasi per 5 menit (1 jam terakhir).",
            HeightPx = 280,
            EmptyMessage = "Belum ada outgoing request yang tercatat.",
            SecondaryYAxisUnit = "ms",
            Labels = labels,
            Ranges =
            [
                new TimeSeriesRangeOption("1 Jam", "/vendor-console/system/outgoing-request?range=1h", !is24h),
                new TimeSeriesRangeOption("24 Jam", "/vendor-console/system/outgoing-request?range=24h", is24h)
            ],
            Series =
            [
                new TimeSeriesDataset
                {
                    Name = "Total Outgoing",
                    Data = totals,
                    Color = "#3d6b52",
                    Type = "line",
                    ShowArea = true,
                    YAxisIndex = 0
                },
                new TimeSeriesDataset
                {
                    Name = "Gagal / Timeout",
                    Data = faileds,
                    Color = "#b42318",
                    Type = "bar",
                    YAxisIndex = 0
                },
                new TimeSeriesDataset
                {
                    Name = "Rata-rata Durasi",
                    Data = latencies,
                    Color = "#d97706",
                    Type = "line",
                    Dashed = true,
                    YAxisIndex = 1,
                    Unit = "ms"
                }
            ]
        };
    }

    public static string GetStatusBadgeClass(int? statusCode, bool isFailed)
    {
        if (isFailed || statusCode is null or >= 500)
            return "bg-danger-subtle text-danger-emphasis";
        if (statusCode >= 400)
            return "bg-warning-subtle text-warning-emphasis";
        return "bg-success-subtle text-success-emphasis";
    }

    public static string GetMethodBadgeClass(string method) => method.ToUpperInvariant() switch
    {
        "POST" => "bg-primary-subtle text-primary-emphasis",
        "PUT" or "PATCH" => "bg-warning-subtle text-warning-emphasis",
        "DELETE" => "bg-danger-subtle text-danger-emphasis",
        _ => "bg-body-secondary text-body"
    };
}
