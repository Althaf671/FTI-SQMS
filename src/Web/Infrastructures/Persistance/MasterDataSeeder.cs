using FTI.SQMS.Web.Infrastructures.Identity.Options;
using FTI.SQMS.Web.Modules.Departments.Domain;
using FTI.SQMS.Web.Modules.Devices.Domain;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FTI.SQMS.Web.Infrastructures.Persistance;

internal sealed class MasterDataSeeder
{
    private readonly IApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AdminCredentialsOptions _adminCredentials;
    private readonly ILogger<MasterDataSeeder> _logger;

    public MasterDataSeeder(
        IApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        AdminCredentialsOptions adminCredentials,
        ILogger<MasterDataSeeder> logger)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _adminCredentials = adminCredentials;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var departments = await SeedDepartmentsAsync(cancellationToken);
        await SeedServiceDesksAsync(departments, cancellationToken);
        await SeedKioskDevicesAsync(cancellationToken);
    }

    private async Task<Dictionary<string, Department>> SeedDepartmentsAsync(CancellationToken cancellationToken)
    {
        var seeds = new (string Code, string Name, string Prefix)[]
        {
            ("IF", "Informatika", "IF"),
            ("SI", "Sistem Informasi", "SI"),
            ("TEKKOM", "Teknik Komputer", "TEKKOM")
        };

        var existing = await _dbContext.Departments
            .ToDictionaryAsync(d => d.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var added = false;
        foreach (var (code, name, prefix) in seeds)
        {
            if (existing.ContainsKey(code))
                continue;

            var result = Department.Create(name: name, code: code, ticketPrefix: prefix);
            if (result.IsFailure)
                throw new InvalidOperationException($"Gagal membuat department '{code}': {result.Error.Description}");

            _dbContext.Departments.Add(result.Value!);
            existing[code] = result.Value!;
            added = true;
            _logger.LogInformation("Department '{Code}' ({Name}) berhasil di-seed.", code, name);
        }

        if (added)
            await _dbContext.SaveChangesAsync(cancellationToken);

        return existing;
    }

    private async Task SeedServiceDesksAsync(
        Dictionary<string, Department> departments,
        CancellationToken cancellationToken)
    {
        var seeds = new (string DeptCode, string DeskCode, string DeskName, string AdminEmail)[]
        {
            ("IF", "LOKET-IF", "Loket Informatika", _adminCredentials.Informatika.Email),
            ("SI", "LOKET-SI", "Loket Sistem Informasi", _adminCredentials.SistemInformasi.Email),
            ("TEKKOM", "LOKET-TEKKOM", "Loket Teknik Komputer", _adminCredentials.TeknikKomputer.Email)
        };

        var existingCodes = await _dbContext.ServiceDesks
            .Select(d => d.Code)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, cancellationToken);

        var added = false;
        foreach (var (deptCode, deskCode, deskName, adminEmail) in seeds)
        {
            if (existingCodes.Contains(deskCode) || !departments.TryGetValue(deptCode, out var department))
                continue;

            var adminUser = !string.IsNullOrWhiteSpace(adminEmail)
                ? await _userManager.FindByEmailAsync(adminEmail)
                : null;

            var result = ServiceDesk.Create(
                code: deskCode,
                name: deskName,
                assignedAdminUserId: adminUser?.Id,
                departmentId: department.Id);

            if (result.IsFailure)
                throw new InvalidOperationException($"Gagal membuat service desk '{deskCode}': {result.Error.Description}");

            _dbContext.ServiceDesks.Add(result.Value!);
            added = true;
            _logger.LogInformation("ServiceDesk '{Code}' berhasil di-seed.", deskCode);
        }

        if (added)
            await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedKioskDevicesAsync(CancellationToken cancellationToken)
    {
        const string deviceCode = "KIOSK-FTI";

        var exists = await _dbContext.KioskDevices
            .AnyAsync(d => d.DeviceCode == deviceCode, cancellationToken);

        if (exists)
            return;

        var result = KioskDevice.Create(
            deviceCode: deviceCode,
            name: "Kiosk Ruang Tunggu FTI",
            location: "Lantai 1 Ruang Administrasi FTI",
            isSimulated: true);

        if (result.IsFailure)
            throw new InvalidOperationException($"Gagal membuat kiosk device '{deviceCode}': {result.Error.Description}");

        _dbContext.KioskDevices.Add(result.Value!);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("KioskDevice '{DeviceCode}' berhasil di-seed.", deviceCode);
    }
}
