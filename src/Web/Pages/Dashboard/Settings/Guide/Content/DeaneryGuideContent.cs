namespace FTI.SQMS.Web.Pages.Dashboard.Settings.Guide.Content;

public static class DeaneryGuideContent
{
    public const string DeaneryDashboardHtml = """
        <p><strong>Dashboard Dekanat FTI</strong> (<code>/dashboard</code>) dirancang khusus untuk peran <strong>SuperAdmin (Dekanat)</strong> guna memantau kinerja layanan kemahasiswaan lintas seluruh program studi dalam satu layar.</p>

        <h5>Ringkasan Eksekutif Lintas Prodi</h5>
        <ul>
            <li><strong>Kartu Metrik Fakultas:</strong> merangkum total antrean hari ini, jumlah mahasiswa yang sedang menunggu, rasio loket aktif (dari 3 loket), dan rata-rata durasi layanan fakultas beserta jam tersibuk.</li>
            <li><strong>Kartu per Program Studi:</strong> menampilkan status buka/tutup, nomor yang sedang dilayani, jumlah menunggu, selesai, dan estimasi tunggu untuk <code>SI</code>, <code>IF</code>, dan <code>TEKKOM</code>, lengkap dengan pintasan langsung ke masing-masing Konsol Loket.</li>
        </ul>

        <h5>Grafik Perbandingan &amp; AI Operational Insight</h5>
        <ul>
            <li><strong>Perbandingan Volume Antrean:</strong> grafik batang ECharts membandingkan tiket selesai dan menunggu antar program studi hari ini.</li>
            <li><strong>AI Operational Insight:</strong> menyajikan ringkasan beban tertinggi saat ini, proyeksi lonjakan antrean, serta rekomendasi efisiensi operasional bagi pimpinan fakultas.</li>
        </ul>

        <h5>Akses Multi-Prodi di Seluruh Menu</h5>
        <ul>
            <li>Sebagai SuperAdmin, Anda memiliki dropdown pemilih program studi pada halaman <strong>Konsol Loket</strong>, <strong>Daftar Antrean</strong>, <strong>Status Loket</strong>, dan <strong>Laporan &amp; Rekap</strong>.</li>
            <li>Pilihan prodi disimpan terpisah per halaman menggunakan cookie, sehingga berpindah halaman tidak saling menimpa konteks prodi yang sedang Anda pantau.</li>
            <li>Anda juga memiliki akses khusus ke menu <strong>Log Aktivitas</strong> di Pengaturan untuk memantau jejak audit seluruh aktivitas sistem.</li>
        </ul>
        """;

    public static IReadOnlyList<GuideTopic> Topics { get; } =
    [
        new("dekanat-dashboard", "Dekanat (SuperAdmin)", "Dashboard Dekanat FTI", "Pemantauan lintas 3 prodi, AI Insight, dan akses multi-prodi SuperAdmin.", "ph-buildings", DeaneryDashboardHtml)
    ];
}
