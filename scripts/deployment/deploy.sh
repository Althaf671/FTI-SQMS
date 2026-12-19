#!/usr/bin/env bash
# scripts/deployment/deploy.sh
# Deploy production FTI-SQMS menggunakan docker-compose.prod.yml (GHCR image)
# lengkap dengan backup DB opsional, health check, dan pembersihan image lama.

set -euo pipefail
source "$(dirname "$0")/../lib/common.sh"

cd "$PROJECT_ROOT"

COMPOSE_FILE="docker-compose.prod.yml"
HEALTH_URL="${HEALTH_URL:-http://127.0.0.1:8088/health}"
HEALTH_RETRIES="${HEALTH_RETRIES:-20}"
HEALTH_INTERVAL="${HEALTH_INTERVAL:-3}"
SKIP_BACKUP=false

while [[ $# -gt 0 ]]; do
    case "$1" in
        --skip-backup)
            SKIP_BACKUP=true
            shift
            ;;
        *)
            die "Argumen tidak dikenal: $1"
            ;;
    esac
done

require_command docker
require_command curl

[[ -f "$COMPOSE_FILE" ]] || die "File '$COMPOSE_FILE' tidak ditemukan di $PROJECT_ROOT."
[[ -f ".env" || -f ".env.production" ]] || die "File .env atau .env.production tidak ditemukan."
[[ -f "mosquitto/config/passwd" ]] || die "File mosquitto/config/passwd belum dibuat. Generate dulu dengan mosquitto_passwd."

if [[ ! -f ".env" && -f ".env.production" ]]; then
    cp .env.production .env
    log_info ".env dibuat dari .env.production"
fi

load_env

if [[ "$SKIP_BACKUP" == "false" ]] && docker compose -f "$COMPOSE_FILE" ps --status running --services 2>/dev/null | grep -qx db; then
    if [[ -x "$PROJECT_ROOT/scripts/database/backup.sh" ]]; then
        log_info "Menjalankan backup database sebelum deploy..."
        "$PROJECT_ROOT/scripts/database/backup.sh"
    fi
fi

log_info "Mengunduh image terbaru dari GHCR dan menjalankan container production..."
docker compose -f "$COMPOSE_FILE" pull
docker compose -f "$COMPOSE_FILE" up -d --remove-orphans
docker compose -f "$COMPOSE_FILE" restart nginx

log_info "Menunggu endpoint health ($HEALTH_URL) siap..."
for ((i = 1; i <= HEALTH_RETRIES; i++)); do
    if curl -fsS "$HEALTH_URL" >/dev/null 2>&1; then
        log_info "FTI-SQMS sehat dan siap melayani traffic!"
        docker image prune -f >/dev/null 2>&1 || true
        exit 0
    fi

    log_info "Percobaan $i/$HEALTH_RETRIES belum siap, menunggu ${HEALTH_INTERVAL}s..."
    sleep "$HEALTH_INTERVAL"
done

docker compose -f "$COMPOSE_FILE" logs --tail=50
die "Health check gagal setelah $HEALTH_RETRIES percobaan."
