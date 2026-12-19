using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.Infrastructures.Observability.CacheObserver;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.SharedKernel.Models.Views;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FTI.SQMS.Web.Pages.VendorConsole.SystemInfra;

public sealed class CacheModel(
    ICacheMetricsService cacheMetrics,
    INotyfService notyf) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string Range { get; set; } = "1h";

    public CacheSnapshot Snapshot { get; private set; } = new();
    public TimeSeriesChartViewModel CacheChart { get; private set; } = new();

    public void OnGet()
    {
        var normalizedRange = string.Equals(Range, "24h", StringComparison.OrdinalIgnoreCase) ? "24h" : "1h";
        Range = normalizedRange;

        Snapshot = cacheMetrics.GetSnapshot();
        CacheChart = BuildChart(Snapshot, normalizedRange);
    }

    public IActionResult OnPostEvict(string key)
    {
        if (!string.IsNullOrWhiteSpace(key))
        {
            cacheMetrics.EvictKey(key);
            notyf.Success($"Key cache '{key}' berhasil dihapus.");
        }

        return RedirectToPage(new { range = Range });
    }

    public IActionResult OnPostFlushAll()
    {
        var removed = cacheMetrics.FlushAll();
        notyf.Success($"{removed} key cache berhasil dibersihkan.");
        return RedirectToPage(new { range = Range });
    }

    private static TimeSeriesChartViewModel BuildChart(CacheSnapshot snapshot, string range)
    {
        var nowLocal = DateTimeOffset.UtcNow.ToLocalTime();
        var is24h = range == "24h";

        var labels = new List<string>();
        var hits = new List<double>();
        var misses = new List<double>();

        if (is24h)
        {
            var endHour = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, nowLocal.Hour, 0, 0);
            var startHour = endHour.AddHours(-23);

            var grouped = snapshot.RecentEvents
                .GroupBy(e =>
                {
                    var local = e.TimestampUtc.ToLocalTime();
                    return new DateTime(local.Year, local.Month, local.Day, local.Hour, 0, 0);
                })
                .ToDictionary(g => g.Key, g => g.ToArray());

            for (var h = startHour; h <= endHour; h = h.AddHours(1))
            {
                labels.Add(h.ToString("HH:00"));
                if (grouped.TryGetValue(h, out var items))
                {
                    hits.Add(items.Count(x => x.Operation == "HIT"));
                    misses.Add(items.Count(x => x.Operation == "MISS"));
                }
                else
                {
                    hits.Add(0);
                    misses.Add(0);
                }
            }
        }
        else
        {
            var flooredMinute = (nowLocal.Minute / 5) * 5;
            var endSlot = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, nowLocal.Hour, flooredMinute, 0);
            var startSlot = endSlot.AddMinutes(-55);

            var grouped = snapshot.RecentEvents
                .GroupBy(e =>
                {
                    var local = e.TimestampUtc.ToLocalTime();
                    return new DateTime(local.Year, local.Month, local.Day, local.Hour, (local.Minute / 5) * 5, 0);
                })
                .ToDictionary(g => g.Key, g => g.ToArray());

            for (var s = startSlot; s <= endSlot; s = s.AddMinutes(5))
            {
                labels.Add(s.ToString("HH:mm"));
                if (grouped.TryGetValue(s, out var items))
                {
                    hits.Add(items.Count(x => x.Operation == "HIT"));
                    misses.Add(items.Count(x => x.Operation == "MISS"));
                }
                else
                {
                    hits.Add(0);
                    misses.Add(0);
                }
            }
        }

        return new TimeSeriesChartViewModel
        {
            Title = "Tren Cache Hits vs Misses",
            Subtitle = is24h ? "Per jam (24 jam terakhir)." : "Per 5 menit (1 jam terakhir).",
            HeightPx = 270,
            Labels = labels,
            Ranges =
            [
                new TimeSeriesRangeOption("1 Jam", "/vendor-console/system/cache?range=1h", !is24h),
                new TimeSeriesRangeOption("24 Jam", "/vendor-console/system/cache?range=24h", is24h)
            ],
            Series =
            [
                new TimeSeriesDataset
                {
                    Name = "Cache Hit",
                    Data = hits,
                    Color = "#3d6b52",
                    Type = "line",
                    ShowArea = true,
                    YAxisIndex = 0
                },
                new TimeSeriesDataset
                {
                    Name = "Cache Miss",
                    Data = misses,
                    Color = "#d97706",
                    Type = "bar",
                    YAxisIndex = 0
                }
            ]
        };
    }

    public static string GetOperationBadgeClass(string op) => op switch
    {
        "HIT" => "bg-success-subtle text-success-emphasis",
        "MISS" => "bg-warning-subtle text-warning-emphasis",
        "SET" => "bg-primary-subtle text-primary-emphasis",
        "REMOVE" => "bg-danger-subtle text-danger-emphasis",
        _ => "bg-body-secondary text-body"
    };

    public static string GetOperationExplanation(string op) => op switch
    {
        "HIT" => "Data ditemukan langsung di RAM (IMemoryCache), sehingga aplikasi tidak perlu menjalankan query ulang ke PostgreSQL.",
        "MISS" => "Key belum ada di RAM atau masa berlaku (TTL) sudah habis. Aplikasi akan mengambil data terbaru dari sumber asli (DB/API) lalu menyimpannya kembali (SET).",
        "SET" => "Nilai baru berhasil disimpan ke IMemoryCache agar request berikutnya bisa dilayani langsung dari RAM.",
        "REMOVE" => "Key dihapus dari RAM secara manual (Evict / Flush All) atau otomatis saat invalidasi (mis. logout / revoke sesi).",
        _ => "Operasi cache standar."
    };

    public static string GetKeyContext(string key)
    {
        if (key.StartsWith("us:touch:", StringComparison.OrdinalIgnoreCase))
            return "Throttle update LastActiveAt (UserSessionService) — mencegah penulisan UPDATE user_session ke PostgreSQL di setiap request.";

        if (key.StartsWith("us:valid:", StringComparison.OrdinalIgnoreCase))
            return "Validasi Sesi Aktif (UserSessionService) — menyimpan status validitas session ID (sid) agar OnValidatePrincipal tidak query DB terus-menerus.";

        if (key.StartsWith("ff:", StringComparison.OrdinalIgnoreCase) || key.StartsWith("feature:", StringComparison.OrdinalIgnoreCase))
            return "Feature Flags Cache — menyimpan status aktif/nonaktif modul aplikasi.";

        if (key.StartsWith("cloudinary:", StringComparison.OrdinalIgnoreCase))
            return "Cloudinary Usage Cache — menyimpan hasil cek kuota/aset Cloudinary agar tidak kena rate limit API.";

        return "Cache aplikasi / internal ASP.NET Core.";
    }
}
