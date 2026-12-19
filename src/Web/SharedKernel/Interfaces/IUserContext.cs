

using System.Net;

namespace FTI.SQMS.Web.SharedKernel.Interfaces;

public interface IUserContext
{
    public string? UserId { get; }
    public string? Username { get; }
    public bool IsAuthenticated { get; }
    public IPAddress? IpAddress { get; }
    public IEnumerable<string> Roles { get; }
    public bool IsInRole(string role);
    public string? SessionId { get; }
    public string? DepartmentCode { get; }
}