# Scripts (DRAFT)

Kumpulan script shell untuk mengotomatiskan pekerjaan berulang di proyek FTI-SQMS: menyiapkan lingkungan lokal, backup dan restore database, dan (nanti) migrasi serta deploy.

Pintu masuk yang disarankan adalah `make` dari root proyek. Script tetap bisa dipanggil langsung bila butuh opsi yang tidak diteruskan oleh Makefile.

## Struktur

```
scripts/
  lib/
    common.sh          Fungsi bersama (log, error, load .env, konfirmasi)
  database/
    backup.sh          Backup database ke backups/
    restore.sh         Pulihkan database dari file backup
  development/
    setup.sh           Siapkan lingkungan lokal
    clean.sh           Bersihkan hasil build, container, dan volume
  README.md
```

Direncanakan (belum dibuat): `database/migrate.local.sh`, `database/migrate.production.sh`, `development/test.sh`, `deployment/deploy.sh`, `deployment/health-check.sh`, `deployment/rollback.sh`.

## Prasyarat

- Docker (Compose v2, perintah `docker compose`) dan Docker harus sedang berjalan
- `make` (macOS: `xcode-select --install`)
- File `.env` di root proyek (dibuat otomatis oleh `setup.sh` dari `.env.development`)
- Beri izin eksekusi sekali saja: `chmod +x scripts/**/*.sh`

## Perintah cepat

Jalankan dari root proyek. `make` tanpa argumen menampilkan daftar perintah.

| Perintah | Fungsi |
|---|---|
| `make setup` | Siapkan `.env` dan jalankan database lokal |
| `make clean` | Hapus `bin/` dan `obj/` saja, database aman |
| `make reset` | Backup pengaman, hapus semuanya, lalu setup ulang |
| `make reset ARGS="--no-backup --yes"` | Reset tanpa backup dan tanpa konfirmasi |
| `make backup` | Backup database ke `backups/` |
| `make restore FILE=backups/xxx.sql.gz` | Pulihkan database dari file backup |

Argumen tambahan diteruskan lewat variabel `ARGS`, dan nilai yang mengandung spasi harus diberi tanda kutip.

## Detail script

### development/setup.sh

Menyiapkan lingkungan lokal dari nol. Aman dijalankan berulang.

1. Memeriksa Docker terpasang dan berjalan
2. Membuat `.env` dari `.env.development` bila belum ada (tidak menimpa yang sudah ada)
3. Menjalankan service `db` dan menunggu sampai healthy

```bash
./scripts/development/setup.sh
```

### development/clean.sh

Membersihkan lingkungan lokal. Pasangan dari `setup.sh`: clean menghancurkan, setup membangun ulang.

```bash
./scripts/development/clean.sh [--yes] [--keep-db] [--no-backup]
```

| Opsi | Efek |
|---|---|
| `--yes` | Lewati konfirmasi |
| `--keep-db` | Hanya hapus `bin/` dan `obj/`, database tidak disentuh |
| `--no-backup` | Lewati backup pengaman sebelum database dihapus |

Tanpa `--keep-db`, script menghapus `bin/`, `obj/`, container, dan volume database. Sebelum itu ia otomatis memanggil `backup.sh`; **bila backup gagal, clean berhenti dan tidak menghapus apa pun**. Folder `backups/` tidak pernah disentuh.

### database/backup.sh

Membuat `backups/<db>_<waktu>.sql.gz` memakai `pg_dump` di dalam container `db`, lalu menghapus backup yang lebih tua dari jumlah hari retensi.

```bash
./scripts/database/backup.sh [hari-retensi]   # default 7
```

Container `db` harus berjalan. Bila backup gagal, file yang rusak dihapus.

### database/restore.sh

Memulihkan database dari file backup. **Menimpa data yang ada.**

```bash
./scripts/database/restore.sh <file-backup.sql.gz> [--yes]
```

Alur: validasi file (`gzip -t`), minta konfirmasi, buat backup pengaman kondisi sekarang, kosongkan schema `public`, lalu muat isi backup. Berhenti pada error SQL pertama (`ON_ERROR_STOP`).

Hanya untuk database yang memakai schema `public` (default EF Core dan Identity).

### lib/common.sh

Tidak dijalankan sendiri, tetapi dimuat oleh script lain:

```bash
source "$(dirname "$0")/../lib/common.sh"
```

| Fungsi | Kegunaan |
|---|---|
| `PROJECT_ROOT` | Path root proyek, sehingga script bisa dijalankan dari folder mana pun |
| `log_info`, `log_warn`, `log_error` | Log berstempel waktu; warn dan error ke stderr |
| `die "pesan"` | Cetak error lalu keluar dengan kode 1 |
| `require_command nama` | Berhenti bila program tidak terpasang |
| `load_env [file]` | Muat variabel dari `.env` ke environment |
| `confirm "pertanyaan"` | Tanya y/N; dilewati bila `ASSUME_YES=true` |

## Konvensi

Setiap script baru mengikuti pola ini:

- Header: `#!/usr/bin/env bash`, lalu `set -euo pipefail`, lalu `source` ke `common.sh`
- `cd "$PROJECT_ROOT"` sebelum memanggil `docker compose`
- Nama file huruf kecil dengan pemisah `-`, folder dikelompokkan berdasarkan tujuan
- Operasi berbahaya meminta konfirmasi (`confirm`) dan mendukung `--yes`
- Operasi yang menghapus data membuat backup dulu; bila backup gagal, berhenti
- Exit code 0 berarti berhasil, selain itu gagal
- Aman dijalankan berulang (idempoten) bila memungkinkan

## Catatan keamanan

- `.env` dan `backups/` harus ada di `.gitignore`. Keduanya berisi password dan data asli.
- Nilai di `.env` yang mengandung spasi harus diberi tanda kutip, karena file dibaca sebagai kode shell.
- Backup yang hanya ada di satu mesin ikut hilang bila mesin itu rusak. Untuk production, salin ke luar (misalnya object storage via rclone) dan tes restore dari salinan itu.

## Troubleshooting

| Gejala | Penyebab dan solusi |
|---|---|
| `Permission denied` | Belum diberi izin: `chmod +x scripts/<folder>/<file>.sh` |
| `File .env tidak ada` | Jalankan `make setup`, atau `cp .env.development .env` |
| `Docker terpasang tapi belum berjalan` | Buka Docker Desktop |
| `Container 'db' tidak berjalan` | Jalankan `make setup` |
| `*** missing separator` di Makefile | Baris perintah memakai spasi; harus TAB |
| `unbound variable` | Variabel belum ada di `.env` |
| `make reset ARGS=...` tetap bertanya | Pastikan baris `reset` di Makefile memakai `$(ARGS)` |