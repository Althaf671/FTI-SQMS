using AspNetCoreHero.ToastNotification.Abstractions;
using FTI.SQMS.Web.Extensions;
using FTI.SQMS.Web.Infrastructures.Identity;
using FTI.SQMS.Web.Infrastructures.RateLimiting;
using FTI.SQMS.Web.SharedKernel.Errors;
using FTI.SQMS.Web.SharedKernel.Extensions;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using FTI.SQMS.Web.SharedKernel.Models.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace FTI.SQMS.Web.Pages.Identity;

[AllowAnonymous]
[EnableRateLimiting(RateLimitingPolicies.HighRateAuth)]
public class LoginModel : PageModel
{
    private readonly IIdentityService _identityService;
    private readonly INotyfService _toast;

    public LoginModel(
        IIdentityService identityService,
        INotyfService toast)
    {
        _identityService = identityService;
        _toast = toast;
    }

    [BindProperty]
    public LoginRequest Input { get; set; } = new();

    [BindProperty]
    public VendorLoginRequest VendorInput { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public IActionResult OnGet(
        string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return LocalRedirect(SafeReturnUrl(returnUrl));

        ReturnUrl = !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? returnUrl
            : null;

        return Page();
    }

    public async Task<IActionResult> OnPostLoginAsync(
        string? returnUrl = null)
    {
        ReturnUrl = !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? returnUrl
            : null;

        foreach (var key in ModelState.Keys.Where(k => !k.StartsWith(nameof(Input))).ToList())
            ModelState.Remove(key);

        if (!ModelState.IsValid)
        {
            _toast.ToastError("Gagal Masuk", "Periksa kembali email dan kata sandi Anda.");
            return Page();
        }

        var result = await _identityService.LoginAsync(new LoginRequest
        {
            Email = Input.Email.Trim(),
            Password = Input.Password
        });

        if (result.IsFailure)
        {
            if (result.Error == AuthenticationErrors.RequiresTwoFactor)
            {
                return RedirectToPage("./LoginWith2fa", new
                {
                    ReturnUrl,
                    RememberMe = false
                });
            }

            _toast.ToastError("Gagal Masuk", result.Error.Description!);
            return Page();
        }

        _toast.ToastInfo("Berhasil Masuk", result.Value!);

        if (!string.IsNullOrWhiteSpace(ReturnUrl))
            return LocalRedirect(ReturnUrl);

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostVendorLoginAsync()
    {
        foreach (var key in ModelState.Keys.Where(k => !k.StartsWith(nameof(VendorInput))).ToList())
            ModelState.Remove(key);

        if (!ModelState.IsValid)
        {
            _toast.ToastError("Gagal Masuk", "Periksa kembali email dan kata sandi vendor.");
            return Page();
        }

        var result = await _identityService.VendorLoginAsync(new VendorLoginRequest
        {
            Email = VendorInput.Email.Trim(),
            Password = VendorInput.Password
        });

        if (result.IsFailure)
        {
            if (result.Error == AuthenticationErrors.RequiresTwoFactor)
            {
                return RedirectToPage("./LoginWith2fa", new
                {
                    ReturnUrl = "/vendor-console",
                    RememberMe = false
                });
            }

            _toast.ToastError("Gagal Masuk", result.Error.Description!);
            return Page();
        }

        _toast.ToastInfo("Berhasil Masuk", result.Value!);
        return LocalRedirect("/vendor-console");
    }

    private string SafeReturnUrl(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? returnUrl
            : GetDefaultRedirectByRole();

    private string GetDefaultRedirectByRole()
    {
        if (HttpContext.User.IsInRole(AppRoles.Vendor))
            return "/vendor-console";

        if (HttpContext.User.IsAdmin())
            return "/dashboard";

        return "/";
    }
}