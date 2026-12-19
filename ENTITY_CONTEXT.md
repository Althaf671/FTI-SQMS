# FTI-SQMS — Entity & Data Model Context

Dokumen ini merangkum seluruh entitas domain (`Modules/*`) dan entitas infrastruktur (`Infrastructures/*`) pada proyek **FTI-SQMS** (ASP.NET Core Modular Monolith + PostgreSQL + EF Core + IoT/MQTT + AI/ML ringan).

## Konvensi Umum Domain
- **Light DDD tanpa Aggregate Root:** Relasi antar-entitas memakai **Foreign Key (`string` ULID)** tanpa navigation collection besar di parent agar query tetap ringan.
- **Base Entity:** Seluruh entitas domain mewarisi `EntityBase` (`string Id` berbasis ULID, `CreatedAt`, `UpdatedAt`, `MarkAsUpdated()`).
- **Return Pattern:** Factory `Create(...)` dan method behavior mengembalikan `Result<T>` / `Result` (termasuk `Result.Idempotance` untuk operasi idempoten).
- **Auth & Data Scoping:** Role `SuperAdmin` (Dekanat, bypass lintas prodi) dan `Admin` (Admin Prodi dengan claim `department_code`: `IF`, `SI`, `TEKKOM`, diakses via `IUserContext.DepartmentCode`).

---

## 1. Entitas Domain (`src/Web/Modules/`)

### A. Modul `Departments` (`Modules/Departments/Domain/`)
1. **`Department`**
   - **Peran:** Master data program studi di FTI UNAND (`IF`, `SI`, `TEKKOM`) yang memisahkan jalur antrean & prefix nomor tiket (`IF-001`, `SI-001`, `TEKKOM-001`).
   - **Field inti:** `Code` (uppercase, unique, immutable), `Name`, `TicketPrefix` (fallback ke `Code`), `IsActive`.
   - **Behavior:** `Create`, `Rename`, `ChangeTicketPrefix`, `Activate`, `Deactivate`.
2. **`ServiceDesk`**
   - **Peran:** Representasi loket fisik admin prodi (mis. `LOKET-IF-1`) dan status operasionalnya secara real-time di TV `/Display` & Dashboard.
   - **Field inti:** `DepartmentId` (FK), `Code` (uppercase, unique), `Name`, `DeskStatus` (`Closed` | `Open` | `Paused`), `AssignedAdminUserId` (FK opsional ke `ApplicationUser`).
   - **Behavior:** `Create`, `Rename`, `AssignAdmin(string?)` (menerima `null` untuk unassign), `Open`, `Pause` (hanya valid jika tidak `Closed`), `Close`.

### B. Modul `Queues` (`Modules/Queues/Domain/`)
3. **`QueueSession`**
   - **Peran:** Wadah antrean harian per prodi (normalnya 1 hari = 3 sesi: IF, SI, TEKKOM). Menjamin nomor urut *sequential* dan reset otomatis ke `001` tiap tanggal baru.
   - **Field inti:** `DepartmentId` (FK), `ServiceDate` (`DateOnly`), `LastSequenceNumber` (`int`), `SessionStatus` (`Open` | `Close`), `OpenedAt`, `ClosedAt`.
   - **Behavior:** `Create`, `NextSequence()`, `Close()`, `SetCloseTime()`, `ReOpen()`.
   - **Konsistensi:** Unique index `(DepartmentId, ServiceDate)` + PostgreSQL `xmin` concurrency token.
4. **`QueueTicket`**
   - **Peran:** Tiket antrean individual mahasiswa (seperti struk bank) sekaligus sumber data utama analitik & ML ringan (prediksi waktu tunggu vs aktual).
   - **Field inti:** `QueueSessionId` (FK), `DepartmentId` (FK), `TicketNumber` (`IF-001`), `SequenceNumber`, `TicketStatus` (`Waiting` | `Called` | `Serving` | `Skipped` | `Completed` | `Cancelled`), `SourceChannel` (`KioskIoT` | `WebSimulation` | `WalkIn`), `ServiceCategory`, `EstimatedWaitMinutes` (prediksi ML), `RecallCount`, timestamps (`IssuedAt`, `CalledAt`, `StartedAt`, `CompletedAt`), FK opsional (`KioskDeviceId`, `ServiceDeskId`, `CalledByUserId`).
   - **Behavior:** `Create`, `Call`, `Recall`, `StartServing`, `Complete` (valid dari `Called`/`Serving`), `Skip`, `Cancel`.
   - **Konsistensi:** Unique index `(QueueSessionId, SequenceNumber)` + PostgreSQL `xmin` concurrency token.

### C. Modul `Devices` (`Modules/Devices/Domain/`)
5. **`KioskDevice`**
   - **Peran:** Representasi mesin Kiosk IoT (1 ESP32 + 3 tombol fisik IF/SI/TEKKOM + LCD konfirmasi) maupun simulator/mockup digital (mis. Wokwi).
   - **Field inti:** `DeviceCode` (uppercase, unique, immutable), `Name`, `Location`, `IsSimulated` (`bool`), `Status` (`Offline` | `Online`), `LastHeartbeatAt`, `MetadataJson`.
   - **Behavior:** `Create`, `UpdateDetails`, `RecordHeartbeat`, `MarkOffline`.
   - **Integrasi:** REST `POST /api/v1/iot/tickets` (ambil nomor) + MQTT `fti-sqms/kiosk/{deviceCode}/status` (*heartbeat* & LWT).

---

## 2. Entitas Infrastruktur (`src/Web/Infrastructures/`)

1. **`ApplicationUser`** (`Infrastructures/Identity/`) — Akun user ASP.NET Core Identity (`SuperAdmin`, `Admin` Prodi dengan claim `department_code`, `Vendor`). Terhubung sebagai FK opsional pada `ServiceDesk.AssignedAdminUserId` dan `QueueTicket.CalledByUserId`.
2. **`UserSession`** (`Infrastructures/Identity/`) — Pelacakan sesi login aktif per `ApplicationUser` (`1 : N`, `Cascade`).
3. **`AuditLog`** (`Infrastructures/Auditing/`) — Audit trail *append-only* bersifat *polymorphic* (`EntityType`, `EntityId`, `Action`, `ActorUserId`, `PreviousValues`, `NewValues`, `Description`, `IpAddress`, `OccurredOn`). **Menggantikan `QueueTransitionLog`** agar tidak ada tabel duplikat.
4. **`OutboxMessage`** (`Infrastructures/Outbox/`) — Tabel outbox standalone untuk pengiriman event asinkron internal.
5. **`FeatureFlag`** (`Infrastructures/FeatureFlags/`) — Tabel toggle fitur aplikasi standalone.

---

## 3. Relasi & Kardinalitas

| Parent (One) | Child (Many) | Kardinalitas | Foreign Key | Delete Behavior |
|---|---|---|---|---|
| `Department` | `ServiceDesk` | `1 : N` | `ServiceDesk.DepartmentId` | `Restrict` |
| `Department` | `QueueSession` | `1 : N` | `QueueSession.DepartmentId` | `Restrict` |
| `Department` | `QueueTicket` | `1 : N` | `QueueTicket.DepartmentId` | `Restrict` |
| `QueueSession` | `QueueTicket` | `1 : N` | `QueueTicket.QueueSessionId` | `Restrict` |
| `ServiceDesk` | `QueueTicket` | `0..1 : N` | `QueueTicket.ServiceDeskId` | `SetNull` |
| `KioskDevice` | `QueueTicket` | `0..1 : N` | `QueueTicket.KioskDeviceId` | `SetNull` |
| `ApplicationUser` | `ServiceDesk` | `0..1 : N` | `ServiceDesk.AssignedAdminUserId` | `SetNull` |
| `ApplicationUser` | `QueueTicket` | `0..1 : N` | `QueueTicket.CalledByUserId` | `SetNull` |
| `ApplicationUser` | `UserSession` | `1 : N` | `UserSession.UserId` | `Cascade` |

---

## 4. ERD (Mermaid)

```mermaid
erDiagram
    Department ||--o{ ServiceDesk : "has"
    Department ||--o{ QueueSession : "has daily"
    Department ||--o{ QueueTicket : "owns"
    QueueSession ||--o{ QueueTicket : "contains"
    ServiceDesk |o--o{ QueueTicket : "serves"
    KioskDevice |o--o{ QueueTicket : "issues"
    ApplicationUser |o--o{ ServiceDesk : "assigned to"
    ApplicationUser |o--o{ QueueTicket : "calls"
    ApplicationUser ||--o{ UserSession : "has"
```
