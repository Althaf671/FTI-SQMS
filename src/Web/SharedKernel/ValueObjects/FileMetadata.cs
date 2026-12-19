

using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Constants;
using FTI.SQMS.Web.SharedKernel.Errors;
using FTI.SQMS.Web.SharedKernel.Helpers;

namespace FTI.SQMS.Web.SharedKernel.ValueObjects;

/// <summary>
/// Value Object yang merepresentasikan metadata file media yang tersimpan di object storage secara immutable.
/// </summary>
public sealed class FileMetadata : ValueObjectBase
{
    /// <summary>Identifier unik file pada storage provider (digunakan untuk operasi hapus dan retention).</summary>
    public string PublicId { get; private set; } = null!;

    /// <summary>URL publik absolut untuk mengakses file.</summary>
    public Uri Url { get; private set; } = null!;

    private FileMetadata() { }

    private FileMetadata(string publicId, Uri url)
    {
        PublicId = publicId;
        Url = url;
    }

    public static Result<FileMetadata> Create(string publicId, string url)
    {
        var normalizedPublicId = publicId?.Trim() ?? string.Empty;

        var imgUrl = UriHelper.CreateHttpUri(url);
        if (imgUrl.IsFailure)
            return Result<FileMetadata>.Failure(imgUrl.Error);

        var validation = Validate(normalizedPublicId, imgUrl.Value!);
        if (validation.IsFailure)
            return Result<FileMetadata>.Failure(validation.Error);

        return Result<FileMetadata>.Success(new FileMetadata(normalizedPublicId, imgUrl.Value!));
    }

    private static Result Validate(string publicId, Uri url)
    {
        if (string.IsNullOrWhiteSpace(publicId))
            return Result.Failure(FileMetadataError.PublicIdRequired);

        if (publicId.Length is < FileMetadataConstant.MinPublicIdLength)
            return Result.Failure(FileMetadataError.PublicIdTooShort);

        if (publicId.Length is > FileMetadataConstant.MaxPublicIdLength)
            return Result.Failure(FileMetadataError.PublicIdTooLong);

        if (url is null)
            return Result.Failure(FileMetadataError.UrlRequired);

        return Result.Success;
    }

    public override IEnumerable<object> GetAtomicValue()
    {
        yield return PublicId;
        yield return Url;
    }
}
