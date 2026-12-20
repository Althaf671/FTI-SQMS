using FTI.SQMS.Web.Modules.Departments.Domain;
using FTI.SQMS.Web.SharedKernel.Enums;
using FTI.SQMS.Web.SharedKernel.Errors;

namespace FTI.SQMS.Web.Modules.Departments.Common.Errors;

internal static class ServiceDeskErrors
{
    private const string Domain = nameof(ServiceDesk);

    public static readonly Error NotFound =
        Error.Create(
            ErrorType.NotFound,
            $"{Domain}.NotFound",
            "Meja layanan tidak ditemukan.",
            Domain);

    public static readonly Error CantEditWhenClosed =
        Error.Create(
            ErrorType.Conflict,
            $"{Domain}.CantEditWhenClosed",
            "Tidak bisa mengubah data meja layanan jika status ditutup.",
            Domain);

    public static readonly Error AllDesksClosed =
        Error.Create(
            ErrorType.Conflict,
            $"{Domain}.AllDesksClosed",
            "Semua loket untuk program studi ini sedang tutup.",
            Domain);

    public static readonly Error ServingInProgress =
        Error.Create(
            ErrorType.Conflict,
            $"{Domain}.ServingInProgress",
            "Loket tidak dapat diistirahatkan saat sedang melayani mahasiswa. Selesaikan layanan terlebih dahulu.",
            Domain);

    public static readonly Error ActiveTicketsExist =
        Error.Create(
            ErrorType.Conflict,
            $"{Domain}.ActiveTicketsExist",
            "Loket tidak dapat ditutup karena masih ada tiket yang sedang dilayani atau menunggu di antrean.",
            Domain);

    public static readonly Error DeskNotOpen =
        Error.Create(
            ErrorType.Conflict,
            $"{Domain}.DeskNotOpen",
            "Aksi layanan tidak dapat dilakukan saat loket sedang Istirahat atau Tutup.",
            Domain);
}