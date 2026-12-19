#!/usr/bin/env bash
# scripts/development/setup.sh
# Menyiapkan lingkungan lokal dari nol yang aman dijalankan berulang.

# Config command - jalankan sekali
# chmod +x scripts/development/setup.sh (izinkan)

# Test command
# ./scripts/development/setup.sh

set -euo pipefail
source "$(dirname "$0")/../lib/common.sh"

# Masuk ke root 
cd "$PROJECT_ROOT"

# 1. Cek kebutuhan
log_info "Memeriksa kebutuhan..."
require_command docker
docker info >/dev/null 2>&1 || die "Docker terpasang tapi belum berjalan. Buka Docker Desktop dulu."

# 2. Env setup
if [[ -f .env ]]; then
  log_info ".env sudah ada, dilewati."
else
  [[ -f .env.development ]] || die "File .env.development tidak ditemukan."
  cp .env.development .env
  log_info ".env dibuat dari .env.development"
fi

load_env

# 3. Jalankan database dan tunggu hingga status = healty
log_info "Menjalankan database..."
docker compose up -d --wait db

log_info "Setup selesai. Database '$POSTGRES_DB' siap dipakai."