using System.ComponentModel.DataAnnotations;

namespace FTI.SQMS.Web.SharedKernel.Models.Auditing;

public sealed record AuditLogResponse
{
    public string Id { get; init; } = string.Empty;

    [Display(Name = "Aktor")]
    public string ActorUserName { get; init; } = string.Empty;

    [Display(Name = "Aksi")]
    public string Action { get; init; } = string.Empty;

    [Display(Name = "Entitas")]
    public string EntityType { get; init; } = string.Empty;

    [Display(Name = "ID Entitas")]
    public string? EntityId { get; init; }

    [Display(Name = "Deskripsi")]
    public string? Description { get; init; }

    public string? PreviousValues { get; init; }
    public string? NewValues { get; init; }

    [Display(Name = "Alamat IP")]
    public string IpAddress { get; init; } = "-";

    [Display(Name = "Waktu")]
    public DateTimeOffset OccurredOn { get; init; }
}

public sealed record AuditLogListResponse
{
    public IReadOnlyList<AuditLogResponse> Items { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }

    public int TotalPages =>
        PageSize > 0
            ? (int)Math.Ceiling((double)TotalCount / PageSize)
            : 0;
}
