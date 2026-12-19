using FTI.SQMS.Web.SharedKernel.Enums;

namespace FTI.SQMS.Web.SharedKernel.Errors;

public static class UriError
{
    private const string Domain = nameof(Uri);

    public static readonly Error Empty =
        Error.Create(
            ErrorType.BadRequest,
            $"{Domain}.Empty",
            "URL tidak boleh kosong.",
            Domain);

    public static readonly Error TooLong =
        Error.Create(
            ErrorType.BadRequest,
            $"{Domain}.TooLong",
            "Panjang URL maksimal 2056 karakter.",
            Domain);

    public static readonly Error InvalidFormat =
        Error.Create(
            ErrorType.BadRequest,
            $"{Domain}.InvalidFormat",
            "Format URL tidak valid.",
            Domain);

    public static readonly Error UnsupportedScheme =
        Error.Create(
            ErrorType.BadRequest,
            $"{Domain}.UnsupportedScheme",
            "URL hanya diperbolehkan menggunakan protokol http:// atau https://.",
            Domain);

    public static readonly Error UnsafeContent =
        Error.Create(
            ErrorType.BadRequest,
            $"{Domain}.UnsafeContent",
            "URL mengandung karakter atau pola yang tidak aman.",
            Domain);

    public static readonly Error InvalidHost =
        Error.Create(
            ErrorType.BadRequest,
            $"{Domain}.InvalidHost",
            "Host atau domain URL tidak valid atau tidak diizinkan.",
            Domain);

    public static readonly Error HostNotAllowed =
        Error.Create(
            ErrorType.BadRequest,
            $"{Domain}.HostNotAllowed",
            "Domain URL tidak termasuk dalam daftar domain yang diizinkan.",
            Domain);
}
