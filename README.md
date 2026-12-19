# FTI-SQMS (Smart Queue Management System)

> **(Unofficial) Projek Kelompok Akhir Mata Kuliah Internet of Things (IoT) - Kelompok 10**
> Studi Kasus: *"Smart Campus Initiative - Solving Real Problems"* | Fakultas Teknologi Informasi, Universitas Andalas
> Dosen Pengampu: **Nurfiah, S.ST., M.Kom.**

## Anggota Kelompok 10

| Peran | Nama | Fokus Kontribusi |
|---|---|---|
| **IoT Hardware & Network Engineer** | **Muhammad Fedora Argadyaksa** | Desain rangkaian ESP32 (Wokwi), sensor/tombol, aktuator (LCD, LED, Buzzer), & protokol komunikasi |
| **Data Scientist / AI Engineer** | **Dennis Shauqi Akbar** | Pemrosesan data antrean, perancangan skema data, & konsep model AI (Random Forest) |
| **Software / Fullstack Developer** | **Muhammad Althaf Mulya** | Backend ASP.NET Core (.NET 10), Integrasi REST & MQTT, SignalR real-time, Dashboard Web, & Layar TV |

---

## 1. Latar Belakang & Rumusan Masalah

Pelayanan administrasi kemahasiswaan di **Fakultas Teknologi Informasi (FTI) Universitas Andalas** melayani tiga program studi secara paralel: **Sistem Informasi (`SI`)**, **Informatika (`IF`)**, dan **Teknik Komputer (`TEKKOM`)**. Pada jam sibuk (seperti periode KRS, pengajuan surat aktif kuliah, atau konsultasi akademik), antrean manual menimbulkan penumpukan di ruang tunggu, ketidakpastian estimasi waktu tunggu, dan ketiadaan data historis bagi Dekanat untuk evaluasi layanan.

**FTI-SQMS** menjawab masalah tersebut melalui kolaborasi tiga pilar **Smart Campus**:
- **IoT (Perangkat Kiosk ESP32):** menggantikan pengambilan nomor manual dengan tombol fisik prodi dan pemantauan kondisi perangkat secara otomatis.
- **Kecerdasan & Analitik Data:** menghitung estimasi waktu tunggu real-time, mengklasifikasikan tingkat kepadatan ruang tunggu (`Sepi`, `Normal`, `Padat`), mengidentifikasi *peak hour*, serta menyajikan *AI Operational Insight* untuk pimpinan fakultas.
- **Aplikasi Web Real-Time:** menyatukan operasional petugas loket, tampilan TV ruang tunggu dengan panggilan suara otomatis, pelacakan personal di ponsel mahasiswa, dan pelaporan eksekutif.

---

## 2. Arsitektur Perangkat Keras, Jaringan, & Data Flow

```
Mahasiswa (Kiosk ESP32 / Wokwi: 3 Tombol, LCD 16x2 I2C, LED, Buzzer)
  ├── Tombol Prodi (IF / SI / TEKKOM) ──> REST API (POST /api/v1/iot/tickets + X-API-Key)
  └── Heartbeat & LWT Online/Offline  ──> MQTT Broker (Eclipse Mosquitto :1883)
                                               │
Cloudflare Tunnel (shinee.my.id)               ▼
  └── Nginx Container (:80) ──> ASP.NET Core .NET 10 (:8080) ──> PostgreSQL 17 (:5432)
                                       │
                                       └── SignalR (/hubs/queue)
                                             ├── TV Ruang Tunggu (/display) -> Ding-dong + TTS Google ID + Kedip Biru
                                             ├── HP Mahasiswa (/ -> /display) -> Getar + "Giliran Anda" + Wake Lock
                                             └── Dashboard Admin & Dekanat (/dashboard)
```

### Arsitektur Komunikasi Dual-Channel (REST + MQTT)
- **Jalur Transaksi Sinkron (REST API):** `POST /api/v1/iot/tickets` (terproteksi `X-API-Key` & rate limiter). Dipilih karena saat tombol ditekan, ESP32 membutuhkan balasan instan (`ticketNumber`, `estimatedWaitMinutes`, `crowdingLevel`) untuk langsung ditampilkan di LCD 16x2.
- **Jalur Telemetri & Health Monitoring (MQTT):** Topik `fti-sqms/kiosk/KIOSK-FTI/status` melalui broker **Eclipse Mosquitto**. ESP32 mengirim heartbeat `online` setiap 30 detik dan mendaftarkan **Last Will & Testament (LWT)** `offline` sehingga server otomatis mendeteksi jika perangkat mati atau putus jaringan mendadak tanpa polling.

---

## 3. Desain Data & Fitur Sistem

### Entitas Utama Basis Data (PostgreSQL 17)
- `departments` (`SI`, `IF`, `TEKKOM`)
- `service_desks` (status operasional `Open`, `Paused`, `Closed` + penugasan admin)
- `queue_sessions` (sesi harian per program studi + urutan nomor tiket)
- `queue_tickets` (siklus hidup tiket: `Waiting` -> `Called` -> `Serving` -> `Completed` / `Skipped`, kanal `Kiosk` / `WalkIn`, durasi layanan, dan estimasi tunggu)
- `kiosk_devices` (inventaris perangkat IoT, status `Online`/`Offline`, `last_heartbeat_at`, metadata JSONB)

### Fitur Utama Aplikasi
- **Dashboard Dekanat (`SuperAdmin` di `/dashboard`):** ringkasan lintas 3 program studi, metrik fakultas, grafik perbandingan volume antrean (ECharts), dan kartu **AI Operational Insight**.
- **Konsol Loket (`/dashboard/admin/desk`):** buka/istirahat/tutup loket (dengan validasi bisnis dan alur 2-langkah unduh PDF sebelum tutup), pemanggilan antrean tanpa refresh halaman (HTMX + SignalR), serta cooldown Recall 5 detik.
- **Daftar Antrean (`/dashboard/admin/queues`):** tabel tiket harian dengan filter metrik, pencarian, penanda kanal, dan cetak tiket *Walk-In* manual (dengan modal konfirmasi prodi untuk SuperAdmin).
- **Status Loket & Perangkat IoT (`/dashboard/admin/status`):** kontrol semua loket, penugasan admin, dan kartu perangkat `KIOSK-FTI` real-time (auto-refresh 5 detik via HTMX + titik hijau berdetak saat Online).
- **Laporan & Rekap (`/dashboard/admin/reports`):** analisis jam tersibuk (*peak hour*), komposisi status layanan, rekap harian, serta ekspor **CSV** dan **PDF A4** (server-side via MigraDoc).
- **Layar TV Ruang Tunggu (`/display`) & Pratinjau (`/dashboard/display`):** tabel 3 kolom real-time dengan warna header sesuai status loket, bunyi *ding-dong*, panggilan suara Bahasa Indonesia natural (`/api/v1/queues/tts`), dan kedip biru 500ms.
- **Pelacakan Personal Mahasiswa (`/`):** form kode antrean bergaya OTP -> validasi ke server -> notifikasi getar HP, suara *"Giliran Anda"*, *Screen Wake Lock*, dan pembersihan `localStorage` otomatis setelah dilayani.
- **Pengaturan & Panduan (`/dashboard/settings`):** profil, keamanan/2FA, log aktivitas (SuperAdmin), dan pusat panduan + troubleshooting lengkap.

---

## 4. Tech Stack

| Layer | Teknologi |
|---|---|
| Backend & UI | ASP.NET Core (.NET 10), Razor Pages, Minimal API, SignalR, HTMX, Bootstrap 5, ECharts |
| Arsitektur | Modular Monolith CQS (`*CommandService` / `*QueryService`, `Result<T>`, PBAC) |
| Database | PostgreSQL 17, EF Core 10 |
| IoT & Messaging | ESP32 (Wokwi), Eclipse Mosquitto 2, MQTTnet 4 |
| Dokumen | PDFsharp-MigraDoc 6 (PDF A4 server-side) & CSV Generator |
| Infrastruktur & CI/CD | Docker Compose, Nginx Alpine, Cloudflare Tunnel (`shinee.my.id`), GitHub Actions (CI + GHCR CD) |

---

## 5. Menjalankan Secara Lokal

1. **Siapkan environment & password Mosquitto:**
   ```bash
   cp .env.example .env
   # Isi konfigurasi PostgreSQL, IoT__ApiKey, dan Mqtt__* di .env

   docker run --rm -v "$(pwd)/mosquitto/config:/mosquitto/config" eclipse-mosquitto:2 \
     mosquitto_passwd -b -c /mosquitto/config/passwd fti-sqms <password_mqtt>
   ```
2. **Jalankan database & broker MQTT:**
   ```bash
   docker compose up -d db mqtt
   ```
3. **Jalankan migrasi & aplikasi:**
   ```bash
   make migrate-local
   make run
   ```
   Aplikasi berjalan di `http://localhost:5062`.

---

## 6. Deploy ke Production (VPS + Cloudflare Tunnel)

1. Provisioning VPS (Ubuntu/Debian, 2GB RAM):
   ```bash
   sudo bash scripts/deployment/vps-setup.sh
   ```
2. Siapkan `.env.production` dan `mosquitto/config/passwd` di VPS.
3. Arahkan Cloudflare Tunnel untuk `shinee.my.id` ke `http://127.0.0.1:8088`.
4. Jalankan deploy (atau otomatis lewat GitHub Actions CD saat push ke `main`):
   ```bash
   ./scripts/deployment/deploy.sh
   ```

Dokumentasi tambahan: [nginx/README.md](nginx/README.md) dan [scripts/README.md](scripts/README.md).
