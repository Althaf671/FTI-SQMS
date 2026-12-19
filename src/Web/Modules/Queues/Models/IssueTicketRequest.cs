using System.ComponentModel.DataAnnotations;
using FTI.SQMS.Web.Modules.Queues.Common.Enums;

namespace FTI.SQMS.Web.Modules.Queues.Models;

public sealed record IssueTicketRequest
{
    [Display(Name = "Kode Program Studi")]
    [Required(ErrorMessage = "Kode program studi wajib diisi.")]
    [MaxLength(20, ErrorMessage = "Kode program studi terlalu panjang.")]
    public string DepartmentCode { get; set; } = string.Empty;

    [Display(Name = "Sumber Kanal")]
    public TicketSourceChannel SourceChannel { get; set; } = TicketSourceChannel.KioskIoT;

    [Display(Name = "Kode Perangkat Loket")]
    [MaxLength(50, ErrorMessage = "Kode perangkat loket terlalu panjang.")]
    public string? DeviceCode { get; set; }

    [Display(Name = "Kategori Layanan")]
    [MaxLength(100, ErrorMessage = "Kategori layanan terlalu panjang.")]
    public string? ServiceCategory { get; set; }
}
