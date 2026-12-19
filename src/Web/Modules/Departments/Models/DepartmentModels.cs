namespace FTI.SQMS.Web.Modules.Departments.Models;

public sealed record ServiceDeskSummaryResponse
{
    public string Id { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string DepartmentId { get; init; } = string.Empty;
    public string DepartmentCode { get; init; } = string.Empty;
    public string DepartmentName { get; init; } = string.Empty;
    public Modules.Departments.Common.Enums.ServiceDeskStatus Status { get; init; }
    public string? AssignedAdminUserId { get; init; }
    public string AssignedAdminName { get; init; } = string.Empty;
}

public sealed record AdminOptionResponse
{
    public string Id { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
}

public sealed record DepartmentStatusOverviewResponse
{
    public IReadOnlyList<ServiceDeskSummaryResponse> Desks { get; init; } = [];
    public IReadOnlyList<AdminOptionResponse> AdminOptions { get; init; } = [];
    public int OpenDeskCount { get; init; }
    public int PausedDeskCount { get; init; }
}
