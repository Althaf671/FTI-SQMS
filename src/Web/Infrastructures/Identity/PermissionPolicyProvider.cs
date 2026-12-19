

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace FTI.SQMS.Web.Infrastructures.Identity;

internal sealed class PermissionPolicyProvider : DefaultAuthorizationPolicyProvider
{
    public readonly IOptions<AuthorizationOptions> _options;

    public PermissionPolicyProvider(
        IOptions<AuthorizationOptions> options) : base(options)
    {
        _options = options;
    }

    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        AuthorizationPolicy? policy = await base.GetPolicyAsync(policyName);
        if (policy is not null)
            return policy;

        return new AuthorizationPolicyBuilder()
            .AddRequirements(new PermissionRequirement(policyName))
            .Build();
    }
}