#!/usr/bin/env bash
# scripts/deployment/vps-setup.sh
# Provisioning awal VPS Ubuntu/Debian (idempotent) untuk FTI-SQMS (Docker + Nginx + Postgres + Mosquitto).
# Jalankan sekali untuk setup:
#   sudo bash scripts/deployment/vps-setup.sh
#   sudo bash scripts/deployment/vps-setup.sh --harden-ssh

set -euo pipefail

DEPLOY_USER="${DEPLOY_USER:-deploy}"
SWAP_SIZE="${SWAP_SIZE:-2G}"
APP_DIR="${APP_DIR:-/var/www/FTI-SQMS}"
HARDEN_SSH=false

log_info()  { printf '%s [INFO]  %s\n' "$(date '+%Y-%m-%d %H:%M:%S')" "$*"; }
log_warn()  { printf '%s [WARN]  %s\n' "$(date '+%Y-%m-%d %H:%M:%S')" "$*" >&2; }
die()       { printf '%s [ERROR] %s\n' "$(date '+%Y-%m-%d %H:%M:%S')" "$*" >&2; exit 1; }

while [[ $# -gt 0 ]]; do
    case "$1" in
        --harden-ssh)
            HARDEN_SSH=true
            shift
            ;;
        *)
            die "Argumen tidak dikenal: $1"
            ;;
    esac
done

[[ $EUID -eq 0 ]] || die "Script ini harus dijalankan sebagai root (sudo)."

log_info "Memperbarui sistem dan memasang paket dasar..."
export DEBIAN_FRONTEND=noninteractive
apt-get update -y
apt-get upgrade -y
apt-get install -y \
    ca-certificates \
    curl \
    git \
    ufw \
    fail2ban

if [[ ! -f /swapfile ]]; then
    log_info "Membuat swap file sebesar $SWAP_SIZE..."
    fallocate -l "$SWAP_SIZE" /swapfile
    chmod 600 /swapfile
    mkswap /swapfile
    swapon /swapfile
    if ! grep -q '^/swapfile ' /etc/fstab; then
        echo '/swapfile none swap sw 0 0' >> /etc/fstab
    fi
else
    log_info "Swap file sudah ada, dilewati."
fi

if ! id -u "$DEPLOY_USER" >/dev/null 2>&1; then
    log_info "Membuat user '$DEPLOY_USER'..."
    adduser --disabled-password --gecos "" "$DEPLOY_USER"
    usermod -aG sudo "$DEPLOY_USER"
else
    log_info "User '$DEPLOY_USER' sudah ada, dilewati."
fi

if [[ -f /root/.ssh/authorized_keys ]]; then
    log_info "Menyalin SSH authorized_keys ke '$DEPLOY_USER'..."
    install -d -m 700 -o "$DEPLOY_USER" -g "$DEPLOY_USER" "/home/$DEPLOY_USER/.ssh"
    install -m 600 -o "$DEPLOY_USER" -g "$DEPLOY_USER" \
        /root/.ssh/authorized_keys "/home/$DEPLOY_USER/.ssh/authorized_keys"
else
    log_warn "/root/.ssh/authorized_keys tidak ditemukan. Pastikan SSH key ditambahkan manual untuk '$DEPLOY_USER'."
fi

log_info "Mengonfigurasi UFW firewall (SSH + MQTT 1883; HTTP via Cloudflare Tunnel)..."
ufw allow OpenSSH
ufw allow 1883/tcp
ufw --force enable

log_info "Mengonfigurasi Fail2Ban untuk proteksi SSH..."
cat <<'EOF' > /etc/fail2ban/jail.local
[DEFAULT]
bantime = 1h
findtime = 10m
maxretry = 5

[sshd]
enabled = true
port = ssh
backend = systemd
EOF
systemctl enable --now fail2ban
systemctl restart fail2ban

if ! command -v docker >/dev/null 2>&1; then
    log_info "Memasang Docker..."
    curl -fsSL https://get.docker.com | sh
else
    log_info "Docker sudah terpasang, dilewati."
fi
usermod -aG docker "$DEPLOY_USER"
systemctl enable --now docker

log_info "Menyiapkan direktori $APP_DIR..."
mkdir -p "$APP_DIR"
chown -R "$DEPLOY_USER:$DEPLOY_USER" "$APP_DIR"

if [[ "$HARDEN_SSH" == "true" ]]; then
    if [[ -s "/home/$DEPLOY_USER/.ssh/authorized_keys" ]]; then
        log_info "Menerapkan SSH hardening (nonaktifkan root & password login)..."
        cat <<'EOF' > /etc/ssh/sshd_config.d/99-hardening.conf
PermitRootLogin no
PasswordAuthentication no
PubkeyAuthentication yes
EOF
        sshd -t && systemctl restart ssh
    else
        log_warn "SSH hardening dibatalkan: /home/$DEPLOY_USER/.ssh/authorized_keys kosong (mencegah terkunci)."
    fi
fi

log_info "Provisioning VPS selesai!"
log_info "Langkah berikutnya:"
log_info "  1. Uji login SSH: ssh $DEPLOY_USER@<IP_VPS>"
log_info "  2. Clone repo ke $APP_DIR, siapkan .env.production & mosquitto/config/passwd"
log_info "  3. Pasang cloudflared dan arahkan shinee.my.id -> http://127.0.0.1:8088"
log_info "  4. Jalankan: $APP_DIR/scripts/deployment/deploy.sh"
