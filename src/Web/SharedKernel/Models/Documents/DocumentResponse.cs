

namespace FTI.SQMS.Web.SharedKernel.Models.Documents;

public sealed record class FileUploadResponse
{
    public string Url { get; init; } = string.Empty;
    public string PublicId { get; init; } = string.Empty;
}