namespace FTI.SQMS.Web.Pages.Dashboard.Settings.Guide.Content;

public static class GeneralGuideContent
{
    public const string OverviewFeaturesHtml = """
        <p>Selamat datang di <strong>FTI-SQMS</strong> (Smart Queue Management System) Fakultas Teknologi Informasi Universitas Andalas. Sistem ini mengelola antrean layanan kemahasiswaan secara real-time untuk tiga program studi: Sistem Informasi (<code>SI</code>), Informatika (<code>IF</code>), dan Teknik Komputer (<code>TEKKOM</code>).</p>

        <h5>Daftar Lengkap Fitur FTI-SQMS</h5>
        <ul>
            <li><strong>Dashboard Dekanat (Khusus SuperAdmin):</strong> ringkasan operasional lintas 3 program studi, perbandingan volume antrean harian, dan kartu AI Operational Insight.</li>
            <li><strong>Konsol Loket:</strong> ruang kerja utama admin prodi untuk membuka, mengistirahatkan, atau menutup loket serta memanggil, melayani, menyelesaikan, recall, dan melewati antrean secara real-time tanpa reload halaman.</li>
            <li><strong>Daftar Antrean:</strong> tabel seluruh tiket hari ini lengkap dengan filter status, pencarian, penanda kanal (Kiosk IoT atau Walk-In), serta tombol penerbitan tiket Walk-In manual.</li>
            <li><strong>Status Loket &amp; Perangkat IoT:</strong> pemantauan status operasional seluruh loket, penugasan admin bertugas, dan status koneksi perangkat Kiosk ESP32 (Online/Offline serta waktu heartbeat terakhir via MQTT).</li>
            <li><strong>Laporan &amp; Rekap:</strong> statistik jumlah pengunjung, rata-rata durasi layanan, jam tersibuk (peak hour), grafik ECharts, rekap harian, serta ekspor dokumen CSV dan PDF A4.</li>
            <li><strong>Pratinjau &amp; Layar TV Ruang Tunggu:</strong> tampilan 3 kolom real-time di <code>/display</code> dilengkapi bunyi ding-dong, panggilan suara Bahasa Indonesia, dan efek kedip biru 500ms.</li>
            <li><strong>Pelacakan Personal Mahasiswa:</strong> halaman beranda <code>/</code> tempat mahasiswa memasukkan nomor tiketnya agar HP otomatis bergetar, berbunyi "Giliran Anda", menjaga layar tetap menyala, dan membersihkan sesi otomatis setelah selesai dilayani.</li>
            <li><strong>Integrasi Kiosk IoT (ESP32):</strong> jalur ganda menggunakan REST API untuk pencetakan tiket cepat dan MQTT (Eclipse Mosquitto) untuk heartbeat serta deteksi offline otomatis (LWT).</li>
            <li><strong>Pengaturan &amp; Keamanan Akun:</strong> manajemen profil, ganti kata sandi, verifikasi dua langkah (2FA), log aktivitas (SuperAdmin), dan pusat panduan ini.</li>
        </ul>

        <h5>Navigasi Cepat di Dashboard</h5>
        <ul>
            <li><strong>Sidebar kiri:</strong> menampilkan menu sesuai hak akses peran Anda (Admin Prodi atau SuperAdmin Dekanat).</li>
            <li><strong>Breadcrumb di bagian atas:</strong> menunjukkan posisi halaman aktif dan dapat diklik untuk kembali ke level sebelumnya.</li>
            <li><strong>Pencarian cepat (ikon kaca pembesar):</strong> cari dan lompat ke halaman tertentu tanpa menelusuri menu satu per satu.</li>
        </ul>
        """;

    public const string AccountSecurityHtml = """
        <p>Akun dashboard memiliki akses langsung terhadap operasional loket dan data laporan kemahasiswaan. Pastikan keamanan akun selalu terjaga, terutama saat digunakan pada komputer loket bersama.</p>

        <h5>Kapan Sebaiknya Mengganti Kata Sandi</h5>
        <ul>
            <li>Saat pertama kali menerima akun dari pengelola sistem FTI.</li>
            <li>Jika pernah login pada perangkat bersama atau mencurigai akses tidak sah.</li>
        </ul>

        <h5>Cara Mengganti Kata Sandi</h5>
        <ol>
            <li>Buka menu <strong>Pengaturan</strong> di sidebar kiri, lalu pilih <strong>Login &amp; Keamanan</strong>.</li>
            <li>Klik <strong>Ubah kata sandi</strong>, masukkan kata sandi lama dan kata sandi baru (kombinasi huruf besar, huruf kecil, angka, dan simbol).</li>
            <li>Simpan perubahan. Sesi kerja Anda tetap aktif tanpa perlu login ulang.</li>
        </ol>

        <h5>Verifikasi Dua Langkah (2FA)</h5>
        <p>Aktifkan 2FA di menu <strong>Login &amp; Keamanan</strong> menggunakan aplikasi authenticator (seperti Google Authenticator) untuk perlindungan tambahan saat login. Simpan kode cadangan di tempat aman sebagai backup jika perangkat ponsel tidak tersedia.</p>
        """;

    public static IReadOnlyList<GuideTopic> Topics { get; } =
    [
        new("umum-ringkasan", "Panduan Umum", "Ringkasan & Daftar Fitur", "Gambaran lengkap seluruh fitur FTI-SQMS dan cara navigasi dashboard.", "ph-compass", OverviewFeaturesHtml),
        new("umum-keamanan", "Panduan Umum", "Menjaga Keamanan Akun", "Panduan ganti kata sandi dan aktivasi verifikasi dua langkah (2FA).", "ph-shield-check", AccountSecurityHtml)
    ];
}
