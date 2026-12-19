#!/usr/bin/env bash
# scripts/database/restore.sh
# Memulihkan database dari file backup .sql.gz terpilih.

# NOTE:
# Hanya boleh dijalankan jika sudah ada file backup terakhir.
# Jalankan jika hanya terjadi insiden yang merusak integritas data.
# Operasi ini akan menimpa data yang ada.

# Config command - jalankan sekali
# chmod +x scripts/database/restore.sh (izinkan)

# Test command
# ./scripts/database/restore.sh <file-backup.sql.gz> [--yes]

set -euo pipefail
source "$(dirname "$0")/../lib/common.sh"

cd "$PROJECT_ROOT"

# 1. Baca argumen
FILE="${1:-}"
[[ "${2:-}" == "--yes" ]] && ASSUME_YES=true

[[ -n "$FILE" ]] || die "Pemakaian: $0 <file-backup.sql.gz> [--yes]"
[[ -f "$FILE" ]] || die "File tidak ditemukan: $FILE"

# 2. Cek kebutuhan
require_command docker
load_env

docker compose ps --status running --services | grep -qx db \
    || die "Container 'db' tidak berjalan. Jalankan setup.sh dulu."

# 3. Validasi file backup. file backup harus yang utuh
gzip -t "$FILE" 2>/dev/null || die "File rusak atau bukan format .gz: $FILE"

# 4. Konfirmasi
log_warn "Database '$POSTGRES_DB' akan ditimpa dengan isi: $FILE"
confirm "Lanjutkan restore?" || die "Dibatalkan."

# 5. Fallback
log_info "Membuat backup pengaman sebelum restore..."
"$PROJECT_ROOT/scripts/database/backup.sh"

# 6. Pengosongan skema db lalu muat backup
log_info "Mengosongkan database..."
docker compose exec -T db psql -U "$POSTGRES_USER" -d "$POSTGRES_DB" \
    -v ON_ERROR_STOP=1 -c "DROP SCHEMA public CASCADE; CREATE SCHEMA public;"

log_info "Memuat backup..."
gunzip -c "$FILE" | docker compose exec -T db psql -U "$POSTGRES_USER" -d "$POSTGRES_DB" \
    -v ON_ERROR_STOP=1 --quiet >/dev/null

log_info "Restore selesai dari: $FILE"