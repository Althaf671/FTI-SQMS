namespace FTI.SQMS.Web.Pages.Dashboard.Settings.Guide.Content;

public static class QueueServiceGuideContent
{
    public const string DeskConsoleHtml = """
        <p><strong>Konsol Loket</strong> (<code>/dashboard/admin/desk</code>) adalah halaman utama petugas loket untuk mengendalikan status meja layanan dan memproses antrean mahasiswa secara real-time.</p>

        <h5>Kontrol Status Loket</h5>
        <ul>
            <li><strong>Buka Loket / Lanjutkan:</strong> mengaktifkan loket agar Kiosk IoT dan Walk-In dapat menerbitkan tiket baru serta tombol pemanggilan aktif.</li>
            <li><strong>Istirahat:</strong> menjeda layanan sementara (header kolom di layar TV berubah menjadi kuning). Loket tidak dapat diistirahatkan jika sedang ada mahasiswa berstatus <code>Serving</code> (selesaikan layanan terlebih dahulu).</li>
            <li><strong>Tutup Loket:</strong> mengakhiri layanan harian (header kolom di layar TV berubah menjadi merah). Loket tidak dapat ditutup jika masih ada tiket aktif (<code>Waiting</code>, <code>Called</code>, atau <code>Serving</code>). Jika terdapat tiket yang sudah selesai hari ini, sistem akan meminta Anda mengunduh rekap PDF terlebih dahulu sebelum menutup dan membersihkan antrean harian; jika 0 tiket, langsung ke konfirmasi tutup.</li>
        </ul>

        <h5>Alur Pemanggilan Antrean</h5>
        <ol>
            <li>Klik <strong>Panggil Berikutnya</strong> untuk memanggil nomor antrean terdepan. Layar TV akan membunyikan ding-dong, memanggil suara Bahasa Indonesia, dan berkedip biru.</li>
            <li>Jika mahasiswa belum hadir, klik <strong>Recall</strong> untuk memanggil ulang (tombol memiliki jeda cooldown 5 detik untuk mencegah panggilan beruntun).</li>
            <li>Jika mahasiswa tidak kunjung datang, klik <strong>Lewati</strong> agar tiket dipindahkan ke status dilewati.</li>
            <li>Setelah mahasiswa tiba di loket, klik <strong>Mulai Layani</strong> (pencatatan waktu mulai layanan aktif).</li>
            <li>Setelah selesai, klik <strong>Selesai Layanan</strong>. Durasi layanan otomatis dihitung untuk analitik dan estimasi waktu tunggu.</li>
        </ol>
        """;

    public const string QueueListHtml = """
        <p><strong>Daftar Antrean</strong> (<code>/dashboard/admin/queues</code>) menampilkan seluruh riwayat tiket antrean pada hari berjalan beserta status dan asal kanalnya.</p>

        <h5>Filter &amp; Pencarian</h5>
        <ul>
            <li>Klik salah satu kartu metrik di bagian atas (Total, Menunggu, Selesai, Dilewati) untuk menyaring tabel dengan cepat.</li>
            <li>Gunakan kotak pencarian pada tabel untuk mencari berdasarkan nomor tiket atau nama loket.</li>
            <li>Badge kanal membedakan tiket yang diambil melalui <code>Kiosk</code> (perangkat IoT) dan <code>Walk-In</code> (diterbitkan manual oleh admin).</li>
        </ul>

        <h5>Menerbitkan Tiket Walk-In</h5>
        <ul>
            <li>Klik tombol <strong>Tiket Walk-In</strong> jika perlu menerbitkan nomor antrean manual untuk mahasiswa tanpa melalui Kiosk.</li>
            <li>Khusus akun <strong>SuperAdmin</strong>, sistem menampilkan modal konfirmasi prodi terlebih dahulu agar tiket tidak tertukar antar program studi.</li>
        </ul>
        """;

    public const string DeskStatusIotHtml = """
        <p><strong>Status Loket &amp; Perangkat IoT</strong> (<code>/dashboard/admin/status</code>) menyajikan kondisi operasional loket layanan sekaligus kesehatan perangkat Kiosk ESP32 secara real-time.</p>

        <h5>Daftar Loket Layanan</h5>
        <ul>
            <li>Menampilkan status setiap loket (Buka, Istirahat, Tutup) serta admin yang bertugas.</li>
            <li>Klik tombol aksi titik tiga di sisi kanan baris untuk membuka, mengistirahatkan, atau menutup loket langsung dari tabel.</li>
            <li>Khusus <strong>SuperAdmin</strong>, tersedia dropdown untuk menetapkan admin bertugas pada tiap loket.</li>
        </ul>

        <h5>Perangkat Kiosk IoT (MQTT)</h5>
        <ul>
            <li>Kartu <strong>Perangkat Kiosk IoT</strong> memperbarui statusnya otomatis setiap 5 detik tanpa perlu reload halaman.</li>
            <li>Status <strong>Online</strong> dengan titik hijau berdetak menandakan ESP32 aktif mengirimkan heartbeat ke topik <code>fti-sqms/kiosk/KIOSK-FTI/status</code>.</li>
            <li>Jika perangkat mati atau koneksi terputus mendadak, broker MQTT (Mosquitto) otomatis mengirim sinyal Last Will &amp; Testament (LWT) sehingga status berubah menjadi <strong>Offline</strong>.</li>
        </ul>
        """;

    public const string ReportsHtml = """
        <p><strong>Laporan &amp; Rekap</strong> (<code>/dashboard/admin/reports</code>) membantu evaluasi kinerja layanan kemahasiswaan berdasarkan data historis.</p>

        <h5>Filter Periode &amp; Program Studi</h5>
        <ul>
            <li>Pilih rentang waktu <strong>Hari Ini</strong>, <strong>7 Hari</strong>, atau <strong>30 Hari</strong>.</li>
            <li>Admin Prodi melihat data program studinya sendiri, sedangkan SuperAdmin dapat memilih salah satu prodi atau <strong>Semua Program Studi</strong>.</li>
        </ul>

        <h5>Grafik &amp; Ekspor Dokumen</h5>
        <ul>
            <li><strong>Distribusi Antrean per Jam:</strong> mengidentifikasi jam tersibuk (peak hour) untuk perencanaan operasional loket.</li>
            <li><strong>Komposisi Status:</strong> menampilkan proporsi tiket selesai, menunggu, dan dilewati.</li>
            <li><strong>Ekspor CSV &amp; PDF A4:</strong> klik tombol <strong>Ekspor</strong> di kanan atas untuk mengunduh rekap spreadsheet (CSV) atau laporan formal A4 (PDF) yang dibuat langsung di server.</li>
        </ul>
        """;

    public const string DisplayAndTrackingHtml = """
        <p>FTI-SQMS menyediakan dua tampilan ruang tunggu yang terhubung real-time melalui SignalR: layar TV utama dan pelacakan personal di ponsel mahasiswa.</p>

        <h5>Layar TV Ruang Tunggu (<code>/display</code>)</h5>
        <ul>
            <li>Menampilkan 3 kolom program studi (<code>SI</code>, <code>IF</code>, <code>TEKKOM</code>) beserta nomor yang sedang dipanggil, daftar antrean berikutnya, estimasi waktu tunggu, dan tingkat kepadatan (Sepi, Normal, Padat).</li>
            <li>Warna header kolom berubah mengikuti status loket: putih (Buka), kuning (Istirahat), dan merah (Tutup).</li>
            <li>Halaman <strong>Pratinjau Layar TV</strong> (<code>/dashboard/display</code>) di dalam dashboard otomatis dibisukan agar suara tidak bertumpuk dengan TV asli.</li>
        </ul>

        <h5>Pelacakan Personal Mahasiswa (<code>/</code>)</h5>
        <ul>
            <li>Mahasiswa memasukkan kode tiket (misalnya <code>IF-001</code>) pada halaman beranda. Sistem memvalidasi kode ke server, menyimpannya di browser (<code>localStorage</code>), lalu mengarahkan ke ruang tunggu.</li>
            <li>Saat nomor tersebut dipanggil, ponsel akan bergetar, membunyikan notifikasi suara "Giliran Anda", dan menampilkan kartu panggilan. Layar dijaga tetap menyala selama tab terbuka (Screen Wake Lock).</li>
            <li>Setelah layanan selesai atau dilewati oleh admin, pelacakan pada ponsel dibersihkan secara otomatis.</li>
        </ul>
        """;

    public static IReadOnlyList<GuideTopic> Topics { get; } =
    [
        new("antrean-konsol", "Layanan Antrean", "Konsol Loket", "Cara buka/istirahat/tutup loket dan alur pemanggilan tiket real-time.", "ph-megaphone", DeskConsoleHtml),
        new("antrean-daftar", "Layanan Antrean", "Daftar Antrean & Walk-In", "Menyaring tiket harian dan menerbitkan tiket Walk-In manual.", "ph-list-numbers", QueueListHtml),
        new("antrean-status", "Layanan Antrean", "Status Loket & Perangkat IoT", "Kontrol loket, penugasan admin, dan monitoring heartbeat Kiosk MQTT.", "ph-cpu", DeskStatusIotHtml),
        new("antrean-laporan", "Layanan Antrean", "Laporan & Ekspor CSV/PDF", "Membaca grafik peak hour serta mengunduh rekap CSV dan PDF A4.", "ph-chart-bar", ReportsHtml),
        new("antrean-display", "Layanan Antrean", "Layar TV & Pelacakan Mahasiswa", "Cara kerja TV /display, pratinjau dashboard, dan mode personal HP.", "ph-television", DisplayAndTrackingHtml)
    ];
}
