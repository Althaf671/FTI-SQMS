#!/usr/bin/env bash
# scripts/development/hello.sh
# Jalankan sekali untuk test apakah script berfungsi.

# Config command - jalankan sekali
# chmod +x scripts/development/hello.sh (izinkan)
# cp .env.development .env (load)

# Test command
# ./scripts/development/hello.sh

set -euo pipefail
source "$(dirname "$0")/../lib/common.sh"

require_command docker
load_env
log_info "Database: $POSTGRES_DB"

if confirm "Lanjutkan?"; then
  log_info "Oke, lanjut"
else
  die "Dibatalkan"
fi