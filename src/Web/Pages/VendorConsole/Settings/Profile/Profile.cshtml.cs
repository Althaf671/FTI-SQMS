using FTI.SQMS.Web.Pages;


using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.Infrastructures.RateLimiting;
using FTI.SQMS.Web.SharedKernel.Extensions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.SharedKernel.Models.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FTI.SQMS.Web.Pages.VendorConsole.Settings.Profile;

[EnableRateLimiting(RateLimitingPolicies.LowRateResource)]
public class ProfileModel : DashboardPageModel
{
    private readonly IIdentityService _identityService;

    public GetMyAccountResponse MyAccountInfo { get; set; } = new();

    public ProfileModel(
        IUserContext userContext,
        INotyfService notyfService,
        IAuthorizationService authorizationService,
        IIdentityService identityService)
        : base(userContext, notyfService, authorizationService)
    {
        _identityService = identityService;
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var result = await _identityService.GetMyAccountAsync();
        if (result.IsFailure)
        {
            _toast.ToastError("Gagal", result.Error.Description!);
            return Redirect("/vendor-console/settings");
        }

        MyAccountInfo = result.Value!;
        return Page();
    }
}
