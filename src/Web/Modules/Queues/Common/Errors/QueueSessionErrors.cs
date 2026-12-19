using FTI.SQMS.Web.Modules.Queues.Domain;
using FTI.SQMS.Web.SharedKernel.Enums;
using FTI.SQMS.Web.SharedKernel.Errors;

namespace FTI.SQMS.Web.Modules.Queues.Common.Errors;

internal static class QueueSessionErrors
{
    private const string Domain = nameof(QueueSession);

    public static readonly Error NotFound =
        Error.Create(
            ErrorType.NotFound,
            $"{Domain}.NotFound",
            "Sesi antrian tidak ditemukan.",
            Domain);

    public static readonly Error SessionClosed =
        Error.Create(
            ErrorType.Conflict,
            $"{Domain}.SessionClosed",
            "Sesi antrian ini sudah ditutup.",
            Domain);

    public static readonly Error CloseDateCantBeEarlierThanOpen =
        Error.Create(
            ErrorType.BadRequest,
            $"{Domain}.CloseDateCantBeEarlierThanOpen",
            "Jam tutup tidak boleh lebih dulu dari jam buka hari ini.",
            Domain);
}