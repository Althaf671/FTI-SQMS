using FTI.SQMS.Web.Modules.Devices.Common.Errors;
using FTI.SQMS.Web.Modules.Devices.Interfaces;
using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FTI.SQMS.Web.Modules.Devices.Services;

internal sealed class DevicesCommandService : IDevicesCommandService
{
    private readonly IApplicationDbContext _dbContext;

    public DevicesCommandService(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> RecordHeartbeatAsync(
        string deviceCode,
        string? metadataJson,
        CancellationToken cancellationToken)
    {
        var normalizedCode = deviceCode.Trim().ToUpperInvariant();
        var device = await _dbContext.KioskDevices
            .FirstOrDefaultAsync(d => d.DeviceCode == normalizedCode, cancellationToken);

        if (device is null)
            return Result.Failure(KioskDeviceErrors.NotFound);

        var result = device.RecordHeartbeat(metadataJson);
        if (result.IsFailure)
            return result;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success;
    }

    public async Task<Result> MarkOfflineAsync(
        string deviceCode,
        CancellationToken cancellationToken)
    {
        var normalizedCode = deviceCode.Trim().ToUpperInvariant();
        var device = await _dbContext.KioskDevices
            .FirstOrDefaultAsync(d => d.DeviceCode == normalizedCode, cancellationToken);

        if (device is null)
            return Result.Failure(KioskDeviceErrors.NotFound);

        var result = device.MarkOffline();
        if (result.IsFailure)
            return result;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success;
    }
}
