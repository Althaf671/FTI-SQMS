#!/usr/bin/env bash
# scripts/database/backup.sh
# Backup database ke folder backups/ dengan format <db>_<timestamp>.sql.gz

# Config command - jalankan sekali
# chmod +x scripts/database/backup.sh (izinkan)

# Test command
# ./scripts/database/backup.sh

# Cek hasil ke folder backups/
# ls -lh backups/

# Jika terdapat backup file maka jalankan command ini untuk cetak sekilas isinya
# gunzip -c backups/fti-sqms-db_20261121_160956.sql.gz | head -20

set -euo pipefail
source "$(dirname "$0")/../lib/common.sh"

cd "$PROJECT_ROOT"

RETENTIAN_DAYS="${1:-7}"
BACKUP_DIR="$PROJECT_ROOT/backups"

# 1. Cek kebutuhan
require_command docker
load_env
mkdir -p "$BACKUP_DIR"

# 2. Cek container berjalan
docker compose ps --status running --services | grep -qx db \
    || die "Container 'db' tidak berjalan. Jalankan setup.sh dulu."

# 3. Buat backup
FILE="$BACKUP_DIR/${POSTGRES_DB}_$(date '+%Y%m%d_%H%M%S').sql.gz"
log_info "Membuat backup database '$POSTGRES_DB'..."

if docker compose exec -T db pg_dump -U "$POSTGRES_USER" "$POSTGRES_DB" | gzip > "$FILE"; then
    log_info "Backup selesai: $FILE ($(du -h "$FILE" | cut -f1))"
else
    rm -f "$FILE"
    die "Backup gagal."
fi

# 4. Hapus backup lama
find "$BACKUP_DIR" -name '*.sql.gz' -mtime +"$RETENTIAN_DAYS" -delete
log_info "Backup lebih dari $RETENTIAN_DAYS hari sudah dibersihkan."
