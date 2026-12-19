

using System.ComponentModel.DataAnnotations;

namespace FTI.SQMS.Web.Infrastructures.Outbox;

internal sealed class OutboxOptions
{
    public const string SectionName = "Outbox";

    [Range(1, 500, ErrorMessage = "Outbox:BatchSize harus antara 1 sampai 500.")]
    public int BatchSize { get; set; } = 20;

    [Range(1, 20, ErrorMessage = "Outbox:MaxAttempts harus antara 1 sampai 20.")]
    public int MaxAttempts { get; set; } = 5;

    [Range(1, 3600, ErrorMessage = "Outbox:PollingIntervalSeconds harus antara 1 sampai 3600 detik.")]
    public int PollingIntervalSeconds { get; set; } = 5;

    [Range(1, 168, ErrorMessage = "Outbox:CleanupIntervalHours harus antara 1 sampai 168 jam.")]
    public int CleanupIntervalHours { get; set; } = 6;

    [Range(1, 365, ErrorMessage = "Outbox:RetentionDays harus antara 1 sampai 365 hari.")]
    public int RetentionDays { get; set; } = 7;
}