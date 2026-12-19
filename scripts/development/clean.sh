#!/usr/bin/env bash
# scripts/development/clean.sh
# Membersihkan lingkungan lokal: hasil build, container, dan volume database.
# Pemakaian: ./scripts/development/clean.sh [--yes] [--keep-db]
#   --yes      lewati konfirmasi
#   --keep-db  hanya bersihkan hasil build, database tidak disentuh
#   --no-backup  lewati backup otomatis sebelum menghapus database

# Config command - jalankan sekali
# chmod +x scripts/development/clean.sh (izinkan)

# Test command tanpa hapus db
# ./scripts/development/clean.sh --keep-db

# Test command untuk reset total dan rebuild
# ./scripts/development/clean.sh
# ./scripts/development/setup.sh

set -euo pipefail
source "$(dirname "$0")/../lib/common.sh"

cd "$PROJECT_ROOT"

# 1. Baca opsi
KEEP_DB=false
BACKUP=true
for arg in "$@"; do
    case "$arg" in
        --yes)          ASSUME_YES=true ;;
        --keep-db)      KEEP_DB=true ;;
        --no-backup)    BACKUP=false ;;
        *)              die "Opsi tidak dikenal: $arg" ;;
    esac
done

# 2. Cek kebutuhan
require_command docker

# 3. Konfirmasi
if [[ "$KEEP_DB" == "true" ]]; then
    log_warn "Akan menghapus folder bin/ dan obj/ saja."
else
    log_warn "Akan menghapus bin/, obj/, container, DAN volume database (semua data lokal hilang)."
fi
confirm "Lanjutkan clean?" || die "Dibatalkan."

# 4. Khusus jika container dan volumen dihapus, maka auto backup
if [[ "$KEEP_DB" == "false" && "$BACKUP" == "true" ]]; then
  if docker compose ps --status running --services | grep -qx db; then
    log_info "Membuat backup pengaman sebelum menghapus database..."
    "$PROJECT_ROOT/scripts/database/backup.sh" \
      || die "Backup pengaman gagal. Clean dibatalkan, tidak ada yang dihapus."
  else
    log_warn "Container 'db' tidak berjalan, backup pengaman dilewati."
  fi
fi

# 5. Bersihkan hasil build
log_info "Menghapus bin/ dan obj/..."
find . -type d \( -name bin -o -name obj \) -not -path "./node_modules/*" -prune -exec rm -rf {} + 

# 6. Bersihkan container dan volume
if [[ "$KEEP_DB" == "false" ]]; then
    log_info "Menghentikan container dan menghapus volume..."
    docker compose down -v --remove-orphans
fi

log_info "Clean selesai."