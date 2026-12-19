using System.ComponentModel.DataAnnotations;

namespace FTI.SQMS.Web.Modules.Queues.Models;

public sealed record DisplayBoardResponse
{
    [Display(Name = "Tanggal Layanan")]
    public DateOnly ServiceDate { get; init; }

    [Display(Name = "Waktu Pembaruan")]
    public DateTimeOffset GeneratedAt { get; init; }

    [Display(Name = "Daftar Antrean per Program Studi")]
    public IReadOnlyList<DepartmentQueueBoardResponse> Departments { get; init; } = [];
}
