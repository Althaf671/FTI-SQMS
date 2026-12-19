using FTI.SQMS.Web.Infrastructures.Observability;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.SharedKernel.Models.Views;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FTI.SQMS.Web.Pages.VendorConsole.SystemInfra;

public sealed class ExceptionsModel(
    IExceptionTrackerService exceptionTracker) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string Range { get; set; } = "1h";

    public ExceptionSnapshot Snapshot { get; private set; } = new();
    public TimeSeriesChartViewModel ExceptionChart { get; private set; } = new();

    public void OnGet()
    {
        var normalizedRange = string.Equals(Range, "24h", StringComparison.OrdinalIgnoreCase) ? "24h" : "1h";
        Range = normalizedRange;

        Snapshot = exceptionTracker.GetSnapshot();
        ExceptionChart = BuildExceptionChart(Snapshot, normalizedRange);
    }

    private static TimeSeriesChartViewModel BuildExceptionChart(ExceptionSnapshot snapshot, string range)
    {
        var nowLocal = DateTimeOffset.UtcNow.ToLocalTime();
        var is24h = range == "24h";

        var labels = new List<string>();
        var counts = new List<double>();

        if (is24h)
        {
            var endHour = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, nowLocal.Hour, 0, 0);
            var startHour = endHour.AddHours(-23);

            var grouped = snapshot.RecentExceptions
                .GroupBy(e =>
                {
                    var local = e.TimestampUtc.ToLocalTime();
                    return new DateTime(local.Year, local.Month, local.Day, local.Hour, 0, 0);
                })
                .ToDictionary(g => g.Key, g => g.Count());

            for (var h = startHour; h <= endHour; h = h.AddHours(1))
            {
                labels.Add(h.ToString("HH:00"));
                counts.Add(grouped.TryGetValue(h, out var c) ? c : 0);
            }
        }
        else
        {
            var flooredMinute = (nowLocal.Minute / 5) * 5;
            var endSlot = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, nowLocal.Hour, flooredMinute, 0);
            var startSlot = endSlot.AddMinutes(-55);

            var grouped = snapshot.RecentExceptions
                .GroupBy(e =>
                {
                    var local = e.TimestampUtc.ToLocalTime();
                    return new DateTime(local.Year, local.Month, local.Day, local.Hour, (local.Minute / 5) * 5, 0);
                })
                .ToDictionary(g => g.Key, g => g.Count());

            for (var s = startSlot; s <= endSlot; s = s.AddMinutes(5))
            {
                labels.Add(s.ToString("HH:mm"));
                counts.Add(grouped.TryGetValue(s, out var c) ? c : 0);
            }
        }

        return new TimeSeriesChartViewModel
        {
            Title = "Tren Exception",
            Subtitle = is24h
                ? "Jumlah unhandled exception per jam (24 jam terakhir)."
                : "Jumlah unhandled exception per 5 menit (1 jam terakhir).",
            HeightPx = 280,
            EmptyMessage = "Tidak ada exception yang tercatat.",
            Labels = labels,
            Ranges =
            [
                new TimeSeriesRangeOption("1 Jam", "/vendor-console/system/exceptions?range=1h", !is24h),
                new TimeSeriesRangeOption("24 Jam", "/vendor-console/system/exceptions?range=24h", is24h)
            ],
            Series =
            [
                new TimeSeriesDataset
                {
                    Name = "Exceptions",
                    Data = counts,
                    Color = "#b42318",
                    Type = "bar",
                    YAxisIndex = 0
                }
            ]
        };
    }

    public static string GetMethodBadgeClass(string method) => method.ToUpperInvariant() switch
    {
        "POST" => "bg-primary-subtle text-primary-emphasis",
        "PUT" or "PATCH" => "bg-warning-subtle text-warning-emphasis",
        "DELETE" => "bg-danger-subtle text-danger-emphasis",
        _ => "bg-body-secondary text-body"
    };
}
