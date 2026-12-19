# Nginx Reverse Proxy (FTI-SQMS)

Nginx berperan sebagai reverse proxy di depan container `app` (ASP.NET Core `.NET 10`) dengan dukungan **SignalR WebSocket** (`/hubs/queue`), kompresi gzip, security headers, dan rate limiting dasar.

## Arsitektur Traffic (Production)

```
Internet / Wokwi / Browser
  └── HTTPS (shinee.my.id) ──> Cloudflare Tunnel ──> VPS (127.0.0.1:8088)
                                                        └── nginx container (:80)
                                                              └── app container (:8080)
                                                                    ├── db (postgres:5432)
                                                                    └── mqtt (mosquitto:1883)
```

*(Catatan: Untuk ESP32/Wokwi MQTT tetap terhubung langsung ke port `1883` VPS karena Cloudflare Tunnel gratis hanya menangani HTTP/HTTPS.)*

## Struktur File

```
nginx/
  config/
    default.conf       Development lokal (HTTP, tanpa rate limit)
    production.conf    Production VPS (shinee.my.id, security headers, gzip, rate limit, SignalR WS)
  README.md
```

## Konfigurasi Utama di `production.conf`

- **Domain:** `shinee.my.id` dan `www.shinee.my.id` (TLS/HTTPS di-terminate oleh Cloudflare Tunnel).
- **SignalR WebSocket (`/hubs/`):** Meneruskan header `Upgrade` dan `Connection: upgrade` dengan `proxy_read_timeout 3600s` agar koneksi real-time `/display` dan `/dashboard/admin/desk` tidak terputus.
- **Security Headers:** `X-Frame-Options: SAMEORIGIN` (wajib `SAMEORIGIN`, bukan `DENY`, agar iframe pratinjau `/dashboard/display` tetap tampil), `X-Content-Type-Options: nosniff`, `Strict-Transport-Security`, dan `Referrer-Policy`.
- **Rate Limit:**
  - `general`: 20 req/s (burst 40) untuk traffic umum.
  - `login`: 5 req/menit (burst 5) khusus `/auth/login`.
  - `/health`: dikecualikan dari rate limit untuk health check otomatis.

## Cara Menjalankan

**Lokal:**
```bash
docker compose up -d
```

**Production (VPS):**
```bash
docker compose -f docker-compose.prod.yml pull
docker compose -f docker-compose.prod.yml up -d
```

Di Cloudflare Zero Trust Dashboard (Tunnels -> Public Hostname), arahkan:
- Hostname: `shinee.my.id`
- Service: `HTTP` -> `localhost:8088`

## Perintah Berguna

```bash
docker compose exec nginx nginx -t         # Validasi sintaks konfigurasi
docker compose exec nginx nginx -s reload  # Terapkan perubahan tanpa restart container
docker compose logs -f nginx               # Pantau log akses & error
```
