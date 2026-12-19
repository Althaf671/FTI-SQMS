#!/usr/bin/env bash
# scripts/database/migrate.local.sh
# Membuat (opsional) dan menjalankan EF Core migration ke db lokal, wrapper dari
# dotnet ef migration add X dan dotnet ef database update.

# Config command - jalankan sekali
# chmod +x scripts/database/migrate.local.sh (izinkan)

# Test command (apply migrasi yang sudah ada)
# ./scripts/database/migrate.local.sh
# Buat migrasi baru lalu langsung apply
# ./scripts/database/migrate.local.sh --add InitialCreate
# Apply dengan backup pengaman terlebih dahulu
# ./scripts/database/migrate.local.sh --backup

set -euo pipefail
source "$(dirname "$0")/../lib/common.sh"

cd "$PROJECT_ROOT"

PROJECT_PATH="src/Web/Web.csproj"
MIGRATIONS_DIR="Infrastructures/Persistance/Migrations"
MIGRATION_NAME=""
WITH_BACKUP=false

# 1. Parse argumen
while [[ $# -gt 0 ]]; do
    case "$1" in
        --add)
            [[ -n "${2:-}" ]] || die "Nama migrasi harus diisi. Contoh: --add InitialCreate"
            MIGRATION_NAME="$2"
            shift 2
            ;;
        --backup)
            WITH_BACKUP=true
            shift
            ;;
        *)
            die "Argumen tidak dikenal: $1"
            ;;
    esac
done

# 2. Cek kebutuhan
require_command docker
require_command dotnet
dotnet ef --version >/dev/null 2>&1 \
    || die "Tool 'dotnet-ef' belum terpasang. Jalankan: dotnet tool install --global dotnet-ef"
load_env

# 3. Cek container berjalan
docker compose ps --status running --services | grep -qx db \
    || die "Container 'db' tidak berjalan. Jalankan setup.sh dulu."

# 4. Backup pengaman untuk --backup
if [[ "$WITH_BACKUP" == "true" ]]; then 
    log_info "Menjalankan backup sebelum migrasi..."
    "$PROJECT_ROOT/scripts/database/backup.sh"
fi

# 5. Buat migrasi baru untuk --add
if [[ -n "$MIGRATION_NAME" ]]; then
    log_info "Membuat migrasi baru '$MIGRATION_NAME'..."
    dotnet ef migrations add "$MIGRATION_NAME" \
        --project "$PROJECT_PATH" \
        --output-dir "$MIGRATIONS_DIR"
fi

# 6. Terapkan migrasi ke database lokal
log_info "Menerapkan migrasi ke database '$POSTGRES_DB'..."
dotnet ef database update --project "$PROJECT_PATH"

log_info "Migrasi database lokal selesai."