namespace FTI.SQMS.Web.SharedKernel.Models.Auth;

public sealed record UserSessionResponse
{
    public string Id { get; init; } = string.Empty;
    public string? IpAddress { get; init; }
    public string DeviceLabel { get; init; } = string.Empty;
    public string? DeviceDetail { get; init; }
    public DateTimeOffset LoggedAt { get; init; }
    public DateTimeOffset LastActiveAt { get; init; }
    public bool IsCurrent { get; init; }
}