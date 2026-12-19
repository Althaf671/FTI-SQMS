using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.Modules.Devices.Models;

namespace FTI.SQMS.Web.Modules.Devices.Interfaces;

public interface IDevicesQueryService
{
    public Task<Result<IReadOnlyList<KioskDeviceSummaryResponse>>> GetAllDevicesAsync(
        CancellationToken cancellationToken);
}
