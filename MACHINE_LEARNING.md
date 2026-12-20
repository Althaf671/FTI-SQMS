# Konsep Machine Learning & Prediksi Antrean (FTI-SQMS)

Dokumen ini menjelaskan arsitektur kecerdasan buatan (AI/ML) pada **FTI-SQMS** untuk memprediksi estimasi waktu tunggu (`EstimatedWaitMinutes`), klasifikasi kepadatan ruang tunggu (`CrowdingLevel`), serta *AI Operational Insight* bagi Dekanat FTI Universitas Andalas.

---

## 1. Strategi Dua Tahap (Cold-Start -> Trained Model)

### Tahap 1: Cold-Start / Simulasi Awal (Aktif di MVP)
Pada tahap awal operasional, data historis antrean di PostgreSQL belum mencukupi untuk melatih model *Machine Learning*. Oleh karena itu, sistem menggunakan **estimasi statistik ringan (Moving Average)** di `QueueService.cs`:

- **Rumus:** `EstimatedWaitMinutes = WaitingAheadCount × AvgServiceMinutes`
- **Rata-rata durasi (`AvgServiceMinutes`):** diambil dari rata-rata durasi `CompletedAt - StartedAt` pada **20 tiket `Completed` terakhir** di program studi terkait (dengan nilai *fallback* **5 menit** jika belum ada tiket selesai).
- **Klasifikasi Kepadatan (`CrowdingLevel`):**
  - `Sepi`: antrean aktif 1–3 mahasiswa
  - `Normal`: antrean aktif 4–8 mahasiswa
  - `Padat`: antrean aktif >= 9 mahasiswa

Hasil perhitungan ini langsung ditampilkan real-time pada **LCD Kiosk ESP32**, **Layar TV `/display`**, **Konsol Loket**, dan **Dashboard Dekanat**.

---

### Tahap 2: Produksi / Trained Model (Random Forest Regressor)
Setelah data historis antrean pada tabel `queue_tickets` di PostgreSQL terkumpul (minimal beberapa ratus hingga ribuan transaksi lintas hari dan jam sibuk seperti periode KRS), sistem melatih model **Random Forest Regressor** untuk menggantikan perhitungan *moving average* pada kolom `EstimatedWaitMinutes`.

**Alasan Pemilihan Random Forest Regressor:**
- Mampu menangkap pola non-linear antara jam sibuk (*peak hour*), hari dalam minggu, dan perbedaan karakteristik layanan antar program studi (`SI`, `IF`, `TEKKOM`).
- Tahan terhadap *outlier* (misalnya satu mahasiswa dengan durasi konsultasi sangat lama tidak langsung merusak prediksi keseluruhan).
- Tidak memerlukan normalisasi fitur yang rumit dan mudah dievaluasi (*feature importance*).

---

## 2. Skema Data (Input & Output Model)

Data pelatihan diekstrak langsung dari tabel PostgreSQL `queue_tickets`, `queue_sessions`, dan `departments`:

### Fitur Input (Features — `X`)
| Fitur | Sumber Kolom DB | Deskripsi |
|---|---|---|
| `department_code` | `departments.code` | Program studi (`SI`, `IF`, `TEKKOM`) — di-encode (One-Hot / Ordinal) |
| `hour_of_day` | `queue_tickets.issued_at` | Jam masuk tiket (07–17 WIB) untuk menangkap pola *peak hour* |
| `day_of_week` | `queue_tickets.issued_at` | Hari kerja (Senin–Jumat) |
| `waiting_ahead_count` | Agregasi `queue_tickets` | Jumlah tiket `Waiting` di depan mahasiswa saat tiket diterbitkan |
| `active_desk_count` | `service_desks.status` | Jumlah loket berstatus `Open` pada prodi terkait |
| `recent_avg_duration` | Rolling mean `Completed` | Rata-rata durasi layanan 10–20 tiket terakhir (konteks kecepatan loket saat itu) |

### Target Prediksi (Label — `y`)
- **`actual_wait_minutes`**: selisih waktu aktual dari tiket diambil hingga mulai dilayani (`StartedAt - IssuedAt` dalam satuan menit), dihitung dari tiket yang berstatus `Completed`.

### Output Prediksi
- **`EstimatedWaitMinutes`** (integer, menit) -> disimpan ke `queue_tickets.estimated_wait_minutes` dan dikirim ke:
  1. Response REST API `POST /api/v1/iot/tickets` (tampil di LCD 16x2 ESP32).
  2. Broadcast SignalR `QueueUpdated` (tampil di Layar TV `/display` & Konsol Loket).
- **`CrowdingLevel`** (`Sepi` / `Normal` / `Padat`) -> diturunkan dari kombinasi jumlah antrean aktif dan prediksi waktu tunggu.

---

## 3. Rencana Integrasi Teknis (v2)

Model yang dilatih oleh Data Scientist menggunakan Python (`scikit-learn`) dapat diintegrasikan ke backend ASP.NET Core (.NET 10) melalui salah satu dari dua opsi berikut:

1. **ONNX Runtime di .NET (Direkomendasikan untuk VPS 2GB RAM):**
   - Model `RandomForestRegressor` diekspor dari Python menggunakan `skl2onnx` menjadi file `wait_time_rf.onnx`.
   - Backend .NET memuat file `.onnx` menggunakan `Microsoft.ML.OnnxRuntime` di balik interface `IWaitTimePredictor` -> inferensi lokal < 5ms tanpa butuh container Python tambahan.
2. **Python FastAPI Microservice (Container terpisah):**
   - Model `.pkl` dijalankan di container FastAPI (`POST /predict`) dan dipanggil oleh `QueueService` via `HttpClient` dengan *fallback* otomatis ke *moving average* jika service sedang tidak tersedia.

---

## 4. Alur Retraining Berkala

1. Data harian `queue_tickets` tetap tersimpan di PostgreSQL (tidak dihapus permanen saat loket tutup).
2. Secara berkala (mingguan/bulanan), pipeline training mengekspor data `Completed` terbaru, melatih ulang model `RandomForestRegressor`, dan mengevaluasi akurasi menggunakan **MAE** (*Mean Absolute Error*) dan **RMSE**.
3. Jika MAE model baru lebih baik dari model sebelumnya, artefak model diperbarui tanpa mengubah skema API maupun UI.
