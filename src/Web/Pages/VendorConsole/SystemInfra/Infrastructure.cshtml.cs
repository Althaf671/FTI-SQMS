using FTI.SQMS.Web.Infrastructures.Observability;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FTI.SQMS.Web.Pages.VendorConsole.SystemInfra;

public sealed class InfrastructureModel(
    IInfrastructureMetricsService metricsService) : PageModel
{
    public InfrastructureSnapshot Snapshot { get; private set; } = new();

    public int MemoryUsagePercent => Snapshot.GcTotalAvailableMemoryBytes > 0
        ? (int)Math.Clamp(
            Math.Round((double)Snapshot.WorkingSetBytes / Snapshot.GcTotalAvailableMemoryBytes * 100),
            0, 100)
        : 0;

    public int ConnectionUsagePercent => Snapshot.MaxConnections > 0
        ? (int)Math.Clamp(
            Math.Round((double)Snapshot.ActiveConnections / Snapshot.MaxConnections * 100),
            0, 100)
        : 0;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Snapshot = await metricsService.GetSnapshotAsync(cancellationToken);
    }

    public static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = Math.Max(bytes, 0);
        int unit = 0;

        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return unit == 0 ? $"{value:0} {units[unit]}" : $"{value:0.##} {units[unit]}";
    }

    public static string FormatUptime(TimeSpan uptime)
    {
        if (uptime.TotalDays >= 1)
            return $"{(int)uptime.TotalDays} hari {uptime.Hours} jam {uptime.Minutes} mnt";
        if (uptime.TotalHours >= 1)
            return $"{uptime.Hours} jam {uptime.Minutes} mnt {uptime.Seconds} dtk";
        if (uptime.TotalMinutes >= 1)
            return $"{uptime.Minutes} mnt {uptime.Seconds} dtk";
        return $"{uptime.Seconds} detik";
    }
}
