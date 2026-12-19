using FTI.SQMS.Web.Modules.Devices.Domain;
using FTI.SQMS.Web.SharedKernel.Enums;
using FTI.SQMS.Web.SharedKernel.Errors;

namespace FTI.SQMS.Web.Modules.Devices.Common.Errors;

internal static class KioskDeviceErrors
{
    private const string Domain = nameof(KioskDevice);

    public static readonly Error NotFound =
        Error.Create(
            ErrorType.NotFound,
            $"{Domain}.NotFound",
            "Perangkat loket tidak ditemukan.",
            Domain);
}
