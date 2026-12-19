using FTI.SQMS.Web.Modules.Queues.Domain;
using FTI.SQMS.Web.SharedKernel.Enums;
using FTI.SQMS.Web.SharedKernel.Errors;

namespace FTI.SQMS.Web.Modules.Queues.Common.Errors;

internal static class QueueTicketErrors
{
    private const string Domain = nameof(QueueTicket);

    public static readonly Error NotFound =
        Error.Create(
            ErrorType.NotFound,
            $"{Domain}.NotFound",
            "Tiket antrean tidak ditemukan.",
            Domain);

    public static readonly Error InvalidStatusTransition =
        Error.Create(
            ErrorType.Conflict,
            $"{Domain}.InvalidStatusTransition",
            "Perubahan status tiket tidak valid untuk kondisi saat ini.",
            Domain);
}
