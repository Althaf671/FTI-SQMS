namespace FTI.SQMS.Web.Pages.Dashboard.Settings.Guide.Content;

public static class TroubleshootingGuideContent
{
    public const string DisplayAudioHtml = """
        <p class="mb-3">Halaman layar TV (<code>/display</code>) menggunakan koneksi real-time SignalR dan audio browser untuk memutar bunyi ding-dong serta panggilan suara Bahasa Indonesia. Jika suara atau tampilan bermasalah, ikuti langkah berikut.</p>

        <h5 class="fw-medium mt-4 mb-2">1. Suara Panggilan Tidak Keluar di Layar TV</h5>
        <p class="mb-2">Browser modern (Safari, Chrome, Brave, Edge) secara bawaan memblokir pemutaran audio otomatis sampai pengguna memberi izin pada situs.</p>
        <ul class="mb-3">
            <li class="mb-1"><strong>Langkah cepat:</strong> klik 1 kali di area mana saja pada halaman <code>/display</code> setelah halaman dimuat.</li>
            <li class="mb-1"><strong>Safari (macOS):</strong> buka menu Safari &gt; Settings for [alamat situs] &gt; Auto-Play, ubah menjadi Allow All Auto-Play, lalu muat ulang halaman.</li>
            <li class="mb-1"><strong>Chrome / Brave / Edge:</strong> klik ikon info di sebelah kiri address bar &gt; Site Settings &gt; ubah Sound menjadi Allow.</li>
            <li><strong>Pratinjau di Dashboard:</strong> halaman <code>/dashboard/display</code> dibisukan otomatis agar suara tidak bertumpuk. Suara hanya keluar dari tab <code>/display</code> asli.</li>
        </ul>

        <h5 class="fw-medium mt-4 mb-2">2. Tampilan atau Script Tidak Berubah Setelah Pembaruan</h5>
        <p class="mb-2">Jika server baru saja dimulai ulang atau diperbarui, browser terkadang masih menyimpan script lama di cache.</p>
        <ol class="mb-3">
            <li class="mb-1">Lakukan Hard Reload dengan menekan <code>Cmd + Shift + R</code> (macOS) atau <code>Ctrl + Shift + R</code> (Windows/Linux).</li>
            <li>Jika menggunakan Safari dan suara atau animasi masih tidak merespons, tutup seluruh jendela Safari (<code>Cmd + Q</code>) lalu buka kembali halaman <code>/display</code>.</li>
        </ol>

        <h5 class="fw-medium mt-4 mb-2">3. Indikator Koneksi Berubah Menjadi Terputus</h5>
        <ul class="mb-3">
            <li class="mb-1">Periksa koneksi jaringan lokal atau Wi-Fi pada perangkat TV atau monitor.</li>
            <li>Sistem akan menyambung ulang secara otomatis setiap beberapa detik. Jika tetap terputus, muat ulang halaman.</li>
        </ul>

        <h5 class="fw-medium mt-4 mb-2">4. Mode Lacak Mahasiswa vs Layar TV Utama</h5>
        <p class="mb-2">Mahasiswa dapat memasukkan kode tiketnya di halaman beranda (<code>/</code>) untuk melacak antrean di HP. Saat gilirannya dipanggil, HP akan bergetar dan menampilkan notifikasi "Giliran Anda!" tanpa memutar suara panggilan TTS.</p>
        <ul class="mb-0">
            <li class="mb-1"><strong>Penting untuk TV Ruang Tunggu:</strong> jangan memasukkan kode tiket di halaman beranda pada browser TV besar, agar TV tetap beroperasi dalam mode panggilan suara normal.</li>
            <li>Jika terlanjur aktif di TV (muncul banner biru "Melacak tiket Anda" di atas layar), cukup klik tombol <strong>Hapus</strong> di sisi kanan banner tersebut.</li>
        </ul>
        """;

    public const string DeskQueueHtml = """
        <p class="mb-3">Panduan singkat mengatasi kendala operasional yang paling sering ditemui saat melayani antrean di Konsol Loket.</p>

        <h5 class="fw-medium mt-4 mb-2">1. Tombol Panggil Berikutnya Tidak Bisa Diklik</h5>
        <ul class="mb-3">
            <li class="mb-1">Pastikan status loket saat ini adalah Buka (bukan Istirahat atau Tutup).</li>
            <li>Pastikan masih ada minimal 1 tiket pada tabel Daftar Antrean Menunggu.</li>
        </ul>

        <h5 class="fw-medium mt-4 mb-2">2. Perangkat Kiosk IoT Menolak Mengeluarkan Tiket Baru</h5>
        <ul class="mb-3">
            <li class="mb-1">Loket yang berstatus Tutup tidak menerima pendaftaran antrean baru.</li>
            <li>Buka menu Status Loket atau Konsol Loket, lalu klik Buka Loket terlebih dahulu.</li>
        </ul>

        <h5 class="fw-medium mt-4 mb-2">3. Rekap Laporan Sebelum Menutup Loket</h5>
        <ul class="mb-0">
            <li class="mb-1">Saat menekan Tutup Loket, sistem meminta Anda mengunduh rekap PDF hari ini terlebih dahulu sebelum menghapus antrean harian.</li>
            <li>Jika unduhan PDF tidak muncul, pastikan browser tidak memblokir pop-up atau unduhan otomatis untuk situs ini.</li>
        </ul>
        """;

    public static IReadOnlyList<GuideTopic> Topics { get; } =
    [
        new("troubleshooting-audio-tv", "Troubleshooting", "Suara & Layar TV Display", "Solusi audio tidak keluar, izin autoplay browser, dan hard reload cache.", "ph-speaker-high", DisplayAudioHtml),
        new("troubleshooting-loket", "Troubleshooting", "Kendala Loket & Antrean", "Solusi tombol panggil nonaktif, kiosk menolak tiket, dan tutup loket.", "ph-wrench", DeskQueueHtml)
    ];
}
