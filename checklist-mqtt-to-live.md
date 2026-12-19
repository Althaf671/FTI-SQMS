# Checklist MQTT to Live (FTI-SQMS - Eclipse Mosquitto)

## 1. Setup Broker Eclipse Mosquitto (Docker)
- [ ] Buat folder `mosquitto/config/` di root repo:
  - [ ] `mosquitto/config/mosquitto.conf` (listener `1883`, `allow_anonymous false`, `password_file /mosquitto/config/passwd`)
  - [ ] Generate file `mosquitto/config/passwd` via `mosquitto_passwd` (user `fti-sqms` + password)
- [ ] Tambahkan service `mqtt` (`eclipse-mosquitto:2`) di `docker-compose.yml`:
  - [ ] Port `1883:1883`
  - [ ] Memory limit `64m` (pemakaian aktual ~15MB)
  - [ ] Mount `./mosquitto/config:/mosquitto/config`
- [ ] Jalankan `docker compose up -d mqtt` dan pastikan container `healthy`/running

## 2. Konfigurasi Environment (.env)
- [ ] Tambahkan variabel berikut ke `.env` (jangan commit ke git):
  ```env
  Mqtt__Enabled=true
  Mqtt__Host=localhost
  Mqtt__Port=1883
  Mqtt__UseTls=false
  Mqtt__Username=fti-sqms
  Mqtt__Password=your_mqtt_password
  Mqtt__TopicPrefix=fti-sqms/kiosk
  ```
  *(Catatan: di dalam container Docker `app`, `Mqtt__Host=mqtt`)*
- [ ] Pastikan `IoT__ApiKey` sudah terisi di `.env` (untuk `POST /api/v1/iot/tickets`)

## 3. Implementasi MQTT Client di .NET (`Infrastructures/Mqtt/`)
- [ ] Tambah package `MQTTnet` di `Directory.Packages.props` dan `src/Web/Web.csproj`
- [ ] Buat `MqttOptions.cs` (binding section `Mqtt`)
- [ ] Buat `KioskMqttWorker.cs` (`BackgroundService`):
  - [ ] Connect ke Mosquitto (`1883`, optional TLS via `UseTls`, username & password) + auto-reconnect
  - [ ] Subscribe ke `fti-sqms/kiosk/+/status` (QoS 1)
  - [ ] Parse payload JSON (`deviceCode`, `status`, `firmware`)
  - [ ] Jika `status == "online"` -> panggil `IDevicesCommandService.RecordHeartbeatAsync(...)`
  - [ ] Jika `status == "offline"` -> panggil `IDevicesCommandService.MarkOfflineAsync(...)`
- [ ] Registrasi `MqttOptions` & `AddHostedService<KioskMqttWorker>()` di `ServiceCollectionExtensions.cs`
- [ ] Jalankan `dotnet build` -> pastikan 0 warning, 0 error

## 4. Uji Koneksi Backend <-> Mosquitto (Sebelum Wokwi)
- [ ] Jalankan server (`make run`) dan cek log terminal: `MQTT connected`
- [ ] Publish pesan tes via `mosquitto_pub` (di dalam container `mqtt`):
  ```bash
  docker exec -it fti-sqms-mqtt mosquitto_pub -h localhost -p 1883 -u fti-sqms -P <password> \
    -t "fti-sqms/kiosk/KIOSK-FTI/status" \
    -m '{"deviceCode":"KIOSK-FTI","status":"online","firmware":"ESP32-Wokwi v1.0"}'
  ```
- [ ] Buka `/dashboard/admin/status` -> pastikan **KIOSK-FTI** berubah menjadi **Online** dan **Heartbeat Terakhir** terisi
- [ ] Publish payload `{"deviceCode":"KIOSK-FTI","status":"offline"}` -> pastikan status kembali ke **Offline**

## 5. Integrasi Wokwi (ESP32)
- [ ] Ekspos port `5062` (REST) & `1883` (MQTT) via VPS / tunnel agar bisa diakses Wokwi
- [ ] Siapkan rangkaian Wokwi ESP32: 3 tombol (`IF`, `SI`, `TEKKOM`) + LCD I2C 16x2
- [ ] Konfigurasi `WiFiClient` + `PubSubClient` ke `<IP-VPS>:1883` (username & password) dengan **LWT**:
  - Topic: `fti-sqms/kiosk/KIOSK-FTI/status`
  - Payload: `{"deviceCode":"KIOSK-FTI","status":"offline"}` (Retained = `true`)
- [ ] Kirim heartbeat `online` saat terhubung & setiap 30 detik
- [ ] Saat tombol prodi ditekan -> kirim `HTTP POST /api/v1/iot/tickets` dengan header `X-API-Key` -> tampilkan `ticketNumber` di LCD

## 6. Uji End-to-End (Live)
- [ ] Jalankan simulasi Wokwi -> cek `/dashboard/admin/status` otomatis **Online**
- [ ] Tekan tombol `IF` di Wokwi -> nomor tiket muncul di LCD + otomatis masuk real-time ke `/display` dan `/dashboard/admin/desk`
- [ ] Panggil tiket dari `/dashboard/admin/desk` -> `/display` berbunyi ding-dong + suara Google + kedip biru
- [ ] Stop simulasi Wokwi -> tunggu LWT Mosquitto -> cek `/dashboard/admin/status` otomatis kembali **Offline**
