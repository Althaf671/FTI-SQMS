# Bugs & Logic Fix Checklist (FTI-SQMS)

## Bug Fixes (UI & Runtime)

- [x] **1. Logout -> Error 500 tanpa info**
  - Gejala: Saat klik Logout muncul halaman `500` tanpa keterangan; ketika klik *Halaman Sebelumnya* baru auto-redirect ke `/identity/login`.
  - Target cek: `Logout` handler / `CookieAuthenticationEvents` / redirect & antiforgery saat `SignOutAsync`.

- [x] **2. Ukuran tulisan kode tiket di Admin Dashboard terlalu besar**
  - Gejala: Nomor tiket aktif (terutama `TEKKOM-001`) terlalu besar pada tampilan Admin Dashboard (`/dashboard` & `/dashboard/admin/desk`).
  - Target cek: Tipografi & `clamp(...)` pada kartu tiket aktif di `Pages/Dashboard/Index.cshtml` dan `Pages/Dashboard/Admin/Desk/Index.cshtml`.

- [x] **3. Chart pada halaman Laporan & Rekap tidak ter-render**
  - Gejala: Grafik ECharts (Distribusi Antrean per Jam & Komposisi Status) di `/dashboard/admin/reports` tidak tampil.
  - Target cek: `Pages/Dashboard/Admin/Reports/Index.cshtml` (script load ECharts, container height, dan inisialisasi JSON data).

- [x] **4. Space kosong besar di bagian bawah halaman Login dan Home**
  - Gejala: Terdapat ruang kosong berlebih di bawah card pada halaman `/identity/login` dan `/`.
  - Target cek: Layout wrapper (`min-vh-100` / `vh-100` + `_Layout.cshtml` footer/margin) di `Pages/Index.cshtml` dan `Pages/Identity/Login.cshtml`.

- [x] **5. Halaman Error 500 tidak menampilkan judul & deskripsi singkat**
  - Gejala: Halaman `500` hanya menampilkan `500 |` tanpa teks `Internal Server Error` dan tanpa deskripsi singkat.
  - Target cek: `Pages/Error.cshtml` & `Pages/Error.cshtml.cs` (mapping status code `500` -> judul & deskripsi default saat exception handler menangkap error).

---

## Perbaikan Logika Bisnis

- [x] **1. Persistensi data Laporan & Rekap saat Loket Ditutup (Hari Ini / 7 Hari / 30 Hari)**
  - Masalah: Saat ini `CloseDeskAndClearTodayTicketsAsync` menghapus fisik (`RemoveRange`) seluruh `QueueTicket` hari ini, sehingga metrik & chart di `/dashboard/admin/reports` untuk rentang **Hari Ini**, **7 Hari**, dan **30 Hari** ikut kosong (tidak tersimpan historinya).
  - Solusi yang perlu diterapkan: Jangan hapus permanen tiket yang sudah selesai/dilewati (atau arsipkan / soft-reset antrean aktif saja) agar data historis 1/7/30 hari di Laporan & Rekap tetap utuh dan akurat.

- [x] **2. Kunci seluruh aksi layanan saat Loket berstatus Istirahat (`Paused`)**
  - Masalah: Saat loket berstatus `Paused` (Istirahat), aksi **Panggil Berikutnya**, **Recall**, **Lewati (Skip)**, dan **Mulai Layani / Selesai** harus dikunci baik di **sisi client** (tombol `disabled` di UI) maupun di **sisi server** (validasi status loket di `QueueService` + error di `ServiceDeskErrors`).
