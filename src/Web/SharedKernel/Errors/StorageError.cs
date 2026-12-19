

using FTI.SQMS.Web.SharedKernel.Enums;

namespace FTI.SQMS.Web.SharedKernel.Errors;

internal static class StorageError
{
    private const string Domain = "Storage";

    public static readonly Error FileRequired =
        Error.Create(
            ErrorType.BadRequest,
            $"{Domain}.FileRequired",
            "File gambar wajib diunggah.",
            Domain);

    public static readonly Error FileEmpty =
        Error.Create(
            ErrorType.BadRequest,
            $"{Domain}.FileEmpty",
            "File gambar tidak boleh kosong.",
            Domain);

    public static readonly Error DirectoryRequired =
        Error.Create(
            ErrorType.BadRequest,
            $"{Domain}.DirectoryRequired",
            "Direktori penyimpanan gambar wajib ditentukan.",
            Domain);

    public static readonly Error PublicIdRequired =
        Error.Create(
            ErrorType.BadRequest,
            $"{Domain}.PublicIdRequired",
            "Public ID gambar wajib ditentukan.",
            Domain);

    public static readonly Error UploadFailed =
        Error.Create(
            ErrorType.InternalServerError,
            $"{Domain}.UploadFailed",
            "Gagal mengunggah gambar.",
            Domain);

    public static readonly Error InvalidUploadResponse =
        Error.Create(
            ErrorType.InternalServerError,
            $"{Domain}.InvalidUploadResponse",
            "Penyimpanan gambar tidak mengembalikan informasi yang valid.",
            Domain);

    public static readonly Error DeleteFailed =
        Error.Create(
            ErrorType.InternalServerError,
            $"{Domain}.DeleteFailed",
            "Gagal menghapus gambar dari penyimpanan.",
            Domain);
}