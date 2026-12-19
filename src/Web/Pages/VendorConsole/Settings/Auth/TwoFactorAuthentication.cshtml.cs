using FTI.SQMS.Web.Pages;


using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.Infrastructures.RateLimiting;
using FTI.SQMS.Web.SharedKernel.Extensions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.SharedKernel.Models.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FTI.SQMS.Web.Pages.VendorConsole.Settings.Auth;

[EnableRateLimiting(RateLimitingPolicies.LowRateResource)]
public class TwoFactorAuthenticationModel : DashboardPageModel
{
    private readonly IIdentityService _identityService;

    public TwoFactorStatusResponse Status { get; set; } = new(false, false, 0);

    public TwoFactorAuthenticationModel(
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
        var result = await _identityService.GetTwoFactorStatusAsync();
        if (result.IsFailure)
        {
            _toast.ToastError("Gagal", result.Error.Description!);
            return RedirectToPage("./Index");
        }

        Status = result.Value!;
        return Page();
    }
}
