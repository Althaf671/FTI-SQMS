#!/usr/bin/env bash
# scripts/development/run.sh
# Menjalankan aplikasi FTI-SQMS di lokal (host) dengan memuat .env dan memastikan DB berjalan.

# Config command - jalankan sekali
# chmod +x scripts/development/run.sh (izinkan)

# Test command (jalankan normal)
# ./scripts/development/run.sh

# Jalankan dengan hot-reload, membungkus dotnet watch
# ./scripts/development/run.sh --watch

set -euo pipefail
source "$(dirname "$0")/../lib/common.sh"

cd "$PROJECT_ROOT"

PROJECT_PATH="src/Web/Web.csproj"
USE_WATCH=false

# 1. Parse argumeen
while [[ $# -gt 0 ]]; do
    case "$1" in
        --watch)
            USE_WATCH=true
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
load_env

# 3. Cek container database
docker compose ps --status running --services | grep -qx db \
    || die "Container 'db' tidak berjalan. Jalankan: make setup"

# 4. Wrapper command dotnet run
if [[ "$USE_WATCH" == "true" ]]; then
    log_info "Menjalankan FTI-SQMS dengan hot-reload (dotnet watch)..."
    exec dotnet watch --project "$PROJECT_PATH"
else
    log_info "Menjalankan FTI-SQMS (dotnet run)..."
    exec dotnet run --project "$PROJECT_PATH"
fi