using FTI.SQMS.Web.Modules.Devices.Common.Enums;

namespace FTI.SQMS.Web.Modules.Devices.Models;

public sealed record KioskDeviceSummaryResponse
{
    public string Id { get; init; } = string.Empty;
    public string DeviceCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Location { get; init; } = string.Empty;
    public bool IsSimulated { get; init; }
    public DeviceStatus Status { get; init; }
    public DateTimeOffset? LastHeartbeatAt { get; init; }
    public string MqttTopic { get; init; } = string.Empty;
    public string FirmwareInfo { get; init; } = string.Empty;
}
