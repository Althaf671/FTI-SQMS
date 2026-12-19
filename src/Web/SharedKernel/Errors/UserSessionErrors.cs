using FTI.SQMS.Web.Infrastructures.Identity;
using FTI.SQMS.Web.SharedKernel.Enums;

namespace FTI.SQMS.Web.SharedKernel.Errors;

internal static class UserSessionErrors
{
    private const string Domain = nameof(UserSession);

    public static readonly Error AppUserNotFound =
        Error.Create(
            ErrorType.NotFound,
            $"{Domain}.AppUserNotFound",
            "Gagal mengambil list sesi aktif karena ID user terkait tidak ditemukan.",
            Domain);

    public static readonly Error NotFound =
        Error.Create(
            ErrorType.NotFound,
            $"{Domain}.NotFound",
            "Gagal revoke sesi ini karena ID user terkait tidak ditemukan.",
            Domain);
}