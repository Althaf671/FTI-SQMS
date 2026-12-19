

using Microsoft.AspNetCore.Identity;

internal sealed class ApplicationUser : IdentityUser
{
    public string? PreferredCulture { get; set; }
}