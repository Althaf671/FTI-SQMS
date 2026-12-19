using System.ComponentModel.DataAnnotations;

namespace FTI.SQMS.Web.Modules.Queues.Models;

public sealed record IssueTicketResponse
{
    [Display(Name = "ID Tiket")]
    public string TicketId { get; init; } = string.Empty;

    [Display(Name = "Nomor Antrean")]
    public string TicketNumber { get; init; } = string.Empty;

    [Display(Name = "Nomor Urut")]
    public int SequenceNumber { get; init; }

    [Display(Name = "Kode Program Studi")]
    public string DepartmentCode { get; init; } = string.Empty;

    [Display(Name = "Nama Program Studi")]
    public string DepartmentName { get; init; } = string.Empty;

    [Display(Name = "Antrean di Depan")]
    public int WaitingAheadCount { get; init; }

    [Display(Name = "Estimasi Waktu Tunggu (Menit)")]
    public int? EstimatedWaitMinutes { get; init; }

    [Display(Name = "Kategori Kepadatan")]
    public string CrowdingLevel { get; init; } = string.Empty;

    [Display(Name = "Waktu Diterbitkan")]
    public DateTimeOffset IssuedAt { get; init; }
}
