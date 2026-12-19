using System.ComponentModel.DataAnnotations;
using FTI.SQMS.Web.Modules.Departments.Common.Enums;

namespace FTI.SQMS.Web.Modules.Queues.Models;

public sealed record DepartmentQueueBoardResponse
{
    [Display(Name = "ID Program Studi")]
    public string DepartmentId { get; init; } = string.Empty;

    [Display(Name = "Kode Program Studi")]
    public string DepartmentCode { get; init; } = string.Empty;

    [Display(Name = "Nama Program Studi")]
    public string DepartmentName { get; init; } = string.Empty;

    [Display(Name = "ID Loket Aktif")]
    public string? ActiveServiceDeskId { get; init; }

    [Display(Name = "Nama Loket Aktif")]
    public string? ActiveServiceDeskName { get; init; }

    [Display(Name = "Status Loket")]
    public ServiceDeskStatus DeskStatus { get; init; }

    [Display(Name = "Tiket Sedang Dipanggil")]
    public QueueTicketResponse? CurrentTicket { get; init; }

    [Display(Name = "Daftar Tunggu")]
    public IReadOnlyList<QueueTicketResponse> WaitingList { get; init; } = [];

    [Display(Name = "Daftar Dilewati")]
    public IReadOnlyList<QueueTicketResponse> SkippedList { get; init; } = [];

    [Display(Name = "Jumlah Menunggu")]
    public int WaitingCount { get; init; }

    [Display(Name = "Jumlah Selesai Hari Ini")]
    public int CompletedTodayCount { get; init; }

    [Display(Name = "Estimasi Waktu Tunggu (Menit)")]
    public int? EstimatedWaitMinutes { get; init; }

    [Display(Name = "Kategori Kepadatan")]
    public string CrowdingLevel { get; init; } = string.Empty;
}
