using System.ComponentModel.DataAnnotations;
using FTI.SQMS.Web.Modules.Queues.Common.Enums;

namespace FTI.SQMS.Web.Modules.Queues.Models;

public sealed record QueueTicketResponse
{
    [Display(Name = "ID Tiket")]
    public string Id { get; init; } = string.Empty;

    [Display(Name = "Nomor Antrean")]
    public string TicketNumber { get; init; } = string.Empty;

    [Display(Name = "Nomor Urut")]
    public int SequenceNumber { get; init; }

    [Display(Name = "Kode Program Studi")]
    public string DepartmentCode { get; init; } = string.Empty;

    [Display(Name = "Status Tiket")]
    public QueueTicketStatus Status { get; init; }

    [Display(Name = "Sumber Kanal")]
    public TicketSourceChannel SourceChannel { get; init; }

    [Display(Name = "Kategori Layanan")]
    public string? ServiceCategory { get; init; }

    [Display(Name = "Estimasi Waktu Tunggu (Menit)")]
    public int? EstimatedWaitMinutes { get; init; }

    [Display(Name = "Jumlah Panggilan Ulang")]
    public int RecallCount { get; init; }

    [Display(Name = "ID Loket")]
    public string? ServiceDeskId { get; init; }

    [Display(Name = "Nama Loket")]
    public string? ServiceDeskName { get; init; }

    [Display(Name = "Waktu Diterbitkan")]
    public DateTimeOffset IssuedAt { get; init; }

    [Display(Name = "Waktu Dipanggil")]
    public DateTimeOffset? CalledAt { get; init; }

    [Display(Name = "Waktu Mulai Dilayani")]
    public DateTimeOffset? StartedAt { get; init; }

    [Display(Name = "Waktu Selesai")]
    public DateTimeOffset? CompletedAt { get; init; }
}
