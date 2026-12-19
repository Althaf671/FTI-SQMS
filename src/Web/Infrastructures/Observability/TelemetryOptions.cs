

using System.ComponentModel.DataAnnotations;

namespace FTI.SQMS.Web.Infrastructures.Observability;

internal sealed class TelemetryOptions
{
    public const string SectionName = "Observability";

    [Required(ErrorMessage = "Observability:ServiceName wajib diisi.")]
    public string ServiceName { get; init; } = "Barcelle";

    [Required(ErrorMessage = "Observability:ServiceVersion wajib diisi.")]
    public string ServiceVersion { get; init; } = "1.0.0";

    public bool EnableConsoleExporter { get; init; } = true;
    public bool EnableAspNetCoreInstrumentation { get; init; } = true;
    public bool EnableHttpClientInstrumentation { get; init; } = true;
}