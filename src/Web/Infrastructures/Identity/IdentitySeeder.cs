using System.Security.Claims;
using FTI.SQMS.Web.Infrastructures.Identity.Options;
using Microsoft.AspNetCore.Identity;

namespace FTI.SQMS.Web.Infrastructures.Identity;

internal sealed class IdentitySeeder
{
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AdminCredentialsOptions _adminCredentials;
    private readonly VendorCredentialsOptions _vendorCredentials;
    private readonly ILogger<IdentitySeeder> _logger;

    public IdentitySeeder(
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        AdminCredentialsOptions adminCredentials,
        VendorCredentialsOptions vendorCredentials,
        ILogger<IdentitySeeder> logger)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _adminCredentials = adminCredentials;
        _vendorCredentials = vendorCredentials;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        await SeedRolesAsync();
        await SeedRolePermissionsAsync();
        await SeedAdminUsersAsync();
        await SeedVendorAccountAsync();
    }

    private async Task SeedRolesAsync()
    {
        foreach (var roleName in AppRoles.All)
        {
            if (await _roleManager.RoleExistsAsync(roleName))
                continue;

            var result = await _roleManager.CreateAsync(new IdentityRole(roleName));
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Gagal membuat role '{roleName}': {errors}");
            }

            _logger.LogInformation("Role '{RoleName}' berhasil dibuat.", roleName);
        }
    }

    private async Task SeedRolePermissionsAsync()
    {
        foreach (var (roleName, permissions) in AppRolePermissions.ByRole)
        {
            var role = await _roleManager.FindByNameAsync(roleName)
                ?? throw new InvalidOperationException($"Role '{roleName}' tidak ditemukan saat seeding permission.");

            var existingClaims = await _roleManager.GetClaimsAsync(role);
            var existingPermissions = existingClaims
                .Where(c => c.Type == AppPermissions.ClaimType)
                .Select(c => c.Value)
                .ToHashSet(StringComparer.Ordinal);

            foreach (var permission in permissions)
            {
                if (existingPermissions.Contains(permission))
                    continue;

                var result = await _roleManager.AddClaimAsync(role, new Claim(AppPermissions.ClaimType, permission));
                if (!result.Succeeded)
                {
                    var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                    throw new InvalidOperationException(
                        $"Gagal menambahkan permission '{permission}' ke role '{roleName}': {errors}");
                }
            }
        }
    }

    private async Task SeedVendorAccountAsync()
    {
        var user = await _userManager.FindByEmailAsync(_vendorCredentials.Email)
            ?? await _userManager.FindByNameAsync(_vendorCredentials.Username);

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = _vendorCredentials.Username,
                Email = _vendorCredentials.Email,
                EmailConfirmed = true,
                PhoneNumber = _vendorCredentials.PhoneNumber,
                PhoneNumberConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(user, _vendorCredentials.Password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException(
                    $"Gagal membuat akun vendor '{_vendorCredentials.Username}' ({AppRoles.Vendor}): {errors}");
            }

            _logger.LogInformation("Akun vendor '{Username}' berhasil dibuat.", _vendorCredentials.Username);
        }

        if (!await _userManager.IsInRoleAsync(user, AppRoles.Vendor))
        {
            var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.Vendor);
            if (!roleResult.Succeeded)
            {
                var errors = string.Join("; ", roleResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException(
                    $"Gagal menetapkan role '{AppRoles.Vendor}' ke akun '{_vendorCredentials.Username}': {errors}");
            }
        }
    }

    private async Task SeedAdminUsersAsync()
    {
        foreach (var (roleName, departmentCode, credential) in _adminCredentials.AllAccounts)
        {
            var user = await _userManager.FindByEmailAsync(credential.Email)
                ?? await _userManager.FindByNameAsync(credential.Username);

            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = credential.Username,
                    Email = credential.Email,
                    EmailConfirmed = true,
                    PhoneNumber = credential.PhoneNumber,
                    PhoneNumberConfirmed = true,
                };

                var createResult = await _userManager.CreateAsync(user, credential.Password);
                if (!createResult.Succeeded)
                {
                    var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException(
                        $"Gagal membuat akun admin '{credential.Username}' ({roleName}): {errors}");
                }

                _logger.LogInformation("Akun admin '{Username}' ({RoleName}) berhasil dibuat.", credential.Username, roleName);
            }

            if (!await _userManager.IsInRoleAsync(user, roleName))
            {
                var roleResult = await _userManager.AddToRoleAsync(user, roleName);
                if (!roleResult.Succeeded)
                {
                    var errors = string.Join("; ", roleResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException(
                        $"Gagal menetapkan role '{roleName}' ke akun '{credential.Username}': {errors}");
                }
            }

            if (!string.IsNullOrWhiteSpace(departmentCode))
            {
                var existingClaims = await _userManager.GetClaimsAsync(user);
                var hasDepartmentClaim = existingClaims.Any(c =>
                    c.Type == AppPermissions.DepartmentClaimType &&
                    string.Equals(c.Value, departmentCode, StringComparison.Ordinal));

                if (!hasDepartmentClaim)
                {
                    var claimResult = await _userManager.AddClaimAsync(
                        user,
                        new Claim(AppPermissions.DepartmentClaimType, departmentCode));

                    if (!claimResult.Succeeded)
                    {
                        var errors = string.Join("; ", claimResult.Errors.Select(e => e.Description));
                        throw new InvalidOperationException(
                            $"Gagal menambahkan claim '{AppPermissions.DepartmentClaimType}={departmentCode}' ke akun '{credential.Username}': {errors}");
                    }
                }
            }
        }
    }
}
