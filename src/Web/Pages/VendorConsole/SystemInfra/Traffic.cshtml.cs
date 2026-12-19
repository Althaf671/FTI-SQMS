using FTI.SQMS.Web.Infrastructures.Observability;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.SharedKernel.Models.Views;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FTI.SQMS.Web.Pages.VendorConsole.SystemInfra;

public sealed class TrafficModel(
    ITrafficMetricsService trafficMetrics) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string Range { get; set; } = "1h";

    public TrafficSnapshot Snapshot { get; private set; } = new();
    public TimeSeriesChartViewModel TrafficChart { get; private set; } = new();

    public void OnGet()
    {
        var normalizedRange = string.Equals(Range, "24h", StringComparison.OrdinalIgnoreCase) ? "24h" : "1h";
        Range = normalizedRange;

        Snapshot = trafficMetrics.GetSnapshot();
        TrafficChart = BuildTrafficChart(Snapshot, normalizedRange);
    }

    private static TimeSeriesChartViewModel BuildTrafficChart(TrafficSnapshot snapshot, string range)
    {
        var nowLocal = DateTimeOffset.UtcNow.ToLocalTime();
        var is24h = range == "24h";

        var labels = new List<string>();
        var totals = new List<double>();
        var errors = new List<double>();
        var latencies = new List<double>();

        if (is24h)
        {
            var endHour = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, nowLocal.Hour, 0, 0);
            var startHour = endHour.AddHours(-23);

            var grouped = snapshot.RecentRequests
                .Concat(snapshot.AuthRequests)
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
                    errors.Add(items.Count(x => x.StatusCode >= 400));
                    latencies.Add(Math.Round(items.Average(x => x.DurationInMs), 1));
                }
                else
                {
                    totals.Add(0);
                    errors.Add(0);
                    latencies.Add(0);
                }
            }
        }
        else
        {
            var flooredMinute = (nowLocal.Minute / 5) * 5;
            var endSlot = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, nowLocal.Hour, flooredMinute, 0);
            var startSlot = endSlot.AddMinutes(-55); // 12 bucket x 5 menit = 1 jam

            var grouped = snapshot.RecentRequests
                .Concat(snapshot.AuthRequests)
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
                    errors.Add(items.Count(x => x.StatusCode >= 400));
                    latencies.Add(Math.Round(items.Average(x => x.DurationInMs), 1));
                }
                else
                {
                    totals.Add(0);
                    errors.Add(0);
                    latencies.Add(0);
                }
            }
        }

        return new TimeSeriesChartViewModel
        {
            Title = "Tren Traffic & Latensi",
            Subtitle = is24h
                ? "Volume request, error (4xx/5xx), dan rata-rata respons per jam (24 jam terakhir)."
                : "Volume request, error (4xx/5xx), dan rata-rata respons per 5 menit (1 jam terakhir).",
            HeightPx = 300,
            EmptyMessage = "Belum ada data traffic untuk ditampilkan pada grafik.",
            SecondaryYAxisUnit = "ms",
            Labels = labels,
            Ranges =
            [
                new TimeSeriesRangeOption("1 Jam", "/vendor-console/system/traffic?range=1h", !is24h),
                new TimeSeriesRangeOption("24 Jam", "/vendor-console/system/traffic?range=24h", is24h)
            ],
            Series =
            [
                new TimeSeriesDataset
                {
                    Name = "Total Request",
                    Data = totals,
                    Color = "#3d6b52",
                    Type = "line",
                    ShowArea = true,
                    YAxisIndex = 0
                },
                new TimeSeriesDataset
                {
                    Name = "Error (4xx/5xx)",
                    Data = errors,
                    Color = "#b42318",
                    Type = "bar",
                    YAxisIndex = 0
                },
                new TimeSeriesDataset
                {
                    Name = "Rata-rata Latensi",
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

    public static string GetStatusBadgeClass(int statusCode) => statusCode switch
    {
        >= 500 => "bg-danger-subtle text-danger-emphasis",
        429 => "bg-warning-subtle text-warning-emphasis",
        >= 400 => "bg-warning-subtle text-warning-emphasis",
        >= 300 => "bg-info-subtle text-info-emphasis",
        _ => "bg-success-subtle text-success-emphasis"
    };

    public static string GetMethodBadgeClass(string method) => method.ToUpperInvariant() switch
    {
        "POST" => "bg-primary-subtle text-primary-emphasis",
        "PUT" or "PATCH" => "bg-warning-subtle text-warning-emphasis",
        "DELETE" => "bg-danger-subtle text-danger-emphasis",
        _ => "bg-body-secondary text-body"
    };

    public static string GetStatusTitle(int statusCode) => statusCode switch
    {
        200 => "OK",
        201 => "Created",
        204 => "No Content",
        301 => "Moved Permanently",
        302 => "Found (Redirect)",
        304 => "Not Modified",
        400 => "Bad Request",
        401 => "Unauthorized",
        403 => "Forbidden",
        404 => "Not Found",
        405 => "Method Not Allowed",
        408 => "Request Timeout",
        409 => "Conflict",
        413 => "Payload Too Large",
        422 => "Unprocessable Entity",
        429 => "Too Many Requests",
        500 => "Internal Server Error",
        502 => "Bad Gateway",
        503 => "Service Unavailable",
        504 => "Gateway Timeout",
        _ => $"HTTP {statusCode}"
    };

    public static string GetStatusExplanation(int statusCode) => statusCode switch
    {
        >= 200 and < 300 => "Request berhasil diproses secara normal oleh server tanpa error.",
        301 or 302 or 303 or 307 or 308 => "Redirect standar (mis. setelah POST form berhasil, atau mengarahkan pengguna belum login ke /identity/login).",
        304 => "Konten tidak berubah; browser menggunakan salinan cache lokal.",
        400 => "Request tidak valid secara sintaks, parameter hilang, atau token CSRF (antiforgery) kedaluwarsa/tidak cocok.",
        401 => "Pengguna belum terautentikasi atau sesi/cookie sudah kedaluwarsa.",
        403 => "Pengguna sudah login, tetapi tidak memiliki role/permission yang diizinkan untuk membuka halaman atau aksi ini.",
        404 => "Halaman, file, atau data dengan ID yang diminta tidak ditemukan di server.",
        405 => "Metode HTTP (GET/POST/dll.) tidak didukung oleh endpoint ini.",
        409 => "Konflik data (mis. data duplikat atau concurrency conflict saat dua user mengubah data bersamaan).",
        413 => "Ukuran file atau payload yang diunggah melebihi batas maksimal server.",
        422 => "Format request benar, tetapi gagal lolos validasi bisnis atau ada field wajib yang tidak memenuhi aturan.",
        429 => "Klien melewati batas kuota Rate Limiter dalam jendela waktu tertentu (indikasi spam, brute-force, atau klik berulang terlalu cepat).",
        500 => "Terjadi unhandled exception di server. Periksa halaman Monitoring > Exceptions untuk melihat pesan error dan stack trace lengkap.",
        502 or 503 or 504 => "Layanan sementara tidak tersedia, overload, atau timeout di sisi server/upstream.",
        >= 400 and < 500 => "Kesalahan pada sisi klien (input tidak valid atau akses ditolak).",
        >= 500 => "Kesalahan internal pada sisi server.",
        _ => "Respons HTTP standar."
    };
}
