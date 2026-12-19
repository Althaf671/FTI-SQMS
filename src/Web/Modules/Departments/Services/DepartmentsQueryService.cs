using FTI.SQMS.Web.Infrastructures.Identity;
using FTI.SQMS.Web.Modules.Departments.Common.Enums;
using FTI.SQMS.Web.Modules.Departments.Interfaces;
using FTI.SQMS.Web.SharedKernel.Abstractions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.Modules.Departments.Models;
using Microsoft.EntityFrameworkCore;

namespace FTI.SQMS.Web.Modules.Departments.Services;

internal sealed class DepartmentsQueryService : IDepartmentsQueryService
{
    private readonly IApplicationDbContext _dbContext;

    public DepartmentsQueryService(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<DepartmentStatusOverviewResponse>> GetStatusOverviewAsync(
        string departmentFilter,
        CancellationToken cancellationToken)
    {
        var departments = await _dbContext.Departments
            .AsNoTracking()
            .ToDictionaryAsync(d => d.Id, cancellationToken);

        var desksQuery = _dbContext.ServiceDesks.AsNoTracking().AsQueryable();

        if (!string.Equals(departmentFilter, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var deptId = departments.Values
                .FirstOrDefault(d => string.Equals(d.Code, departmentFilter, StringComparison.OrdinalIgnoreCase))
                ?.Id;

            if (deptId is not null)
                desksQuery = desksQuery.Where(d => d.DepartmentId == deptId);
        }

        var rawDesks = await desksQuery.OrderBy(d => d.Code).ToListAsync(cancellationToken);

        var adminRoleId = await _dbContext.Roles
            .AsNoTracking()
            .Where(r => r.Name == AppRoles.Admin)
            .Select(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var adminUsers = adminRoleId is not null
            ? await (from ur in _dbContext.UserRoles.AsNoTracking()
                     join u in _dbContext.ApplicationUsers.AsNoTracking() on ur.UserId equals u.Id
                     where ur.RoleId == adminRoleId
                     select new { u.Id, u.UserName, u.Email })
                .ToListAsync(cancellationToken)
            : [];

        var adminMap = adminUsers.ToDictionary(u => u.Id, u => u.UserName ?? u.Email ?? u.Id);
        var adminOptions = adminUsers
            .OrderBy(u => u.UserName)
            .Select(u => new AdminOptionResponse
            {
                Id = u.Id,
                Label = u.UserName ?? u.Email ?? u.Id
            })
            .ToList();

        var desks = rawDesks.Select(d =>
        {
            departments.TryGetValue(d.DepartmentId, out var dept);
            var adminName = d.AssignedAdminUserId is not null && adminMap.TryGetValue(d.AssignedAdminUserId, out var name)
                ? name
                : "Belum ditugaskan";

            return new ServiceDeskSummaryResponse
            {
                Id = d.Id,
                Code = d.Code,
                Name = d.Name,
                DepartmentId = d.DepartmentId,
                DepartmentCode = dept?.Code ?? "-",
                DepartmentName = dept?.Name ?? "-",
                Status = d.DeskStatus,
                AssignedAdminUserId = d.AssignedAdminUserId,
                AssignedAdminName = adminName
            };
        }).ToList();

        return Result<DepartmentStatusOverviewResponse>.Success(new DepartmentStatusOverviewResponse
        {
            Desks = desks,
            AdminOptions = adminOptions,
            OpenDeskCount = desks.Count(d => d.Status == ServiceDeskStatus.Open),
            PausedDeskCount = desks.Count(d => d.Status == ServiceDeskStatus.Paused)
        });
    }
}
