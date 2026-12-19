using FTI.SQMS.Web.Modules.Devices.Interfaces;
using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.Modules.Devices.Models;
using Microsoft.EntityFrameworkCore;

namespace FTI.SQMS.Web.Modules.Devices.Services;

internal sealed class DevicesQueryService : IDevicesQueryService
{
    private readonly IApplicationDbContext _dbContext;

    public DevicesQueryService(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<IReadOnlyList<KioskDeviceSummaryResponse>>> GetAllDevicesAsync(
        CancellationToken cancellationToken)
    {
        var rawDevices = await _dbContext.KioskDevices
            .AsNoTracking()
            .OrderBy(d => d.DeviceCode)
            .ToListAsync(cancellationToken);

        var result = rawDevices.Select(d => new KioskDeviceSummaryResponse
        {
            Id = d.Id,
            DeviceCode = d.DeviceCode,
            Name = d.Name,
            Location = d.Location,
            IsSimulated = d.IsSimulated,
            Status = d.Status,
            LastHeartbeatAt = d.LastHeartbeatAt,
            MqttTopic = $"fti-sqms/kiosk/{d.DeviceCode}/status",
            FirmwareInfo = d.IsSimulated ? "ESP32-Wokwi v1.0 (Simulasi)" : "ESP32-WROOM v1.0"
        }).ToList();

        return Result<IReadOnlyList<KioskDeviceSummaryResponse>>.Success(result);
    }
}
