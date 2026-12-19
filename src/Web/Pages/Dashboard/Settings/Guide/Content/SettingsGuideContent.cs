namespace FTI.SQMS.Web.Pages.Dashboard.Settings.Guide.Content;

public static class SettingsGuideContent
{
    public const string SettingsOverviewHtml = """
        <p>Halaman <strong>Pengaturan</strong> (<code>/dashboard/settings</code>) mengumpulkan seluruh konfigurasi akun, keamanan, jejak audit, dan informasi aplikasi FTI-SQMS.</p>

        <h5>Menu yang Tersedia</h5>
        <ul>
            <li><strong>Profil Saya:</strong> melihat dan memperbarui identitas akun yang tampil pada header dashboard.</li>
            <li><strong>Login &amp; Keamanan:</strong> mengganti kata sandi, memantau daftar sesi login aktif, serta mengaktifkan verifikasi dua langkah (2FA).</li>
            <li><strong>Log Aktivitas (Khusus SuperAdmin):</strong> menelusuri riwayat aksi penting yang dilakukan pengguna di dashboard untuk keperluan audit.</li>
            <li><strong>Panduan &amp; Troubleshooting:</strong> pusat dokumentasi operasional dan solusi kendala teknis yang sedang Anda baca saat ini.</li>
            <li><strong>Tentang Aplikasi:</strong> menampilkan nama aplikasi, jenis sistem, dan versi rilis FTI-SQMS yang sedang berjalan.</li>
        </ul>
        """;

    public static IReadOnlyList<GuideTopic> Topics { get; } =
    [
        new("pengaturan-umum", "Pengaturan", "Mengenal Menu Pengaturan", "Fungsi Profil Saya, Login & Keamanan, Log Aktivitas, dan Tentang Aplikasi.", "ph-gear", SettingsOverviewHtml)
    ];
}
