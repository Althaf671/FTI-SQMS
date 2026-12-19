using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace FTI.SQMS.Web.Infrastructures.FeatureFlags;

internal sealed class FeatureFlagService : IFeatureFlagService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IMemoryCache _cache;

    private const string CacheKey = "ff:all";
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    private static readonly (string Key, string DisplayName, string Description, string Category, bool DefaultEnabled)[] DefaultFlags =
    [
        ("Inquiries", "Daftar Pesanan (Inquiries)", "Manajemen pesanan masuk, konfirmasi, dan alur transaksi pelanggan.", "Modul CRM", true),
        ("Invoices", "Tagihan & Pembayaran (Invoices)", "Pembuatan invoice PDF, verifikasi bukti bayar, dan riwayat tagihan.", "Modul CRM", true),
        ("BookingSchedule", "Jadwal Sesi (Booking)", "Kalender jadwal sesi pemotretan studio dan manajemen slot.", "Modul CRM", true),
        ("Ticketing", "Tiket Bantuan (Ticketing)", "Sistem tiket kendala pelanggan, workflow 4 tahap, dan arsip percakapan.", "Modul CRM", true),
        ("StudioServices", "Layanan & Paket Studio", "Katalog layanan fotografi, paket harga, dan add-on studio.", "Modul CMS", true),
        ("BlogPortfolios", "Portfolio & Galeri", "Manajemen kategori dan item portfolio karya studio.", "Modul CMS", true),
        ("AuditLog", "Log Aktivitas (Audit Log)", "Pencatatan riwayat perubahan data dan aktivitas pengguna di dashboard.", "Sistem", true)
    ];

    public FeatureFlagService(
        IApplicationDbContext dbContext,
        IMemoryCache cache)
    {
        _dbContext = dbContext;
        _cache = cache;
    }

    public async Task<bool> IsEnabledAsync(
        string key,
        CancellationToken cancellationToken)
    {
        var map = await GetFlagMapAsync(cancellationToken);
        return !map.TryGetValue(key, out var enabled) || enabled;
    }

    public async Task SeedDefaultAsync(
        CancellationToken cancellationToken)
    {
        var existingKeys = await _dbContext.FeatureFlags
            .AsNoTracking()
            .Select(x => x.Key)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, cancellationToken);

        var added = false;

        foreach (var item in DefaultFlags)
        {
            if (existingKeys.Contains(item.Key))
                continue;

            _dbContext.FeatureFlags.Add(FeatureFlag.Create(
                item.Key,
                item.DisplayName,
                item.Description,
                item.Category,
                item.DefaultEnabled));

            added = true;
        }

        if (added)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            _cache.Remove(CacheKey);
        }
    }

    public async Task<bool> SetEnabledAsync(
        string key,
        bool isEnabled,
        string? updatedBy,
        CancellationToken cancellationToken)
    {
        var flag = await _dbContext.FeatureFlags.FirstOrDefaultAsync(x =>
            x.Key == key,
            cancellationToken);
        if (flag is null)
            return false;

        flag.SetEnabledBool(isEnabled, updatedBy);

        await _dbContext.SaveChangesAsync(cancellationToken);

        _cache.Remove(CacheKey);

        return true;
    }

    public async Task<IReadOnlyList<FeatureFlag>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        return await _dbContext.FeatureFlags
            .AsNoTracking()
            .OrderBy(x => x.Category)
            .ThenBy(x => x.DisplayName)
            .ToListAsync(cancellationToken);
    }

    private async Task<Dictionary<string, bool>> GetFlagMapAsync(
        CancellationToken cancellationToken)
    {
        if (_cache.TryGetValue(
            CacheKey,
            out Dictionary<string, bool>? cached) && cached is not null)
            return cached;

        var flags = await _dbContext.FeatureFlags
            .AsNoTracking()
            .ToDictionaryAsync(x =>
                x.Key, x => x.IsEnabled,
                StringComparer.OrdinalIgnoreCase, cancellationToken);

        _cache.Set(CacheKey, flags, CacheTtl);

        return flags;
    }
}