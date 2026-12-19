

using FTI.SQMS.Web.Extensions;
using Microsoft.AspNetCore.Authorization;

namespace FTI.SQMS.Web.Infrastructures.Identity;

internal sealed class PermissionRequirement : IAuthorizationRequirement
{
    public string Permission { get; }

    public PermissionRequirement(string permission)
    {
        Permission = permission;
    }
}

internal sealed class PermissionHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        if (context.User.HasPermissions(requirement.Permission))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}