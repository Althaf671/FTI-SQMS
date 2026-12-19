

using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Models.Documents;

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IStorageService
{
    public Task<Result<FileUploadResponse>> UploadAsync(
        IFormFile file,
        string directory,
        CancellationToken cancellationToken);

    public Task<Result<FileUploadResponse>> UploadAsync(
        IFormFile file,
        string directory,
        IEnumerable<string> allowedMimeTypes,
        CancellationToken cancellationToken);

    public Task<Result> DeleteAsync(
        string publicId,
        CancellationToken cancellationToken);
}