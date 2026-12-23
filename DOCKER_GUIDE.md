# Panduan Resmi Docker Containerization & Deployment
## TaskWorker Pro (TrackerKerja Modern)

> **Versi Rilis:** v4.9 (Resumable Checkpoint Sync, Client Invoice `Sent` Notifications & Read-Only View, & Updated SIT/UAT QA Suite Edition)  
> **Terakhir Diperbarui:** 23 Desember 2026  
> **Target Infrastruktur:** Docker Engine 24+, Docker Compose v2, Linux/Windows Host (Bridge Network)

Panduan ini mendokumentasikan tata cara kontainerisasi, konfigurasi Docker Compose, persistent volumes, environment variables, dan pemeliharaan produksi untuk aplikasi **TaskWorker Pro**.

---

## 1. Arsitektur Kontainer

Sistem dijalankan dalam arsitektur multi-container yang terisolasi dalam satu bridge network (`tracker_network`):

```
                        [ Pengguna / Peramban ]
                                   │
               ┌───────────────────┴───────────────────┐
               ▼ (Port 3005)                           ▼ (Port 5010)
     ┌───────────────────────┐               ┌───────────────────────┐
     │  trackerkerja_frontend │               │  trackerkerja_backend │
     │   (Next.js 16 Turbo)  │──────────────▶│ (ASP.NET Core 8 API)  │
     └───────────────────────┘               └───────────────────────┘
                                                         │
                                                         ▼ (Port 5571)
                                             ┌───────────────────────┐
                                             │  trackerkerja_postgres│
                                             │   (PostgreSQL 16 DB)  │
                                             └───────────────────────┘
                                                         │
                                             ┌───────────────────────┐
                                             │   Persistent Volumes  │
                                             │ (pgdata, uploads_vol) │
                                             └───────────────────────┘
```

### Rincian Layanan Kontainer
| Layanan Kontainer | Image / Dockerfile | Port Internal | Port Eksternal | Persistent Volume |
|:---|:---|:---:|:---:|:---|
| **`postgres`** | `postgres:16-alpine` | `5571` | `5571` | `pgdata:/var/lib/postgresql/data` |
| **`backend`** | Multi-Stage .NET 8 SDK & ASP.NET Runtime | `5010` | `5010` | `backend_uploads:/app/uploads` |
| **`frontend`** | Multi-Stage Node.js 20 Alpine & Standalone Next.js | `3005` | `3005` | — |

---

## 2. Multi-Stage Build Specification

### Backend Dockerfile (`backend/src/TrackerKerja.WebApi/Dockerfile`)
1. **Build Stage (`mcr.microsoft.com/dotnet/sdk:8.0`)**:
   - Mengisolasi dependensi NuGet dan melakukan restore cache.
   - Mengompilasi assembly dalam mode Release (`-c Release -o /app/publish`).
2. **Runtime Stage (`mcr.microsoft.com/dotnet/aspnet:8.0`)**:
   - Image minimalis, aman dari eksploitasi build toolchain.
   - Binding port: `http://+:5010`.

### Frontend Dockerfile (`frontend/Dockerfile`)
1. **Dependencies Stage (`node:20-alpine`)**:
   - Instalasi paket via `npm ci`.
2. **Build Stage (`node:20-alpine`)**:
   - Injeksi build arguments `NEXT_PUBLIC_API_BASE_URL=http://localhost:5010/api`.
   - Kompilasi Turbopack static & server components.
3. **Runner Stage (`node:20-alpine`)**:
   - Menjalankan Next.js dalam mode standalone tanpa overhead dev dependencies.

---

## 3. Konfigurasi Docker Compose & Variabel Lingkungan

Berkas konfigurasi utama: [`docker-compose.yml`](docker-compose.yml)

### Variabel Lingkungan Penting
```env
# Backend Environment
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://+:5010
ConnectionStrings__DefaultConnection=Host=postgres;Port=5571;Database=trackerkerja_db;Username=tracker_admin;Password=TrackerSecurePassword2026!;Maximum Pool Size=100;Minimum Pool Size=10;
JwtSettings__SecretKey=SUPER_SECRET_KEY_FOR_TRACKER_KERJA_2026_MINIMUM_32_BYTES_STRONG!
JwtSettings__Issuer=https://api.trackerkerja.local
JwtSettings__Audience=https://app.trackerkerja.local
CorsSettings__AllowedOrigins__0=http://localhost:3005
CorsSettings__AllowedOrigins__1=http://frontend:3005

# Frontend Environment
NODE_ENV=production
PORT=3005
NEXT_PUBLIC_API_BASE_URL=http://localhost:5010/api
```

---

## 4. Cara Menjalankan Aplikasi

### Metode 1: Menggunakan PowerShell Script Helper (Direkomendasikan di Windows)
Tersedia helper script [`docker-run.ps1`](docker-run.ps1):

```powershell
# Menjalankan kontainer di latar belakang
.\docker-run.ps1 up

# Memeriksa status kontainer dan kesehatan koneksi database
.\docker-run.ps1 init-data

# Melihat live log kontainer
.\docker-run.ps1 logs

# Memeriksa status container dan port
.\docker-run.ps1 status

# Menghentikan kontainer
.\docker-run.ps1 down

# Merestart seluruh layanan
.\docker-run.ps1 restart
```

### Metode 2: Menggunakan Perintah Standar Docker CLI
```bash
# 1. Build dan jalankan seluruh container
docker compose up -d --build

# 2. Cek status container
docker compose ps

# 3. Pantau log backend
docker compose logs -f backend

# 4. Hentikan container
docker compose down
```

---

## 5. Prosedur Pencadangan (Backup) & Pemulihan (Restore) Database

### Pencadangan Database (Backup)
```bash
docker exec -t trackerkerja_postgres pg_dump -U tracker_admin -d trackerkerja_db -F c -b -v -f /tmp/backup_trackerkerja.dump
docker cp trackerkerja_postgres:/tmp/backup_trackerkerja.dump ./backup_$(date +%Y%m%d).dump
```

### Pemulihan Database (Restore)
```bash
docker cp ./backup_file.dump trackerkerja_postgres:/tmp/restore_target.dump
docker exec -t trackerkerja_postgres pg_restore -U tracker_admin -d trackerkerja_db -v --clean /tmp/restore_target.dump
```

---

## 6. Prosedur Shrink / Kompaksi Basis Data Pasca Operasi
Untuk memulihkan ruang penyimpanan disk pasca pembersihan data skala besar (Purge), Administrator dapat:
1. Mengakses menu **Konfigurasi > Pemeliharaan Data > Bagian 4 (Kompaksi Basis Data)** pada Frontend UI.
2. Mengeklik tombol **Jalankan Kompaksi (VACUUM)**, atau memanggil endpoint API:
   ```http
   POST /api/settings/maintenance/shrink
   Authorization: Bearer <TOKEN_ADMIN>
   ```
Sistem secara otomatis mengeksekusi instruksi `VACUUM ANALYZE` pada PostgreSQL atau `VACUUM` pada SQLite dan merekam ruang penyimpanan yang berhasil dioptimalkan.

---

## 7. Deploy Produksi di VPS (Nginx / aaPanel)

Gunakan `docker-compose.prod.yml`: semua port hanya di-bind ke `127.0.0.1`, secret dibaca dari `.env`, dan frontend di-build dengan `NEXT_PUBLIC_API_BASE_URL=/api` sehingga browser memanggil backend lewat domain/IP yang sama.

### 7.1 Menjalankan Deployment Bersih (Clean Deployment)
```bash
# 1. Update ke branch modern terbaru
git checkout modern && git pull origin modern

# 2. Siapkan file .env (jika menggunakan docker-compose.prod.yml)
cp -n .env.example .env

# 3. Deployment Bersih (Rekomendasi Utama: Reset volume lama agar skema & seed otomatis terpasang)
docker compose down -v
docker compose up -d --build

# 4. Periksa status seluruh kontainer
docker compose ps

# 5. Jika container sudah berjalan dan Anda ingin menyuntikkan data seed tanpa mereset volume database:
docker compose exec -T postgres psql -U tracker_admin -d trackerkerja_db < database/init/02_init_seed.sql
docker compose exec -T postgres psql -U tracker_admin -d trackerkerja_db < database/init/03_demo_seed.sql
# Atau eksekusi seeder otomatis via endpoint backend:
curl -X POST http://localhost:5010/api/configuration/status/seed
```
> **Catatan Kredensial Default Setelah Seeding**:
> - **Admin 1**: `admin@trackerkerja.com` | Sandi: `AdminSecure@2026!!` | Perusahaan: PT Elistec Teknologi (ID: 1)
> - **Admin 2**: `admin@trackerkerja.local` | Sandi: `AdminSecurePassword2026!` | Perusahaan: MaktabIT Technology (ID: 4)

### 7.2 Routing Nginx / Reverse Proxy aaPanel
| Path | Tujuan | Catatan |
|:---|:---|:---|
| `/` | `http://127.0.0.1:3005` | Frontend Next.js (`FRONTEND_PORT`) |
| `/api` | `http://127.0.0.1:5010` | REST API (otomatis di-proxy via Next.js rewrites) |
| `/hubs` | `http://127.0.0.1:5010` | SignalR, butuh header WebSocket |
| `/uploads` | `http://127.0.0.1:5010` | Berkas unggahan |
| `/swagger` | `http://127.0.0.1:5010` | Swagger REST API Documentation & OpenAPI Spec |

Di aaPanel: **Site → Reverse proxy**, buat satu proxy per baris tabel di atas (Target URL tanpa `/` di akhir, Sent Domain `$host`). Lalu di tab **Config** tambahkan di dalam blok `server { }`:
```nginx
    client_max_body_size 500m;
    proxy_read_timeout 300s;
    proxy_connect_timeout 300s;
    proxy_send_timeout 300s;
    # Opsional: tutup endpoint sinkronisasi jika fitur sync antar instance tidak dipakai
    if ($uri ~* "^/api/sync") { return 403; }
```
Untuk proxy `/hubs` pastikan terdapat:
```nginx
proxy_http_version 1.1;
proxy_set_header Upgrade $http_upgrade;
proxy_set_header Connection "upgrade";
```

### 7.3 Sinkronisasi Antar Instance
Endpoint `/api/sync/*` yang bisa diakses tanpa login hanya menerima `SYNC_API_KEY` dari `.env` atau kunci di tabel `SystemSettings`. Kunci lama yang pernah ter-commit (`TK-SYNC-...` dan `TRACKERKERJA_SYNC_SECRET_DEFAULT_2026`) selalu ditolak. Kosongkan `SYNC_API_KEY` untuk menonaktifkan akses sync via API key.


### 7.4 Impor Paket Sinkronisasi via CLI Server & Auto-Split Download (> 200 MB)
- **Impor Langsung dari Server Induk via CLI (5 Parameter Wajib Otorisasi Admin)**:
  - Linux / macOS / Docker Host:
    ```bash
    ./import-cli.sh \
      --token "TOKEN_SINKRONISASI_ATAU_JWT" \
      --admin-password "PASSWORD_ADMIN" \
      --host "https://tracker.saidilmuna.space" \
      --ssl true \
      --clean false \
      --docker trackerkerja_backend
    ```
    *(Atau jalankan `./import-cli.sh --remote --docker trackerkerja_backend` untuk prompt interaktif 5 parameter di terminal).*
  - Windows PowerShell:
    ```powershell
    .\import-cli.ps1 `
      -Token "TOKEN_SINKRONISASI_ATAU_JWT" `
      -AdminPassword "PASSWORD_ADMIN" `
      -HostUrl "https://tracker.saidilmuna.space" `
      -Ssl true `
      -Clean false
    ```
    *(Atau jalankan `.\import-cli.ps1 -Remote` untuk prompt interaktif).*
- **Impor Paket File Lokal (`.ZIP` / `.SQL`) via Terminal Server / Docker**:
  - Linux / macOS / Docker Host:
    ```bash
    ./import-cli.sh /path/to/trackerkerja_sync_package.zip --clean false --docker trackerkerja_backend
    ```
  - Windows PowerShell:
    ```powershell
    .\import-cli.ps1 -File "C:\path\to\trackerkerja_sync_package.zip" -Clean false
    ```
- **Auto-Split Download Paket Ekspor > 200 MB & Auto-Batching Sinkronisasi**:
  - Jika hasil ekspor `.ZIP` atau `.SQL` dari menu Konfigurasi melebihi **200 MB**, backend otomatis memecahnya menjadi partisi **100 MB** (`POST /api/sync/export/prepare` & `GET /api/sync/export/part/{token}/{partNumber}`) agar aman melewati reverse proxy dan batas browser.
  - Pengiriman sinkronisasi (*Push/Import*) berskala besar otomatis dipartisi oleh `SyncBatchPlanner` berdasarkan domain data & jendela waktu bulanan (`yyyy-MM`) serta *chunked binary upload* `20 MB` (`POST /api/sync/receive-file-chunk`), sehingga bebas dari error batas serialisasi JSON > 289 MB.
  - Progres setiap batch disimpan otomatis di volume `backend_uploads/.sync-checkpoints` (`SyncCheckpointStore`); bila gagal di tengah jalan, percobaan berikutnya cukup melanjutkan bagian yang belum terimport (`GET/DELETE /api/sync/checkpoints`).
- **Pembersihan Data Parsial per Perusahaan (`RESET-PARTIAL-<COMPANY ALIAS>`)**:
  - Untuk mereset data operasional satu perusahaan yang memiliki task tanpa mengganggu perusahaan lain di dalam container produksi (tanpa perlu eksport/import ulang perusahaan yang di-*maintain*), buka `/configuration` → tab **Pemeliharaan Data**, pilih perusahaan ber-task pada **Opsi 2**, dan konfirmasi dengan `RESET-PARTIAL-<COMPANY ALIAS>` (atau gunakan `RESET-TOTAL` untuk reset menyeluruh).
- **Catatan Deploy Docker & Seed Terbaru**:
  - PostgreSQL menjalankan skrip di `./database/init` (`01_init_schema.sql`, `sync_data.sql`, dst.) secara otomatis saat volume `pgdata` masih kosong (deploy baru). Jika Anda men-deploy pada server yang sudah memiliki volume `pgdata` lama, jalankan `./import-cli.sh trackerkerja_sync_package_1796995184847.zip --docker trackerkerja_backend` (atau rekreasi volume `pgdata` pada deploy fresh) agar database dan volume `backend_uploads` ikut diperbarui.