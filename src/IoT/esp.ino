/*
 * FTI-SQMS Kiosk IoT (ESP32 - Wokwi)
 * Library Wokwi (tambahkan di libraries.txt):
 *   - LiquidCrystal I2C
 *   - PubSubClient
 *   - ArduinoJson
 */

#include <WiFi.h>
#include <HTTPClient.h>
#include <PubSubClient.h>
#include <ArduinoJson.h>
#include <Wire.h>
#include <LiquidCrystal_I2C.h>

// ================= KONFIGURASI JARINGAN & SERVER =================
const char *WIFI_SSID = "Wokwi-GUEST";
const char *WIFI_PASS = "";

// Ganti dengan URL devtunnel / domain VPS kamu (tanpa slash di akhir)
const char *API_BASE_URL = "https://your-devtunnel-url.asse.devtunnels.ms";
const char *API_KEY = "fti-sqms-iot-dev-key";
const char *DEVICE_CODE = "KIOSK-FTI";

// Ganti dengan IP VPS atau host TCP tunnel Mosquitto
const char *MQTT_HOST = "your-vps-ip-or-tunnel";
const int MQTT_PORT = 1883;
const char *MQTT_USER = "fti-sqms";
const char *MQTT_PASS = "your-mqtt-password";
const char *MQTT_TOPIC_STATUS = "fti-sqms/kiosk/KIOSK-FTI/status";

// ================= KONFIGURASI PIN =================
const int LED_MERAH = 23;
const int LED_HIJAU = 19;

const int TOMBOL_IF = 4;
const int TOMBOL_SI = 16;
const int TOMBOL_TEKKOM = 17;

const int BUZZER = 18;

LiquidCrystal_I2C lcd(0x27, 16, 2);
WiFiClient wifiClient;
PubSubClient mqttClient(wifiClient);

// ================= DEBOUNCE & TIMER =================
const unsigned long DEBOUNCE_MS = 40;
const unsigned long HEARTBEAT_INTERVAL_MS = 30000; // Kirim heartbeat tiap 30 detik
unsigned long lastHeartbeatMs = 0;

struct Tombol
{
    int pin;
    int pembacaanTerakhir;
    int statusStabil;
    unsigned long waktuPerubahan;
};

Tombol tombolIF = {TOMBOL_IF, HIGH, HIGH, 0};
Tombol tombolSI = {TOMBOL_SI, HIGH, HIGH, 0};
Tombol tombolTEKKOM = {TOMBOL_TEKKOM, HIGH, HIGH, 0};

// ================= HELPER TOMBOL & BUZZER =================
bool tombolBaruDitekan(Tombol &tombol)
{
    int pembacaan = digitalRead(tombol.pin);

    if (pembacaan != tombol.pembacaanTerakhir)
    {
        tombol.pembacaanTerakhir = pembacaan;
        tombol.waktuPerubahan = millis();
    }

    if (millis() - tombol.waktuPerubahan >= DEBOUNCE_MS)
    {
        if (pembacaan != tombol.statusStabil)
        {
            tombol.statusStabil = pembacaan;
            if (tombol.statusStabil == LOW)
            {
                return true;
            }
        }
    }

    return false;
}

void bunyikanBuzzer(unsigned int durasi)
{
    tone(BUZZER, 2000);
    delay(durasi);
    noTone(BUZZER);
}

void tampilkanLayarAwal()
{
    lcd.clear();
    lcd.setCursor(0, 0);
    lcd.print("SISTEM ANTREAN");
    lcd.setCursor(0, 1);
    lcd.print("Pilih: IF/SI/TK");
}

// ================= KONEKSI WI-FI & MQTT =================
void sambungkanWiFi()
{
    lcd.clear();
    lcd.setCursor(0, 0);
    lcd.print("Menghubungkan");
    lcd.setCursor(0, 1);
    lcd.print("Wi-Fi...");

    WiFi.begin(WIFI_SSID, WIFI_PASS);
    while (WiFi.status() != WL_CONNECTED)
    {
        delay(300);
        Serial.print(".");
    }
    Serial.println("\nWi-Fi terhubung!");
}

void kirimHeartbeat()
{
    const char *payload = "{\"deviceCode\":\"KIOSK-FTI\",\"status\":\"online\",\"firmware\":\"ESP32-Wokwi v1.0\"}";
    mqttClient.publish(MQTT_TOPIC_STATUS, payload, false);
    lastHeartbeatMs = millis();
    Serial.println("[MQTT] Heartbeat online terkirim.");
}

void pastikanMqttTerhubung()
{
    if (mqttClient.connected())
        return;

    // LWT (Last Will & Testament): otomatis dikirim Mosquitto jika ESP32 mati/putus mendadak
    const char *lwtPayload = "{\"deviceCode\":\"KIOSK-FTI\",\"status\":\"offline\"}";

    Serial.print("[MQTT] Menghubungkan ke broker...");
    if (mqttClient.connect(DEVICE_CODE, MQTT_USER, MQTT_PASS, MQTT_TOPIC_STATUS, 1, true, lwtPayload))
    {
        Serial.println(" terhubung!");
        kirimHeartbeat();
    }
    else
    {
        Serial.print(" gagal, rc=");
        Serial.println(mqttClient.state());
    }
}

// ================= REST API CETAK TIKET =================
void prosesAntrean(const char *departmentCode)
{
    digitalWrite(LED_HIJAU, LOW);
    digitalWrite(LED_MERAH, HIGH);

    lcd.clear();
    lcd.setCursor(0, 0);
    lcd.print("Memproses...");
    lcd.setCursor(0, 1);
    lcd.print(departmentCode);

    bunyikanBuzzer(100);

    if (WiFi.status() != WL_CONNECTED)
    {
        lcd.clear();
        lcd.setCursor(0, 0);
        lcd.print("Wi-Fi Terputus");
        delay(2000);
        tampilkanLayarAwal();
        digitalWrite(LED_MERAH, LOW);
        digitalWrite(LED_HIJAU, HIGH);
        return;
    }

    HTTPClient http;
    String url = String(API_BASE_URL) + "/api/v1/iot/tickets";
    http.begin(url);
    http.addHeader("Content-Type", "application/json");
    http.addHeader("X-API-Key", API_KEY);

    // Susun body JSON sesuai IssueTicketRequest di .NET
    String body = String("{\"departmentCode\":\"") + departmentCode + "\",\"deviceCode\":\"" + DEVICE_CODE + "\"}";
    int httpCode = http.POST(body);

    if (httpCode == 201)
    {
        String response = http.getString();
        StaticJsonDocument<512> doc;
        DeserializationError err = deserializeJson(doc, response);

        if (!err)
        {
            const char *ticketNumber = doc["ticketNumber"] | "---";
            int estMinutes = doc["estimatedWaitMinutes"] | 0;

            lcd.clear();
            lcd.setCursor(0, 0);
            lcd.print("No: ");
            lcd.print(ticketNumber);
            lcd.setCursor(0, 1);
            lcd.print("Est: ~");
            lcd.print(estMinutes);
            lcd.print(" menit");

            bunyikanBuzzer(200);
            Serial.printf("[REST] Tiket terbit: %s (~%d mnt)\n", ticketNumber, estMinutes);
        }
    }
    else
    {
        // Biasanya 400 Bad Request jika loket sedang Tutup
        lcd.clear();
        lcd.setCursor(0, 0);
        lcd.print("Gagal / Tutup");
        lcd.setCursor(0, 1);
        lcd.print("HTTP ");
        lcd.print(httpCode);
        Serial.printf("[REST] Gagal (%d): %s\n", httpCode, http.getString().c_str());
    }

    http.end();
    delay(3000);

    digitalWrite(LED_MERAH, LOW);
    digitalWrite(LED_HIJAU, HIGH);
    tampilkanLayarAwal();
}

// ================= SETUP & LOOP =================
void setup()
{
    Serial.begin(115200);

    pinMode(LED_MERAH, OUTPUT);
    pinMode(LED_HIJAU, OUTPUT);
    pinMode(BUZZER, OUTPUT);

    pinMode(TOMBOL_IF, INPUT_PULLUP);
    pinMode(TOMBOL_SI, INPUT_PULLUP);
    pinMode(TOMBOL_TEKKOM, INPUT_PULLUP);

    digitalWrite(LED_MERAH, HIGH);
    digitalWrite(LED_HIJAU, LOW);

    lcd.init();
    lcd.backlight();

    sambungkanWiFi();

    mqttClient.setServer(MQTT_HOST, MQTT_PORT);
    pastikanMqttTerhubung();

    digitalWrite(LED_MERAH, LOW);
    digitalWrite(LED_HIJAU, HIGH);
    tampilkanLayarAwal();
}

void loop()
{
    // Jaga koneksi MQTT & kirim heartbeat tiap 30 detik
    if (WiFi.status() == WL_CONNECTED)
    {
        if (!mqttClient.connected())
        {
            pastikanMqttTerhubung();
        }
        else
        {
            mqttClient.loop();
            if (millis() - lastHeartbeatMs >= HEARTBEAT_INTERVAL_MS)
            {
                kirimHeartbeat();
            }
        }
    }

    // Cek 3 tombol fisik prodi
    if (tombolBaruDitekan(tombolIF))
    {
        prosesAntrean("IF");
    }
    else if (tombolBaruDitekan(tombolSI))
    {
        prosesAntrean("SI");
    }
    else if (tombolBaruDitekan(tombolTEKKOM))
    {
        prosesAntrean("TEKKOM");
    }
}
