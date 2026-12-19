#!/usr/bin/env bash
# scripts/lib/common.sh
# Konfigurasi shared antar script.

# Folder root
PROJECT_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"

# Terminal colorer
if [[ -t 1 ]]; then
  C_RED=$'\033[31m'; C_YELLOW=$'\033[33m'; C_GREEN=$'\033[32m'; C_RESET=$'\033[0m'
else
  C_RED=""; C_YELLOW=""; C_GREEN=""; C_RESET=""
fi

# Logger configuration
_timestamp() { date '+%Y-%m-%d %H:%M:%S'; }

log_info()  { echo "$(_timestamp) ${C_GREEN}[INFO]${C_RESET}  $*"; }
log_warn()  { echo "$(_timestamp) ${C_YELLOW}[WARN]${C_RESET}  $*" >&2; }
log_error() { echo "$(_timestamp) ${C_RED}[ERROR]${C_RESET} $*" >&2; }

# Show error lalu stop script
die() {
    log_error "$*"
    exit 1
}

# Command check
require_command() {
    command -v "$1" >/dev/null 2>&1 || die "Perintah '$1' tidak ditemukan. Pasang dulu."
}

# Load env vars
load_env() {
  local env_file="${1:-$PROJECT_ROOT/.env}"
  [[ -f "$env_file" ]] || die "File .env tidak ada. Jalankan: cp .env.development .env"
  set -a
  # shellcheck disable=SC1090
  source "$env_file"
  set +a
}

# Konfirmasi untuk operasi berbahaya
confirm() {
  [[ "${ASSUME_YES:-false}" == "true" ]] && return 0
  local answer
  read -r -p "$1 [y/N] " answer
  [[ "$answer" == "y" || "$answer" == "Y" ]]
}