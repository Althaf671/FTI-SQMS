

using FTI.SQMS.Web.SharedKernel.Enums;

namespace FTI.SQMS.Web.SharedKernel.Errors;

internal static class AuthorizationErrors
{
    private const string Domain = "Authorization";

    public static Error RoleMismatch(string role) =>
        Error.Create(
            ErrorType.Forbidden,
            $"{Domain}.RoleMismatch",
            $"Diperlukan role level: {role} untuk mengakses.",
            Domain);

    public static Error InsufficientPermission =
        Error.Create(
            ErrorType.Forbidden,
            $"{Domain}.InsufficientPermission",
            "Hak akses anda tidak cukup untuk melakukan tindakan ini.",
            Domain);

    public static Error CantAddClaimUserNotFound =
        Error.Create(
            ErrorType.NotFound,
            $"{Domain}.CantAddClaimUserNotFound",
            "Gagal memberi hak akses karena user tidak ditemukan.",
            Domain);

    public static Error FailedToAddOneOrMoreClaims =
        Error.Create(
            ErrorType.BadRequest,
            $"{Domain}.FailedToAddOneOrMoreClaims",
            "Gagal memberi satu atau lebih hak akses kepada user.",
            Domain);

    public static Error FailedToAssignRole =
        Error.Create(
            ErrorType.BadRequest,
            $"{Domain}.FailedToAssignRole",
            "Gagal memberi role kepada user.",
            Domain);
}