using System.ComponentModel.DataAnnotations;

namespace FTI.SQMS.Web.Infrastructures.Identity.Options;

internal sealed class AdminAccountCredential
{
    [Required(ErrorMessage = "AdminCredentials:Username wajib diisi.")]
    public string Username { get; init; } = string.Empty;

    [Required(ErrorMessage = "AdminCredentials:Email wajib diisi.")]
    [EmailAddress(ErrorMessage = "AdminCredentials:Email tidak valid.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "AdminCredentials:Password wajib diisi.")]
    public string Password { get; init; } = string.Empty;

    [Required(ErrorMessage = "AdminCredentials:PhoneNumber wajib diisi.")]
    public string PhoneNumber { get; init; } = string.Empty;

    [Required(ErrorMessage = "AdminCredentials:DepartmentCode wajib diisi.")]
    public string? DepartmentCode { get; init; }
}

internal sealed class VendorCredentialsOptions
{
    public const string SectionName = "VendorCredentials";

    [Required(ErrorMessage = "VendorCredentials:Username wajib diisi.")]
    public string Username { get; init; } = string.Empty;

    [Required(ErrorMessage = "VendorCredentials:Email wajib diisi.")]
    [EmailAddress(ErrorMessage = "VendorCredentials:Email tidak valid.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "VendorCredentials:Password wajib diisi.")]
    public string Password { get; init; } = string.Empty;

    [Required(ErrorMessage = "VendorCredentials:PhoneNumber wajib diisi.")]
    public string PhoneNumber { get; init; } = string.Empty;
}

internal sealed class AdminCredentialsOptions
{
    public const string SectionName = "AdminCredentials";

    [Required(ErrorMessage = "AdminCredentials:SuperAdmin wajib diisi.")]
    public AdminAccountCredential SuperAdmin { get; init; } = new();

    [Required(ErrorMessage = "AdminCredentials:Informatika wajib diisi.")]
    public AdminAccountCredential Informatika { get; init; } = new();

    [Required(ErrorMessage = "AdminCredentials:SistemInformasi wajib diisi.")]
    public AdminAccountCredential SistemInformasi { get; init; } = new();

    [Required(ErrorMessage = "AdminCredentials:TeknikKomputer wajib diisi.")]
    public AdminAccountCredential TeknikKomputer { get; init; } = new();

    public IReadOnlyList<(string Role, string? DepartmentCode, AdminAccountCredential Credential)> AllAccounts =>
    [
        (AppRoles.SuperAdmin, null, SuperAdmin),
        (AppRoles.Admin, "IF", Informatika),
        (AppRoles.Admin, "SI", SistemInformasi),
        (AppRoles.Admin, "TEKKOM", TeknikKomputer),
    ];
}
