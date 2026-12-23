# Standar Operasional Prosedur (SOP) Quality Assurance (QA), SIT & UAT
## Work Tracker Pro (TrackerKerja Modern) — v4.10

> **Versi Dokumen**: v4.10 (SIT & UAT Ready Edition)  
> **Terakhir Diperbarui**: 23 Desember 2026  
> **Basis Sistem**: Next.js 16 (Frontend) · ASP.NET Core 8.0 Web API · PostgreSQL 16 / SQLite · SignalR  
> **Unit Test Backend**: 58 file test / 399 `[Fact]` & `[Theory]` test cases

Dokumen ini memuat standar operasional jaminan mutu, daftar modul sistem terbaru, skenario **SIT (System Integration Testing)**, skenario **UAT (User Acceptance Testing)**, taksonomi tingkat keparahan cacat (*defect severity*), dan template *sign-off* rilis aplikasi **Work Tracker Pro (TrackerKerja Modern)**.

> **Catatan Audit Folder `QA/`**: Versi sebelumnya (19 Oktober 2026, v2.0-Modern) hanya mencakup 19 modul lama dan belum memuat modul Invoice/Pembayaran, DMS, Issue Ticketing, Messages, Sharing Proyek Client, Preferensi Notifikasi, Pre-Sync Compare, Auto-Batch/Auto-Split 100 MB, CLI Import Server Induk, Ekspor Excel 6 kolom lengkap, maupun Purge Parsial `RESET-PARTIAL-<COMPANY ALIAS>`. Dokumen ini beserta [`sanity_test_runner.py`](./sanity_test_runner.py) telah diperbarui penuh ke kondisi sistem **v4.8**.

---

## 1. Konvensi Penamaan Test Case & Daftar 26 Modul Sistem

Format baku penomoran pengujian:
$$\mathbf{TC\text{-}[KODE\_MODUL]\text{-}[NOMOR\_URUT]}$$
(Tambahkan prefiks `SIT-` untuk uji integrasi antar layanan/API/DB dan `UAT-` untuk uji penerimaan pengguna akhir.)

| No | Kode Modul | Nama Modul | Lingkup Pengujian v4.8 |
|:---:|:---|:---|:---|
| 1 | `AUTH` | Autentikasi, Sesi & Profil | Login, Register Kode Perusahaan, Approval Admin, Auto-Logout 1 jam, Profil Karir (`/profile/career`), Cover Panoramik |
| 2 | `TENANT` | Multi-Tenancy & Matriks Modul | Isolasi `CompanyId`, `GET /api/companies/module-matrix`, `storage-quota`, default `MaktabIT Technology` |
| 3 | `PROJ` | Proyek & Sharing Client | CRUD Proyek, Budget/Burn Rate, Bulk Assign, **Sharing ke Perusahaan Client** (`/projects/share-targets`, `PUT /api/projects/{id}/share`) |
| 4 | `TASK` | Tugas, Sub-Tugas & Duplikasi | WBS Parenting, Durasi Sesuai Jam Kerja (`duration-preview`), **Cek Duplikasi** (`/tasks/duplicates`), Unified Save |
| 5 | `KANBAN` | Kanban Board Interaktif | Drag-and-drop status, **warna kartu selaras tema aktif** (light/dark) |
| 6 | `TIME` | Timesheet & Multi-Timer | Parallel Timer, Floating Bar, Log Manual, Cut-off periode, **Chart Tim PM** di Dashboard |
| 7 | `ATTEND` | Presensi & Jadwal Kerja | Clock-in/out WFO/WFH, **Jadwal default 08:00–17:00 & Randomisasi jam** (`/attendances/work-schedule`), Rekonsiliasi |
| 8 | `NOTE` | Catatan & Multi-Attachment | Editor WYSIWYG, Pin Note, relasi tugas, multi-upload terisolasi perusahaan |
| 9 | `EXCEL` | Impor/Ekspor Excel ClosedXML | **Progress Bar impor**, rekonsiliasi duplikat file, ekspor Standar `Task Tracker v2` (26 kolom) & `ARMS` lengkap 6 kolom (`start_date`, `jenis_task`, `module_name`, `complete_date`, `kendala`, `solusi`) |
| 10 | `TEAM` | Direktori Tim & Keanggotaan | Approval user baru, status `CanLogin`, grouping perusahaan admin, hapus akun |
| 11 | `CAL` | Kalender Tugas Interaktif | Month/Week/Day/Agenda, filter berbasis peran (RBAC scoping) |
| 12 | `DEV` | Developer Tools | SQL Beautifier (15+ dialek), JSON Formatter/Validator, **Simpan hasil format ke Catatan Kerja (`WorkNote`)** |
| 13 | `AUDIT` | Audit Trail Eksekutif | Log aktivitas sistem (`/audit-trail`, tab Audit dihapus dari `/configuration`), chart CRUD |
| 14 | `MASTER` | Master Data & Pengaturan | Prioritas, Status, Milestone, Kategori, **Master Hari Libur** (refresh instan), Master Clients, Branding Lottie Login |
| 15 | `GAME` | Gamifikasi & Reward Store | Daily Check-in, Reset Streak 2 hari, syarat login bulanan 22 hari, nilai tukar dinamis, **Admin hapus katalog hadiah** |
| 16 | `NOTIF` | Notifikasi & Preferensi | Pusat Notifikasi (`/notifications`), Broadcast Admin, status *read/delete* persisten, **Preferensi Notifikasi** (`/profile/notification`) |
| 17 | `SYNC` | Multi-Instance Sync & CLI | **Pre-Sync Compare** (termasuk baris Invoice/Item/Payment/Master Item), **Background ZIP Import** + toast persisten, **Auto-Split 100 MB** (`> 200 MB`), **Auto-Batching** anti-overflow JSON + chunk 20 MB, **CLI Import Server Induk** (5 param) |
| 18 | `THEME` | Tema & Font Engine | 40 Tema dinamis, Light/Dark mode, 5 Google Fonts |
| 19 | `API` | REST API & Swagger | OpenAPI 3.0 `/swagger`, JWT Bearer Authorization |
| 20 | `INV` | Invoice & Penagihan | CRUD Invoice (`/invoices`, akses URL langsung), cetak PDF A4, **Master Rincian Item Invoice** (`/invoices/items`) |
| 21 | `PAY` | Pembayaran & Kas Masuk | Pencatatan pembayaran (`/invoices/payments`), 4 KPI kas masuk, metode `CASH/BANK TRANSFER/CREDIT/OTHERS`, ekspor |
| 22 | `DMS` | Dokumen Perusahaan | Upload/preview/download (`/documents`), validasi **kuota penyimpanan perusahaan** & batas ukuran file |
| 23 | `TICKET` | Issue Ticketing | Pelaporan isu proyek (`/issues`), komentar berulir, status penyelesaian |
| 24 | `MSG` | Pesan Internal / Chat | Kontak, percakapan, badge pesan belum dibaca, batas ukuran lampiran (`upload-limit`) |
| 25 | `PURGE` | Pemeliharaan & Purge Data | **`RESET-TOTAL`**, **`RESET-PARTIAL-<COMPANY ALIAS>`** (hanya perusahaan ber-task), `KONFIRMASI` modular, & **VACUUM** |
| 26 | `GUIDE` | User Guide In-App | Halaman `/guide` (**18 Bab v4.8**) & Modal Panduan `?` (v4.8) |

---

## 2. Matriks Skenario SIT (System Integration Testing)

Fokus SIT: integrasi **Frontend ↔ API ↔ PostgreSQL/SQLite ↔ SignalR ↔ Background Service ↔ File Storage ↔ CLI**.

| ID | Modul | Skenario Integrasi | Langkah & Endpoint Utama | Hasil Diharapkan (Expected) |
|:---|:---|:---|:---|:---|
| `SIT-AUTH-01` | `AUTH` | Login JWT, Security Alert & Profil Karir | `POST /api/auth/login` → `PUT /api/profile/details` (dengan `Careers` & `Skills`, kolom `Position` kosong) | JWT terbit, notifikasi kategori `Security` terkirim (jika preferensi aktif), riwayat karir tersimpan tanpa error sequence PostgreSQL. |
| `SIT-TENANT-01` | `TENANT` | Isolasi Tenant & Matriks Modul | Akses data perusahaan A dengan user perusahaan B (`GET /api/projects`, `/api/tasks`, `/api/invoices`) | Data lintas perusahaan tidak bocor (`403` / terfilter); perubahan `PUT /api/companies/module-matrix` langsung tercermin. |
| `SIT-PROJ-01` | `PROJ` | Sharing Proyek Lintas Perusahaan Client | Admin pemilik panggil `GET /api/projects/share-targets` → `PUT /api/projects/{id}/share` dengan `targetUserIds` | User perusahaan client yang berstatus `CanLogin` menerima notifikasi dan dapat membaca `GET /api/projects/{id}` & `/tasks` (*read-only*); perusahaan lain tetap `403`. |
| `SIT-TASK-01` | `TASK` | Durasi Kerja Sesuai Jam Kerja | Aktifkan `TaskDurationAlignWithWorkingHours` di `/api/settings` → `GET /api/tasks/duration-preview` → `POST /api/tasks/{id}/duration` | Rentang waktu sesi ditempatkan di dalam jam kerja pengguna (default `08:00–17:00`); saat dimatikan, dimulai dari waktu saat ini. |
| `SIT-TASK-02` | `TASK` | Deteksi & Pembersihan Duplikasi Tugas | `GET /api/tasks/duplicates` → `POST /api/tasks/duplicates/cleanup` | Kelompok tugas duplikat terdeteksi; saat dibersihkan, sesi kerja, catatan, dan subtugas ter-*re-link* ke tugas induk tanpa kehilangan data. |
| `SIT-ATTEND-01` | `ATTEND` | Jadwal & Randomisasi Presensi | `GET/PUT /api/attendances/work-schedule` → `GET /api/attendances/today` | Default `08:00–17:00`; pengubahan jadwal & toggle randomisasi tersimpan dan dipakai saat presensi otomatis dibuat dari tugas. |
| `SIT-EXCEL-01` | `EXCEL` | Impor Excel Rekonsiliasi & Re-Export 6 Kolom | `POST /api/tasks/import/preview` → `commit` → `GET /api/tasks/export` (Standar & ARMS) | Preview menampilkan duplikat file & selisih baris; tugas berjudul sama di proyek berbeda tidak saling menimpa; hasil ekspor mengisi `start_date`, `jenis_task`, `module_name`, `complete_date`, `kendala`, dan `solusi`. |
| `SIT-NOTIF-01` | `NOTIF` | Preferensi Notifikasi & Persistensi Read/Delete | `PUT /api/profile/notification-preferences` (matikan `deadline-reminder` / `announcement-modal`) → `GET /api/notifications` → `PUT /{id}/read` → `DELETE /{id}` | Notifikasi yang dimatikan tidak terkirim; notifikasi yang dibaca/dihapus **tidak muncul kembali** sebagai *unread* setelah reload. |
| `SIT-INV-01` | `INV`/`PAY` | Siklus Invoice → Master Item → Pembayaran | `POST /api/invoices/items` → `POST /api/invoices` → `POST /api/invoices/payments` → `GET /api/invoices/summary` | Total invoice & sisa tagihan akurat, KPI kas masuk di `/api/invoices/payments` terbarui seketika. |
| `SIT-INV-02` | `INV`/`NOTIF` | Notifikasi Invoice `Sent` & Akses Baca Client | `PATCH /api/invoices/{id}/status` (`Sent`) → cek `GET /api/notifications` user client → `GET /api/invoices/{id}` (non-PM client) | Semua user aktif perusahaan client menerima notifikasi (tautan `/invoices?viewInvoiceId={id}`); client dapat membaca mode *read-only* (`isReceivedFromOtherCompany = true`), `Draft` & ubah status tetap `403`. |
| `SIT-DMS-01` | `DMS` | Upload Dokumen & Validasi Kuota Storage | `GET /api/companies/storage-quota` → `POST /api/documents/upload` (uji di bawah & di atas batas) | File valid tersimpan dan kuota terakumulasi; file melebihi batas/kuota ditolak dengan pesan jelas. |
| `SIT-DEV-01` | `DEV`/`NOTE` | Format SQL/JSON → Simpan ke `WorkNote` | `POST /api/dev-tools/json/format` & `/sql/format` → simpan catatan → `GET /api/notes` | Catatan baru tersimpan di DB (tanpa bentrok ID sequence PostgreSQL) dan dapat dibuka kembali di `/notes`. |
| `SIT-MASTER-01` | `MASTER` | Master Hari Libur Lintas Perusahaan | `POST /api/master-data/holidays` → `GET /api/master-data/holidays` | Data hari libur baru langsung muncul di respons & grid UI tanpa perlu reload manual. |
| `SIT-GAME-01` | `GAME` | Hapus Katalog Hadiah oleh Admin | `POST /api/gamification/admin/rewards` → `DELETE /api/gamification/admin/rewards/{id}` | Item hadiah terhapus bersih oleh Administrator dan tidak lagi tampil di Reward Store. |
| `SIT-SYNC-01` | `SYNC` | Pre-Sync Compare & Auto-Split Export > 200 MB | `POST /api/sync/compare` → `POST /api/sync/export-prepare` → `GET /api/sync/export-part/{exportId}/{partNumber}` | `compare` menampilkan baris **Invoice, Item Invoice, Pembayaran Invoice, & Master Item Invoice**; ekspor > 200 MB otomatis terpecah per **100 MB**. |
| `SIT-SYNC-02` | `SYNC` | Auto-Batching Anti-Overflow JSON & Chunk 20 MB | Push/Import dataset besar melalui `SyncBatchPlanner` & `POST /api/sync/receive-file-chunk` | Tidak terjadi error `The JSON value of length ... is too large`; batch terbagi per tier domain & bulan `yyyy-MM` dan lampiran terkirim per chunk 20 MB. |
| `SIT-SYNC-03` | `SYNC` | CLI Import dari Server Induk (5 Parameter) | Jalankan `import-cli.ps1 -Remote` atau `import-cli.sh --remote` (`token`, `admin-password`, `host`, `ssl`, `clean`) | Password admin salah ditolak; password valid menarik & mengimpor paket tanpa timeout HTTP. |
| `SIT-SYNC-04` | `SYNC` | Background ZIP Restore & Status | `POST /api/sync/import-package?background=true` → polling `GET /api/sync/import-status` | Proses berjalan asinkron di latar belakang, API tetap responsif, status progres akurat hingga selesai. |
| `SIT-SYNC-05` | `SYNC` | Resumable Checkpoint Sync | Gagalkan Push di tengah batch → `GET /api/sync/checkpoints` → ulangi Push (`ResumeFromCheckpoint = true`) | Batch yang sudah sukses dilewati (*skipped*), hanya batch tersisa yang dikirim, dan checkpoint otomatis terhapus setelah tuntas. |
| `SIT-PURGE-01` | `PURGE` | Filter Perusahaan Ber-Task (`companiesWithTasks`) | `GET /api/settings/maintenance/stats` | Hanya perusahaan dengan `>= 1` task yang masuk daftar `companiesWithTasks` dengan keyword `RESET-PARTIAL-<ALIAS>`. |
| `SIT-PURGE-02` | `PURGE` | Validasi & Isolasi `RESET-PARTIAL-<COMPANY ALIAS>` | `POST /api/settings/maintenance/purge` (uji alias salah, perusahaan 0 task, lalu perusahaan ber-task valid) | Alias salah & perusahaan 0 task ditolak (`400 BadRequest`); perusahaan target terhapus sesuai opsi sementara **data perusahaan lain 100% utuh** tanpa FK violation. |
| `SIT-PURGE-03` | `PURGE` | `RESET-TOTAL` & `VACUUM` | `POST /api/settings/maintenance/purge` (`RESET-TOTAL`) → `POST /api/settings/maintenance/shrink` | Seluruh data operasional terhapus; Admin, Master Data, dan Pengumuman tetap aman; VACUUM sukses. |

---

## 3. Matriks Skenario UAT (User Acceptance Testing)

Fokus UAT: validasi alur kerja nyata dari sudut pandang pengguna akhir di browser.

### 3.1 Peran Administrator / SuperAdmin
| ID | Skenario UAT | Langkah di Aplikasi | Kriteria Diterima (*Acceptance Criteria*) |
|:---|:---|:---|:---|
| `UAT-ADM-01` | Approval user & kelola perusahaan | `/members` → setujui akun baru; `/configuration` → Master Data & Matriks Modul | Akun yang disetujui dapat login; tab *Jejak Audit* tidak ada di Konfigurasi (dialihkan ke `/audit-trail`). |
| `UAT-ADM-02` | Broadcast & kelola notifikasi | `/notifications` → kirim broadcast → tandai dibaca → hapus | Notifikasi terkirim, status dibaca & hapus bertahan setelah refresh (`F5`). |
| `UAT-ADM-03` | Master Hari Libur & Master Item Invoice | `/configuration` → tambah Hari Libur; `/invoices/items` → kelola item jasa | Grid Hari Libur langsung terbarui setelah simpan; item jasa muncul pada pilihan form Invoice. |
| `UAT-ADM-04` | Hapus katalog hadiah Reward Store | `/gamification/rewards` → hapus item hadiah | Item berhasil dihapus dengan konfirmasi dan hilang dari katalog. |
| `UAT-ADM-05` | Sinkronisasi Host Induk & Background ZIP | `/configuration` → Sinkronisasi → Push/Pull & upload ZIP | Dialog perbandingan jumlah data muncul (termasuk 4 baris Invoice); toast progres import ZIP persisten di bawah layar dengan imbauan jangan reload paksa. |
| `UAT-ADM-06` | Purge Parsial tanpa eksport/import ulang | `/configuration` → Pemeliharaan Data → Opsi 2 `RESET-PARTIAL-<ALIAS>` | Hanya perusahaan ber-task yang bisa dipilih; setelah eksekusi, perusahaan lain tetap utuh dan siap pakai. |
| `UAT-ADM-07` | CLI Import Server Induk | Jalankan `import-cli.ps1 -Remote` / `import-cli.sh --remote` | Prompt 5 input jelas (`Token`, `Password Admin`, `Host`, `SSL`, `Clean`); proses berhasil tuntas. |

### 3.2 Peran Project Manager (PM)
| ID | Skenario UAT | Langkah di Aplikasi | Kriteria Diterima (*Acceptance Criteria*) |
|:---|:---|:---|:---|
| `UAT-PM-01` | Chart pencapaian tim di Dashboard | Login sebagai PM → buka `/dashboard` | Chart *Pencapaian Pengerjaan Tim (Timesheet)* menampilkan seluruh anggota tim, bukan hanya PM sendiri. |
| `UAT-PM-02` | Sharing proyek ke perusahaan client | `/projects/[id]` → kartu *Kolaborasi & Sharing Client* → pilih perusahaan & user target → Simpan | Nama perusahaan client tampil lengkap beserta status `Dapat Login` tiap user dan notifikasi terkirim. |
| `UAT-PM-03` | Impor/Ekspor Excel & Cek Duplikasi | `/tasks` → Impor Excel → Cek Duplikasi → Ekspor Standar & ARMS | Progress bar impor berjalan; popup daftar nama duplikat tampil; file ekspor mengisi 6 kolom operasional lengkap. |

### 3.3 Peran Anggota Tim (Member / Staff)
| ID | Skenario UAT | Langkah di Aplikasi | Kriteria Diterima (*Acceptance Criteria*) |
|:---|:---|:---|:---|
| `UAT-USR-01` | Kanban selaras tema & Multi-Timer | `/tasks/kanban` (ganti Light/Dark & tema) → jalankan timer | Teks kartu Kanban terbaca jelas mengikuti tema; timer mengambang di bawah layar. |
| `UAT-USR-02` | Durasi tugas & jadwal presensi | Input durasi pada Task; buka `/attendance` → ubah jadwal & randomisasi | Waktu sesi mengikuti setting jam kerja; jadwal presensi default `08:00–17:00` dapat diubah & dirandomisasi. |
| `UAT-USR-03` | Profil, cover panoramik & preferensi notifikasi | `/profile`, `/profile/career`, `/profile/notification` | Foto profil tidak bertumpuk dengan cover (awan/gunung/perkebunan/pantai/kota modern/gurun); riwayat karir sukses disimpan; toggle notifikasi berfungsi nyata. |
| `UAT-USR-04` | Developer Tools → Catatan Kerja | `/dev-tools/sql` & `/dev-tools/json` → Format → Simpan ke Catatan | Hasil format tersimpan sebagai Catatan Kerja di `/notes`. |
| `UAT-USR-05` | Buku Panduan Pengguna In-App | Buka `/guide` dan klik tombol `?` di topbar | Menampilkan 18 Bab panduan **v4.8** dengan pencarian, filter peran, dan navigasi lancar. |

### 3.4 Peran User Perusahaan Client (*Shared Project*)
| ID | Skenario UAT | Langkah di Aplikasi | Kriteria Diterima (*Acceptance Criteria*) |
|:---|:---|:---|:---|
| `UAT-CLI-01` | Akses proyek bersama (read-only) | Login sebagai user perusahaan client yang disetujui → `/projects` → buka proyek dibagikan | Proyek bersama terlihat lengkap dengan daftar & progres tugas dalam mode baca (*read-only*); proyek internal lain yang tidak dibagikan tidak terlihat. |

---

## 4. Matriks Tingkat Keparahan Cacat (*Defect Severity Matrix*)

| Tingkat Keparahan | Dampak Operasional | Kriteria | Target SLA Perbaikan |
|:---|:---|:---|:---:|
| **Blocker (P1)** | Kritis / Mogok Total | Crash, korupsi data, gagal login, kebocoran lintas tenant, `RESET-PARTIAL` menghapus perusahaan lain, error fatal sync. | <= 4 Jam |
| **Major (P2)** | Tinggi / Fungsi Utama Terganggu | Ekspor/Impor Excel gagal atau kolom hilang, sharing proyek client tidak tampil, broadcast/read notifikasi gagal, invoice/payment salah hitung. | <= 24 Jam |
| **Moderate (P3)** | Sedang / Fungsi Minor | Filter tidak mereset, tampilan kurang presisi pada tema tertentu, refresh UI tertunda. | <= 3 Hari Kerja |
| **Minor (P4)** | Rendah / Kosmetik | Salah ketik, spasi/margin minor, glitch animasi ringan. | Rilis Berikutnya |

---

## 5. Cara Menjalankan Pengujian Otomatis & Quality Gate v4.8

### 5.1 Sanity Test Runner (26 Modul REST API)
Skrip [`QA/sanity_test_runner.py`](./sanity_test_runner.py) dapat diarahkan ke server lokal, SIT, maupun UAT:
```bash
# Lokal default (http://localhost:5010)
python QA/sanity_test_runner.py

# Target server SIT / UAT custom
python QA/sanity_test_runner.py --base-url https://sit.example.com --email admin@trackerkerja.local --password "<PASSWORD>"
```

### 5.2 Backend Unit Tests & Frontend Type Check
```bash
# 399 backend unit tests
dotnet test backend/tests/TrackerKerja.Tests/TrackerKerja.Tests.csproj --nologo

# Validasi TypeScript frontend
cd frontend && npx --no-install tsc --noEmit
```

### 5.3 Playwright E2E Automation (Regresi Dasar)
Catatan: 4 berkas di `frontend/e2e/` (`01_auth_tenant_team` s.d. `04_advanced_enterprise_modules`) dibuat pada **19 Oktober 2026** dan masih berguna untuk regresi dasar 19 modul awal, namun belum mencakup spec otomatis untuk modul v4.x (`INV`, `PAY`, `DMS`, `TICKET`, `MSG`, `PURGE`, `Sharing Client`). Gunakan daftar skenario SIT/UAT di Bagian 2 & 3 di atas hingga spec Playwright baru ditambahkan.
```bash
cd frontend && npm run test:e2e
```

### 5.4 Quality Gate Checklist (Sebelum Sign-Off Production)
- [ ] **Zero Blocker (P1) & Zero Major (P2)** pada seluruh temuan SIT & UAT.
- [ ] **Sanity Runner Pass Rate 100%** (26 modul inti lolos HTTP 200).
- [ ] **Backend Unit Tests Pass** (`dotnet test` — 0 failed).
- [ ] **Frontend TypeScript Check Zero Error** (`npx --no-install tsc --noEmit`).
- [ ] **Isolasi Multi-Tenant & `RESET-PARTIAL-<COMPANY ALIAS>`** terverifikasi aman pada lingkungan SIT/UAT.
- [ ] **Backup Database Sebelum Deploy** tersedia.

---

## 6. Template Sign-Off Certificate (SIT & UAT)

```markdown
# SIT & UAT SIGN-OFF CERTIFICATE
- Versi Aplikasi    : Work Tracker Pro (TrackerKerja Modern) v4.8
- Lingkungan Uji    : [ ] SIT    [ ] UAT    [ ] Staging
- Tanggal Uji       : [DD/MM/YYYY]
- QA Lead           : [Nama QA]
- Product Owner     : [Nama PO / User Representative]
- Engineering Lead  : [Nama Tech Lead]
- Hasil SIT         : Pass: [X] | Fail: [0] | Blocked: [0]
- Hasil UAT         : Pass: [X] | Fail: [0] | Blocked: [0]
- Status Rekomendasi: [ ] GO FOR PRODUCTION    [ ] HOLD / RETEST
- Catatan Khusus    : [Tuliskan catatan hasil verifikasi]
```
