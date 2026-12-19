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

[EnableRateLimiting(RateLimitingPolicies.HighRateAuth)]
public class EnableAuthenticatorModel : DashboardPageModel
{
    private readonly IIdentityService _identityService;

    public sealed class InputModel
    {
        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Kode verifikasi wajib diisi.")]
        public string Code { get; set; } = string.Empty;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string SharedKey { get; set; } = string.Empty;
    public string AuthenticatorUri { get; set; } = string.Empty;

    [TempData]
    public string[]? RecoveryCodes { get; set; }

    public EnableAuthenticatorModel(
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
        await LoadSetupAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            await LoadSetupAsync();
            return Page();
        }

        var result = await _identityService.EnableAuthenticatorAsync(
            new EnableAuthenticatorRequest(Input.Code));
        if (result.IsFailure)
        {
            ModelState.AddModelError("Input.Code", result.Error.Description!);
            _toast.ToastError("Gagal", result.Error.Description!);
            await LoadSetupAsync();
            return Page();
        }

        _toast.ToastSuccess("MFA Aktif", "Aplikasi autentikator berhasil diverifikasi.");

        if (result.Value is { Length: > 0 } codes)
        {
            RecoveryCodes = codes;
            return RedirectToPage("./ShowRecoveryCodes");
        }

        return RedirectToPage("./TwoFactorAuthentication");
    }

    private async Task LoadSetupAsync()
    {
        var setup = await _identityService.GetAuthenticatorSetupAsync();
        if (setup.IsSuccess)
        {
            SharedKey = setup.Value!.SharedKey;
            AuthenticatorUri = setup.Value!.AuthenticatorUri;
        }
    }
}
