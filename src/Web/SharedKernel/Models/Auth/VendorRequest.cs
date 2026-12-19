using System.ComponentModel.DataAnnotations;

namespace FTI.SQMS.Web.SharedKernel.Models.Auth;

public sealed record VendorLoginRequest
{
    [Required(ErrorMessage = "Email wajib diisi.")]
    [EmailAddress(ErrorMessage = "Format email tidak valid.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Kata sandi wajib diisi.")]
    public string Password { get; set; } = string.Empty;

    public string? Code { get; set; }
}