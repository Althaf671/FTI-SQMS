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
public class ChangePasswordModel : DashboardPageModel
{
    private readonly IIdentityService _identityService;

    public sealed class InputModel
    {
        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Kata sandi saat ini wajib diisi.")]
        public string OldPassword { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Kata sandi baru wajib diisi.")]
        public string NewPassword { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Konfirmasi kata sandi wajib diisi.")]
        [System.ComponentModel.DataAnnotations.Compare(nameof(NewPassword), ErrorMessage = "Konfirmasi kata sandi tidak cocok.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public ChangePasswordModel(
        IUserContext userContext,
        INotyfService notyfService,
        IAuthorizationService authorizationService,
        IIdentityService identityService)
        : base(userContext, notyfService, authorizationService)
    {
        _identityService = identityService;
    }

    public IActionResult OnGet() => Page();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var result = await _identityService.ChangePasswordAsync(
            new ChangePasswordRequest(Input.OldPassword, Input.NewPassword));
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error.Description!);
            _toast.ToastError("Gagal", result.Error.Description!);
            return Page();
        }

        _toast.ToastSuccess("Berhasil", "Kata sandi Anda telah diperbarui.");
        return RedirectToPage("./Index");
    }
}
