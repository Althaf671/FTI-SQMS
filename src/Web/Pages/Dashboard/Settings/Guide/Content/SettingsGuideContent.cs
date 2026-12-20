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

    public const string MachineLearningGuideHtml = """
        <p>Halaman <strong>Prediksi Machine Learning</strong> (<code>/dashboard/settings/machine-learning</code>) membantu Anda memahami bagaimana sistem memperkirakan waktu tunggu mahasiswa secara otomatis tanpa perlu menghitung manual.</p>

        <h5>Analogi Sederhana: Seperti Petugas Loket Senior</h5>
        <p>Bayangkan seorang petugas loket yang sudah berpengalaman. Ketika melihat 5 mahasiswa mengantre di Loket Informatika pada hari Senin jam 10 pagi, petugas tersebut langsung bisa memperkirakan: <em>"Oh, jam segini biasanya ramai, kira-kira butuh 15 menit."</em></p>
        <p>Sistem <strong>Machine Learning (Random Forest)</strong> di FTI-SQMS bekerja dengan cara yang persis sama: ia membaca catatan riwayat layanan sebelumnya (jam berapa, hari apa, prodi mana, berapa orang di depan) untuk menebak waktu tunggu mahasiswa baru secara lebih cerdas.</p>

        <h5>Contoh Skenario Kerja Dua Tahap</h5>
        <ol>
            <li><strong>Tahap 1 - Mode Awal (Cold-Start, di bawah 20 tiket selesai):</strong> pada hari pertama sistem dipakai, belum ada cukup riwayat. Maka sistem memakai estimasi standar (default 5 menit per antrean, atau rata-rata durasi singkat dari tiket yang sudah selesai).</li>
            <li><strong>Tahap 2 - Prediksi Aktif (minimal 20 tiket selesai):</strong> begitu jumlah tiket yang benar-benar selesai dilayani mencapai 20 atau lebih (bisa terus bertambah hingga ratusan tiket), sistem otomatis melatih model Machine Learning setiap 5 menit. Misalnya, jika di pagi hari layanan cepat (2 menit/orang) tetapi menjelang siang lebih lama (6 menit/orang), sistem otomatis menyesuaikan estimasi waktu tunggu di LCD Kiosk dan Layar TV.</li>
        </ol>

        <h5>Cara Membaca Angka MAE &amp; RMSE</h5>
        <ul>
            <li><strong>MAE (Rata-rata Selisih):</strong> misalnya MAE bernilai <code>2,00 menit</code>, artinya rata-rata tebakan sistem hanya meleset sekitar 2 menit dari waktu tunggu asli mahasiswa. Semakin kecil angkanya, semakin akurat.</li>
            <li><strong>RMSE (Konsistensi):</strong> menunjukkan apakah ada tebakan yang meleset jauh karena kasus ekstrem (misalnya ada 1 tiket yang dibiarkan terlalu lama tidak dipanggil). Semakin dekat nilai RMSE dengan MAE, semakin stabil performa prediksinya.</li>
        </ul>
        """;

    public static IReadOnlyList<GuideTopic> Topics { get; } =
    [
        new("pengaturan-umum", "Pengaturan", "Mengenal Menu Pengaturan", "Fungsi Profil Saya, Login & Keamanan, Log Aktivitas, dan Tentang Aplikasi.", "ph-gear", SettingsOverviewHtml),
        new("pengaturan-ml", "Pengaturan", "Prediksi Machine Learning", "Analogi sederhana, contoh skenario Cold-Start ke Aktif, dan arti MAE/RMSE.", "ph-brain", MachineLearningGuideHtml)
    ];
}
