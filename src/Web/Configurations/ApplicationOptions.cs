using System.ComponentModel.DataAnnotations;

namespace FTI.SQMS.Web.Configurations;

internal sealed class ApplicationOptions
{
    public const string SectionName = "App";

    [Required(ErrorMessage = "App:PublicBaseUrl wajib diisi.")]
    public string PublicBaseUrl { get; init; } = string.Empty;
}