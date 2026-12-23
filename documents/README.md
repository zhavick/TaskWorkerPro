# 🚀 Work Tracker Pro (TrackerKerja Modern)

> **Enterprise Work Task Management, Gantt Chart & Workload Capacity Planner, Digital UAT & BAST Deliverable Sign-Off (SHA-256 Seal), Multi-Timer & Auto-8h Timesheet Tracking, Attendance Management, Master Client & Invoice Shortfall Billing (with Client `Sent` Notifications & Read-Only View), Cross-Company Client Sharing & Messaging, Company Module Matrix, Resumable Checkpoint Sync, Remote CLI Import, & MaktabIT Multi-Tenancy Platform (v4.10 Resumable Sync Checkpoints, Client Invoice Notifications & Read-Only View, & SIT/UAT QA Suite Edition)**

[![Next.js 16](https://img.shields.io/badge/Next.js-16%20TurboPack-black?logo=next.js&logoColor=white)](https://nextjs.org/)
[![ASP.NET Core 8.0](https://img.shields.io/badge/ASP.NET%20Core-8.0%20Web%20API-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Tests Passing](https://img.shields.io/badge/Tests-380%2B%20Passed-brightgreen?logo=dotnet&logoColor=white)](backend/tests/TrackerKerja.Tests)
[![PostgreSQL](https://img.shields.io/badge/Database-PostgreSQL%2016%20%7C%20SQLite-336791?logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![ClosedXML](https://img.shields.io/badge/ClosedXML-0.104.2-emerald?logo=microsoft-excel&logoColor=white)](https://github.com/ClosedXML/ClosedXML)
[![Docker](https://img.shields.io/badge/Docker-Multi--Container-2496ED?logo=docker&logoColor=white)](https://www.docker.com/)
[![REST API](https://img.shields.io/badge/REST%20API-140%2B%20Endpoints-85EA2D?logo=swagger&logoColor=black)](http://localhost:5010/swagger)
[![JWT Bearer](https://img.shields.io/badge/Auth-JWT%20Bearer-orange?logo=jsonwebtokens&logoColor=white)](http://localhost:5010/swagger)
[![Themes & Fonts](https://img.shields.io/badge/Themes%20%26%20Fonts-40%20Themes%20%7C%205%20Fonts-pink)](http://localhost:3005)
[![GitHub](https://img.shields.io/badge/GitHub-zhavick%2FTaskWorkerPro-181717?logo=github&logoColor=white)](https://github.com/zhavick/TaskWorkerPro.git)

---

## 🌟 Fitur Unggulan Sistem (v4.10 Modern)

### 🆕 Pembaruan v4.10 (23 Desember 2026)
- **Sinkronisasi Resumable berbasis Checkpoint (`SyncCheckpointStore`, `GET/DELETE /api/sync/checkpoints`)**:
  - Ketika proses sinkronisasi (**Push Multi-Batch**, **Chunk Berkas 15 MB**, atau **Impor ZIP**) gagal di tengah jalan, progres batch yang sudah sukses otomatis tersimpan pada checkpoint disk (`.sync-checkpoints/`).
  - Saat sinkronisasi dijalankan ulang, sistem **otomatis melewati batch yang sudah terimport** dan hanya memproses bagian yang belum selesai tanpa mengulang dari awal.
  - Halaman `/configuration` → tab **Sinkronisasi** menampilkan banner **Checkpoint Sinkronisasi Tersedia** dengan jumlah batch selesai/tersisa, pesan error terakhir, tombol **Lanjutkan (Resume)**, dan **Reset & Mulai Ulang**.
- **Notifikasi Invoice `Sent` ke Perusahaan Client & Akses Lihat Read-Only (`/invoices?viewInvoiceId={id}`)**:
  - Saat status invoice diubah menjadi **`Sent` (Terkirim)** (melalui `PATCH /api/invoices/{id}/status` maupun `PUT /api/invoices/{id}`), seluruh user aktif & disetujui pada perusahaan client penerima (via `Client.SourceCompanyId` atau kecocokan email/nama perusahaan) otomatis menerima notifikasi kategori **`Invoice`** berisi nama perusahaan pengirim, nomor invoice, nominal, jatuh tempo, dan tautan langsung.
  - User perusahaan client (termasuk non-PM) dapat membuka invoice yang diterima dalam **mode baca (*read-only*)** dan mencetak PDF, sedangkan invoice `Draft` atau milik perusahaan lain tetap ditolak (`403 Forbidden`) serta aksi edit/status/pembayaran/hapus tetap terbatas bagi perusahaan pengirim.
- **Pembaruan Folder `QA/` untuk SIT & UAT (26 Modul)**:
  - `QA/README.md` dan `QA/sanity_test_runner.py` telah dimutakhirkan mencakup seluruh 26 modul sistem (beserta opsi CLI `--base-url`, `--email`, `--password`, `--timeout`), 20 skenario SIT, 16 skenario UAT berbasis peran, dan template *Sign-Off Certificate*.

### 🔄 Pembaruan v4.9 (19 Desember 2026)
- **Modul Gantt Chart, Task Dependency & Kapasitas Beban Kerja Tim (`/workload-planner`)**:
  - **Visualisasi Timeline Gantt Interaktif**: Pemetaan jadwal seluruh tugas proyek secara kronologis lengkap dengan indikator kemajuan (`0–100%`), penanda *Blocked Task* (tugas tertahan karena pendahulu belum selesai), serta deteksi otomatis **Konflik Jadwal** (*Schedule Conflict*).
  - **Manajemen Relasi Ketergantungan Tugas (`Task Dependencies`)**: Mendukung tipe ketergantungan `FinishToStart (FS)`, `StartToStart (SS)`, `FinishToFinish (FF)`, dan `Blocker` dengan pengaturan *Lag Days* serta proteksi algoritma BFS pencegah *Circular Dependency* (ketergantungan melingkar).
  - **Perencana Kapasitas Beban Kerja Tim (*Workload Planner*)**: Kalkulasi beban kerja mingguan berbasis standar kapasitas **40 jam/minggu**, indikator utilisasi (`Available`, `Optimal`, `Overloaded`), penyaringan anggota berdasarkan keahlian teknis (`UserSkill`), serta alokasi 1-klik untuk *Unassigned Tasks*.
- **Modul Sign-Off Deliverable / UAT & BAST Digital (`/sign-offs`)**:
  - **Otomasi Dokumen Serah Terima Digital**: Penomoran otomatis `BAST-YYYYMM-XXXX` dan `UAT-YYYYMM-XXXX`, builder daftar periksa (*checklist*) skenario pengujian UAT, serta penautan langsung ke proyek dan perusahaan klien (`ClientCompanyId`).
  - **Alur Persetujuan Klien & Segel Kriptografi SHA-256**: Perwakilan perusahaan klien (atau Project Manager berwenang) dapat memberikan keputusan **Approve**, **Request Revision** (otomatis menaikkan penghitung revisi saat diajukan ulang), atau **Reject**. Dokumen yang disetujui otomatis dikunci dari perubahan dan disegel dengan hash tanda tangan digital **SHA-256** (`DigitalSignatureHash`) beserta **Sertifikat BAST Digital** siap cetak.
- **Empat Integrasi Platform Menyeluruh untuk Kedua Modul Baru**:
  - **Audit Trail (`/audit-trail`)**: Pencatatan otomatis aktivitas modul `"Gantt & Beban Kerja Tim"` dan `"UAT & BAST Digital"`.
  - **Import / Export Penuh**: Mendukung **Ekspor Excel, Unduh Template, & Impor Excel (`.xlsx`)** di masing-masing modul, sekaligus terintegrasi penuh dalam paket sinkronisasi sistem **Online Sync / ZIP / SQL Dump** (`task_dependencies`, `deliverable_sign_offs`, `deliverable_sign_off_histories`).
  - **Menu Navigasi Sidebar**: Terpasang pada grup **OPERASIONAL KERJA** dan menyesuaikan hak akses modul perusahaan secara dinamis.
  - **Matriks Modul Perusahaan (`/configuration`)**: Sakelar aktivasi per perusahaan maupun *bulk toggle* untuk **Gantt & Workload (`EnableWorkload`)** dan **UAT & BAST (`EnableSignOff`)**.
- **Penyempurnaan Operasional Lintas Modul (Tugas, Timesheet, Invoice, DMS, Pesan & Profil Publik)**:
  - **Otomatisasi Tanggal Mulai Tugas**: Saat membuat tugas baru tanpa mengisi tanggal mulai manual, sistem otomatis menetapkan `StartDate` sesuai waktu pembentukan tugas.
  - **Generate Otomatis 8 Jam pada Timesheet (`/timesheets`)**: Pembagian cerdas 8 jam kerja harian — (1) 1 tugas penuh menjadi 8 jam; (2) $\ge 2$ tugas dengan *due date* sama dibagi proporsional menjadi total 8 jam; (3) tugas dengan irisan rentang *due date* berbeda dibagi proporsional bersama tugas beririsan menjadi 8 jam pada hari kerja tersebut.
  - **Otorisasi PM+ & Kartu Selisih Pembayaran Invoice (`/invoices`)**: Halaman Invoice, Master Item, dan Pembayaran dibatasi khusus untuk role **Project Manager ke atas** (PM & Admin). Pencatatan pembayaran dengan nominal kurang bayar tetap diproses dan otomatis menampilkan nilai kekurangan pada kartu KPI **Selisih** (di antara *Menunggu Pembayaran* dan *Overdue*) hingga dilunasi.
  - **Aturan Baru Repositori Dokumen / DMS (`/documents`)**: Mengizinkan berkas arsip `.zip` sesuai batas `MaxUploadFileSizeBytes` perusahaan; dokumen MS Office menampilkan tombol izin unduh langsung tanpa pratinjau berat; berkas **Markdown (`.md`)** dirender secara visual terformat Markdown pada modal pratinjau; pengunggah asli dapat mengedit dokumennya, sedangkan role **PM hingga Admin** berhak mengedit dan menghapus.
  - **Profil Pribadi Lengkap, Karir/Skill & Halaman Profil Publik (`/profile`, `/profile/career`, `/profile/[id]`)**: Penambahan atribut **Jenis Kelamin**, **Agama**, dan **Hobi**, banner cover profil ekstra besar, timeline riwayat karir kerja, daftar maksimal **10 Skill** ber-*progress bar*, komunikasi pesan lintas perusahaan pembuat-client (`/messages`), serta halaman **Profil Publik** (`/profile/[id]`) yang menampilkan ringkasan tugas, proyek aktif, *last login*, dan grafik kinerja anggota.
- **Pembaruan Dokumen Proyek & Buku Panduan Pengguna In-App (`/guide` & Modal `?`)**:
  - Seluruh dokumen spesifikasi (`README.md`, `FSD.md`, `TSD.md`, `USER_GUIDE.md`, `POSTMAN_GUIDE.md`, serta salinan di `documents/`) dan panduan interaktif di dalam aplikasi (**20 Bab** pada `/guide` & modal bantuan) diperbarui penuh ke standar **v4.9**.

### 🔄 Pembaruan v4.8 (17 Desember 2026)
- **Pembersihan Data (Purge) Parsial per Perusahaan Ber-Task (`RESET-PARTIAL-<COMPANY ALIAS>`) & Reset Total (`RESET-TOTAL`)**:
  - Pada `/configuration` → tab **Pemeliharaan Data**, Administrator kini dapat memilih antara **Reset Total (`RESET-TOTAL`)**, **Reset Parsial per Perusahaan (`RESET-PARTIAL-<COMPANY ALIAS>`)**, atau **Pembersihan Modular Global (`KONFIRMASI`)**.
  - Dropdown **Reset Parsial per Perusahaan** secara otomatis **hanya menampilkan perusahaan yang memiliki data tugas (task)** aktif (`GET /api/settings/maintenance/stats` → `companiesWithTasks`).
  - Eksekusi `POST /api/settings/maintenance/purge` dengan kata kunci `RESET-PARTIAL-<COMPANY ALIAS>` (mis. `RESET-PARTIAL-ELISTEC`) membersihkan tugas, sesi kerja, serta kategori operasional terpilih milik perusahaan tersebut saja, sementara seluruh data perusahaan lain yang di-*maintain*, Master Data, Pengumuman, dan akun Administrator tetap **100% utuh** tanpa perlu proses eksport dan import ulang.
- **Kelengkapan 6 Kolom Ekspor Excel Tugas (`start_date`, `jenis_task`, `module_name`, `complete_date`, `kendala`, `solusi`)**:
  - Seluruh jalur ekspor Excel tugas (Format Standar `Task Tracker v2.xlsx`, Format `ARMS`, dan Laporan `/reports`) kini selalu melengkapi nilai kolom `start_date`, `jenis_task`, `module_name`, `complete_date` (`completed_date`), `kendala`, dan `solusi`, serta menjaga nilainya saat diimpor ulang.
- **Auto-Batching Sinkronisasi & Impor Skala Besar (Anti Error JSON > 289 MB)**:
  - `SyncBatchPlanner` memecah pengiriman payload sinkronisasi (*Push/Pull/Import*) secara otomatis berdasarkan **Tier Domain Data** dan **Jendela Waktu Bulanan (`yyyy-MM`)** ditambah *binary chunk streaming* berkas `20 MB` (`POST /api/sync/receive-file-chunk`) serta *auto-fallback*, sehingga bebas dari error `The JSON value of length ... is too large and not supported`.
- **CLI Import Langsung dari Server Induk dengan Otorisasi 5 Parameter**:
  - `CliImportRunner` (`import-cli.ps1` & `import-cli.sh`) mendukung penarikan & impor data langsung dari **Server Induk** di terminal dengan memvalidasi 5 parameter: **1. Token**, **2. Password Admin** (diverifikasi terhadap akun Administrator di basis data), **3. Host Server Induk**, **4. SSL Enable (`true`/`false`)**, dan **5. Pengosongan Data (`true`/`false`)**, di samping mode impor dari file lokal `.zip`/`.sql`.
- **Pembaruan Modul Buku Panduan Pengguna In-App (`/guide` & Modal Bantuan `?`)**:
  - Modul panduan interaktif di dalam aplikasi diperbarui penuh ke standar **v4.8** (19 Bab) mencakup modul Invoice & Pembayaran, DMS/Ticketing/Pesan, Sharing Proyek Client, Sinkronisasi Auto-Batch/CLI, serta Pembersihan Data `RESET-PARTIAL-<COMPANY ALIAS>`.

### 🔄 Pembaruan v4.7 (14 Desember 2026)
- **Kolaborasi & Sharing Client pada Detail Proyek (`/projects/[id]` & `/projects`)**:
  - Endpoint baru `GET /api/projects/share-targets` menampilkan seluruh perusahaan client terdaftar beserta daftar user yang memiliki akses login (`Dapat Login` vs `Belum Disetujui`).
  - Administrator/PM perusahaan pemilik proyek dapat langsung membagikan proyek ke perusahaan client mana pun serta memilih user target untuk notifikasi (`PUT /api/projects/{id}/share`).
  - User perusahaan client yang login otomatis melihat proyek yang dibagikan pada `/projects` dan membuka detail informasi & progres tugas pada `/projects/[id]` (mode baca / *read-only*), sementara perusahaan luar yang tidak dibagikan tetap ditolak (`403 Forbidden`).
- **Perbaikan Pusat Notifikasi & Riwayat Aktivitas (`/notifications`)**:
  - Menghapus auto-re-seeding notifikasi contoh yang sebelumnya memunculkan ulang notifikasi *unread* setelah dihapus.
  - Memperbaiki broadcast Administrator (`ResolveCompanyIdAsync`), penghapusan & penandaan dibaca lintas tenant, sinkronisasi sequence PostgreSQL `user_notifications`, serta pembaruan cache optimistik di UI.
- **Auto-Split Download Paket Sinkronisasi > 200 MB (`POST /api/sync/export/prepare` & `GET /api/sync/export/part/{token}/{partNumber}`)**:
  - Paket ekspor sinkronisasi `.ZIP` / `.SQL` yang melebihi **200 MB** otomatis dipecah menjadi beberapa bagian (*part*) berukuran **100 MB** sehingga unduhan stabil di browser maupun jaringan terbatas.
- **Server-Side CLI Import Runner (`--import-cli`, `import-cli.ps1`, `import-cli.sh`)**:
  - Administrator dapat mengimpor paket `.zip` atau `.sql` langsung dari terminal server/Docker tanpa kendala timeout HTTP.
- **Perbandingan Pre-Sync Modul Invoice (`POST /api/sync/compare`)**:
  - Dialog perbandingan data Host vs Child kini menampilkan baris hitungan **Invoice**, **Item Invoice**, **Pembayaran Invoice**, dan **Master Item Invoice**.
- **Master Data Rincian Item Invoice & Perbaikan Master Hari Libur**:
  - Manajemen **Master Data Rincian Item Invoice** tersedia di `/configuration` dan `/invoices/items`; Master Data Hari Libur diperbaiki untuk submit modal, lintas perusahaan, sequence PostgreSQL, dan pembaruan grid instan.
- **Progress Bar Impor Tugas Excel & Penyelarasan Format Ekspor Excel**:
  - Modal **Impor Tugas dari Excel** dilengkapi progress bar *real-time* (upload/analisis & penyimpanan).
  - Ekspor Excel format **Standar** selaras 100% dengan template multi-sheet 26 kolom `Task Tracker v2.xlsx` (dengan perbaikan parsing `Content-Disposition`), dan format **ARMS** selaras dengan template resmi `task_tracker_company_export`.
- **Developer Tools → Simpan ke Catatan (`WorkNote`)**:
  - Hasil pemformatan **JSON Beautifier** & **SQL Beautifier** dapat langsung disimpan sebagai Catatan Kerja dengan sinkronisasi sequence PostgreSQL.
- **Integrasi Seed & Deployment Terbaru + Akses Langsung Invoice**:
  - Data ekspor terbaru terintegrasi ke `database/init/sync_data.sql` & `sync_data.json` (161 berkas upload bawaan & sinkronisasi sequence di `01_init_schema.sql`), serta halaman `/invoices` mendukung akses langsung.

### 🔄 Pembaruan v4.6 (10 Desember 2026)
- **Preferensi Notifikasi Fungsional (`/profile/notification`)**: toggle *Penugasan & Perubahan Tugas*, *Pengingat Batas Waktu*, *Pengumuman Resmi Manajemen*, dan *Peringatan Keamanan & Sesi* kini tersimpan per pengguna (`user_notification_preferences`) dan benar-benar diberlakukan oleh `NotificationService`, popup pengumuman, serta `DeadlineReminderService` (pengingat 24 jam sebelum tenggat). Notifikasi keamanan dikirim saat login berhasil/gagal.
- **Perbandingan Jumlah Data Sebelum Sinkronisasi (`/configuration` → Sinkronisasi)**: sebelum *Push* / *Pull*, aplikasi membandingkan total data server lokal (child) vs host induk (12 entitas) dan memperingatkan bila tujuan sinkronisasi memiliki data lebih banyak sehingga berisiko tertimpa (`POST /api/sync/compare`).
- **Durasi Tugas Sesuai Jam Kerja**: pengaturan *"Sesuaikan dengan waktu kerja"* di `/configuration`; durasi tugas ditempatkan dalam jam kerja pengguna (default 08:00–17:00), bila tidak dicentang dimulai dari waktu saat ini. Jadwal & acak jam presensi dapat diubah di `/attendance`.
- **Impor Excel dengan Rekonsiliasi**: indikator duplikat dalam file, tugas yang diperbarui vs baru, baris kosong/dilewati, sheet yang diabaikan, serta rincian selisih per baris; tugas berjudul sama di proyek berbeda tidak lagi saling menimpa.
- **Cek Duplikasi Tugas** pada `/tasks` (popup daftar nama tugas yang terduplikasi), **warna kartu Kanban** mengikuti tema aktif, dan **chart Pencapaian Pengerjaan Tim** untuk Project Manager kini menampilkan seluruh anggota tim.
- **Profil**: riwayat karir & skill (`/profile/career`, posisi kini opsional dan submit diperbaiki), foto profil tidak lagi bertabrakan dengan cover panoramik, galeri cover bertema (awan, gunung, perkebunan, pantai, kota modern, gurun).
- **Impor ZIP Latar Belakang**: restore berjalan di background dengan toast progres persisten di bawah layar; ekspor ZIP/SQL membawa seluruh data kecuali audit trail; Administrator dapat menghapus katalog hadiah Reward Store; ekspor Tugas/Timesheet/Laporan diperbaiki; tab *Jejak Audit* dihapus dari halaman Konfigurasi.


### 💳 1. Modul Pembayaran Invoice & Kas Masuk (`/invoices/payments`)
- **Pencatatan Pembayaran Tagihan Terintegrasi**: Modul pencatatan pembayaran invoice dan transaksi kas masuk dari klien/pelanggan secara terpusat, dapat diakses langsung melalui menu navigasi *Invoice & Tagihan > Pembayaran Tagihan*.
- **4 Kartu Metrik KPI Finansial Real-Time**:
  - *Total Kas Masuk*: Akumulasi seluruh nominal pembayaran yang telah diterima.
  - *Pembayaran Bulan Ini*: Penerimaan kas pada bulan kalender berjalan.
  - *Rata-rata Pembayaran*: Nilai rata-rata per transaksi pembayaran.
  - *Total Transaksi*: Jumlah frekuensi transaksi pembayaran yang tercatat.
- **Formulir Input Pembayaran Standar Finansial**:
  - *Tanggal Pembayaran* (Interactive Datepicker).
  - *Nama Klien* (Dropdown terintegrasi Master Data Client & Perusahaan).
  - *Metode Pembayaran* (Hardcoded options: `CASH`, `BANK TRANSFER`, `CREDIT`, `OTHERS`).
  - *Nominal Pembayaran* (Input angka presisi format Rupiah/Desimal).
  - *Catatan Transaksi* (Textarea fleksibel hingga 1.500 karakter untuk nomor referensi transfer, memo, dll.).
- **Pencarian, Filter & Ekspor Multi-Format**:
  - Filter rentang tanggal fleksibel (Tanggal Mulai s.d. Tanggal Selesai).
  - Filter metode pembayaran, filter perusahaan tenant, dan filter klien.
  - Pencarian instan pada catatan transaksi dan nama klien.
  - Ekspor data transaksi ke **Excel (.xlsx)**, **CSV**, dan **Cetak PDF Ringkas**.

### 🎨 2. Kustomisasi Animasi Lottie & Branding Halaman Login (`/configuration`)
- **Upload Animasi Lottie Kustom**: Administrator dapat mengubah tampilan visual di halaman login secara mandiri melalui tab *Pengaturan Profil Aplikasi & Entitas Perusahaan*.
- **Format File Lottie & Penyimpanan Sistem**: Mendukung unggah berkas animasi berformat `.json` Lottie yang tersimpan aman di direktori media server.
- **Dukungan Fallback Gambar Biasa**: Jika pengguna tidak memiliki animasi Lottie, sistem menyediakan opsi unggah gambar biasa (`.png`, `.jpg`, `.jpeg`, `.svg`, `.webp`) atau kembali menggunakan animasi bawaan sistem.

### 💾 3. Harmonisasi Tombol Simpan Konfigurasi (Single-Action Floating Save Bar)
- **Sticky Bottom Floating Action Bar**: Seluruh sub-halaman konfigurasi kini menggunakan bilah tombol simpan melayang terpadu di bagian bawah layar.
- **Penyimpanan Sekali Klik Tanpa Duplikasi**: Menghilangkan kebingungan pengguna (*double save button issue*) dengan menyatukan penyimpanan konfigurasi profil, gamifikasi, format, sinkronisasi, dan kuota dalam satu tindakan atomik.

### 🏢 4. Multi-Tenancy Default MaktabIT Technology & Pembersihan Duplikasi Akun
- **Penetapan MaktabIT Technology (ID: 4)**: Ditetapkan secara resmi sebagai *default home company* untuk akun Administrator (`admin@trackerkerja.local`) dan tenant utama sistem.
- **Pembersihan Entitas Redundan**: Penghapusan entitas perusahaan lama (*Wahana Central Holding*) dan pembersihan tuntas akun-akun tiruan (*mock users*) yang terduplikasi lintas perusahaan.
- **Auto-Seeding MaktabIT**: Menjamin entitas MaktabIT Technology selalu otomatis terpasang dalam *seed data* basis data saat inisialisasi lingkungan baru atau containerization Docker.

### 🔄 5. Multi-Instance Air-Gapped Sync & Delta Streaming hingga 500MB
- **Replikasi Menyeluruh Modul Finansial & Komunikasi**: Ekstensi sinkronisasi server induk (*master*) dan anak (*child*) mencakup: *Invoices*, *Invoice Items*, *Invoice Payments*, *Master Clients*, *Documents*, dan *Messages*.
- **Next.js 16 Streaming Proxy 500MB**: Konfigurasi `proxyClientMaxBodySize: "500mb"` dan `proxyTimeout: 300_000` pada Next.js 16 menjamin upload paket sinkronisasi offline berukuran puluhan hingga ratusan megabyte berjalan mulus tanpa kendala `socket hang up / 500 ECONNRESET`.
- **Npgsql 8+ Strict UTC Converter**: Implementasi EF Core `DateTimeOffsetToUtcConverter` global pada `AppDbContext` untuk menjamin kompatibilitas penuh PostgreSQL tanpa error time zone offset.
- **Fitur Pengosongan Basis Data (Clean Data)**: Endpoint `POST /api/sync/clear-data` serta opsi checkbox *"Clean & Fresh Import"* pada formulir sinkronisasi untuk menjamin data baru hasil sync masuk ke lingkungan yang bersih tanpa konflik id unik.

### 🔔 6. Konfigurasi Batas Upload Berkas Chat & Indikator Badge Pesan
- **Pengaturan Batas Ukuran File Pesan**: Penambahan konfigurasi ukuran maksimal upload berkas percakapan (MB) pada tab pengaturan sistem.
- **Indikator Badge Pesan Belum Dibaca**: Badge visual counter pesan belum dibaca terpasang pada menu bilah samping (*Sidebar*) dan dropdown notifikasi navbar atas.

### 🏆 7. Aturan Pembukaan Lencana Gamifikasi & Syarat Login 22 Hari Bulanan
- **Mekanisme Poin Badge Berbasis Kehadiran**: Poin dari lencana prestasi (*Master Badges*) tidak otomatis langsung menambahkan ke saldo poin pengguna. Poin diperoleh terutama melalui kedisiplinan login berkala dan klaim poin harian (*Daily Check-In*).
- **Target 22 Hari Login Bulanan**: Karyawan yang memenuhi kehadiran/login minimal **22 hari dalam sebulan** (hari kerja standar) membuka seluruh lencana yang diraih beserta nilai poinnya secara otomatis ke total saldo pengguna.
- **Status Terkunci Jika Target Belum Tercapai**: Jika check-in bulanan belum mencapai target (< 22 hari), lencana berstatus terkunci (*locked*) dan poin badge disimpan sementara tanpa menambah saldo aktif.
- **Konfigurasi Administrator (`/configuration` -> Tab Gamifikasi & Poin Hadiah)**:
  - *Toggle Syarat Login Bulanan*: Sakelar untuk mengaktifkan atau menonaktifkan syarat kehadiran bulanan.
  - *Input Target Hari & Presets*: Ambang batas hari (default: 22 hari, dengan preset cepat: 15, 20, 22, 25, 28 hari).
  - *Toggle Rule Lama*: Opsi kompatibilitas jika instansi ingin poin badge langsung masuk tanpa syarat 22 hari login bulanan.

### 🧹 1. Deteksi Integritas, Peringatan Dashboard & Pembersihan Duplikasi Tugas Redundan
- **Deteksi Kesamaan 100% Tanpa Beda Sedikitpun**: Mengidentifikasi tugas-tugas ganda yang memiliki kesamaan identik pada judul tugas, asosiasi proyek, personil penugasan (PIC), dan afiliasi perusahaan.
- **Audit & Peringatan Darurat di Dashboard (`/dashboard`)**: Spanduk peringatan darurat bernuansa amber/rose menginformasikan jumlah tugas duplikat dan kelompok kerja yang terdampak, dilengkapi metrik `duplicateTasksCount` dan sampel data.
- **Pembersihan 1-Klik & Modal Inspeksi Salinan**: Pembersihan massal otomatis (`POST /api/dashboard/duplicate-tasks/cleanup`) atau penghapusan selektif per salinan (`DELETE /api/dashboard/duplicate-tasks/{id}`) via modal interaktif.
- **Smart Re-linking Transaksional**: Sebelum data salinan dihapus, seluruh sesi kerja (*Timesheet Sessions*), catatan kerja (*Notes*), dan sub-tugas (*Subtasks*) dialihkan secara otomatis ke tugas asli sehingga tidak ada riwayat jam kerja atau dokumentasi yang hilang.
- **Pencegahan Input Ganda (Anti-Redundancy Guard)**: Validasi di `TasksController.CreateTask` dan `SyncService` menjamin data tidak bertambah menjadi 2x lipat besarnya.

### 🎮 2. Konfigurasi Gamifikasi Dinamis, Nilai Tukar Poin Rupiah & Plafon Anggaran Klaim Bulanan
- **Manajemen Nilai Tukar Poin Dinamis (`/configuration` -> Gamifikasi & Poin Hadiah)**: Administrator dapat mengubah rasio konversi nilai poin ke Rupiah secara dinamis (acuan dasar: **10 Poin = Rp 100** / Rp 10 per poin) dengan tombol preset instan (*Standar, Menengah, Premium, Ultra, 1:1*).
- **Live Interactive Simulator**: Kalkulator konversi interaktif yang menampilkan estimasi nilai Rupiah riil untuk 50, 100, 250, 500, dan 1.000 poin secara real-time.
- **Plafon Anggaran Pengeluaran Bulanan & Progress Bar Utilisasi**: Batas maksimal anggaran klaim reward per bulan kalender dengan indikator warna serapan real-time (Hijau normal <75%, Kuning warning 75-89%, Merah kritis $\ge$90%).
- **Metrik Keuangan Klaim Real-Time**: Sisa kuota anggaran bulan berjalan, pengeluaran disetujui bulan ini, total pengeluaran all-time, jumlah klaim pending review, dan total akumulasi poin yang dicairkan.
- **Kebijakan Batasan Transaksi**: Batas minimum poin per klaim, batas maksimum poin per transaksi, perolehan check-in harian, bonus streak 30 hari, dan toggle darurat status modul klaim.

### 🧾 3. Modul Invoice & Penagihan: Registrasi Instan Perusahaan, Master Item Jasa & Dokumen Cetak PDF A4
- **Pembaruan Status Invoice Real-Time pada UI Grid**: Mutasi status tagihan (Draft, Terkirim, Sebagian, Lunas, Dibatalkan) langsung memperbarui grid seketika tanpa reload halaman.
- **Registrasi Instan Perusahaan Baru dari Form/Dropdown Invoice**: Tombol **"+ Tambah Perusahaan Baru"** langsung di form pembuatan/pengeditan invoice untuk mendaftarkan klien baru tanpa kehilangan isian formulir.
- **Katalog Master Item Tagihan & Jasa (`MasterInvoiceItems`)**: Pengelolaan katalog jasa standar penagihan dengan satuan (Jam, Hari, Bulan, Paket) dan tarif standar.
- **Dokumen Cetak & Ekspor PDF Standar A4**: Halaman dan modal pratinjau PDF berstandar A4 dengan kop resmi, nomor faktur, tabel rincian bergaris rapi, ringkasan PPN 11%, instruksi transfer bank, dan tombol cetak langsung (*window.print*).

### 💾 4. Modul Kuota Penyimpanan Perusahaan & Batas Ukuran File
- **Batas Kuota Penyimpanan per Perusahaan**: Pengaturan kuota penyimpanan maksimal (MB/GB) per tenant perusahaan dengan pelacakan kapasitas real-time.
- **Batas Maksimal Ukuran Unggah Berkas**: Konfigurasi batas upload per berkas (default: 10 MB) dengan validasi pre-flight klien dan filter sisi server.

### 👥 5. Hak Akses Project Manager: Izin Mengedit Tugas Anggota Sesama Perusahaan
- **Manajemen Tugas Tim Fleksibel**: Project Manager dapat membuka, mengubah rincian, memperbarui status, progress, deadline, dan alokasi PIC pada seluruh tugas milik anggota sesama perusahaannya (`CompanyId`).
- **Isolasi Keamanan Ketat**: Akses terbatas hanya pada lingkup perusahaan aktif yang sama.

### 🔄 6. Sinkronisasi Multi-Instance 12-Modul Terpadu
- **Replikasi Lengkap 12 Modul**: Sinkronisasi data menyeluruh dari server induk ke server child/backup meliputi: Proyek, Tugas, Anggota Tim/Users, Tiket/Issues, Timesheet, Catatan/Notes, Invoice, Invoice Item, Repositori, Konfigurasi, Profil, dan Gamifikasi.

### 🧾 7. Modul Master Data Client & Integrasi Pembuatan Invoice (`clients` & `companies`)
- **Manajemen Master Data Client (`/configuration` -> Master Data & SDLC -> Klien)**: Pengelolaan lengkap data klien (`clients`) mencakup Nama Klien, Kode Klien, Email Penagihan, Telepon, Nama Kontak PIC, NPWP / Tax ID, Alamat Penagihan, serta Catatan.
- **Sinkronisasi 1-Klik dari Tabel Perusahaan (`companies`)**: Fitur **"Ambil dari Tabel Perusahaan"** untuk menyalin entitas perusahaan yang terdaftar di tabel `companies` ke dalam Master Data Client tanpa duplikasi.
- **Pemilih Klien Terpadu pada Pembuatan Invoice (`/invoices`)**: Saat membuat atau mengedit Invoice, pengguna dapat memilih klien langsung dari **Tabel Master Clients**, dari **Tabel Companies**, ataupun mengisi manual (dengan opsi menyimpan otomatis ke Master Data Client).

### 🎮 2. Aktivasi Menu Gamifikasi Member Setelah 2 Hari Berturut-turut Mengisi Task
- **Menu Gamifikasi Terkunci di Awal bagi Member**: Bagi pengguna berstatus Member (`Staff`), menu **Gamifikasi & Hadiah** pada bilah samping (*Sidebar*) serta spanduk check-in di Dashboard tidak dimunculkan pada saat pertama kali bergabung.
- **Unlock Otomatis Setelah 2 Hari Berturut-turut (`2 Consecutive Task Days`)**: Begitu member mengisi/mencatat tugas kerja (*task* atau *timesheet*) selama **2 hari kalender berturut-turut**, menu **Gamifikasi & Hadiah** langsung muncul di sidebar dan fitur check-in harian serta klaim reward terbuka penuh.

### 📥 3. Re-upload Task Excel dengan Diff Engine & In-Place Update (Anti-Duplikasi)
- **Deteksi Perbedaan Field-by-Field (Smart Diff Tracking)**: Berkas Excel tugas yang pernah diunggah dapat diunggah kembali (file yang sama atau file revisi) tanpa menghasilkan data duplikat di sistem.
- **Pencocokan Identitas Multi-Kunci**: Tugas dicocokkan secara akurat melalui kode tugas resmi (`TK-xxxx`), tag indexing `code:xxxx`, kode asli spreadsheet, maupun kombinasi proyek dan normalisasi judul.
- **Visualisasi Pratinjau Diff & Filter Status**: Dialog import menyajikan kartu statistik (Total Baris, Tugas Baru, Diperbarui/Diff, Sama Persis, Error), tab filter status, serta pill highlight perubahan yang menunjukkan secara persis field mana yang diperbarui (Status, Progress, PIC, Tanggal, Milestone, Kendala, Solusi, Deskripsi).
- **In-Place Update Aman**: Pembaruan dilakukan langsung pada rekaman tugas yang ada (*in-place update*) dengan mempertahankan integritas `CompanyId`, riwayat sesi kerja, dan tag penanda.

### 📝 2. Kartu Catatan & Dokumentasi Terkait pada Halaman Detail/Edit Tugas (`/tasks/[id]`)
- **Kartu Dokumentasi Terintegrasi**: Pada halaman edit tugas (contoh: `/tasks/1626`), disediakan kartu khusus **"Catatan & Dokumentasi Terkait"** tepat di bawah riwayat sesi kerja.
- **Formulir Cepat (*Quick-Create Note*)**: Pengguna dapat langsung menulis catatan teknis, notula pembahasan, atau lampiran referensi yang secara otomatis tertaut (`taskId`) ke tugas yang sedang dibuka.
- **Tautan Cepat Dua Arah**: Kartu menampilkan daftar catatan yang terhubung dengan tombol pintas langsung ke `/notes?taskId=[id]`. Halaman `/notes` dilengkapi banner filter aktif interaktif dan tombol reset filter.

### 🏢 3. Multi-Company Isolation & Registrasi Berbasis Kode Perusahaan
- **Zero-Knowledge Privacy Registration (`/register`)**: Formulir registrasi tidak menampilkan daftar publik nama perusahaan untuk mencegah kebocoran informasi dan enumerasi klien. Pengguna memilih bergabung via kode perusahaan yang sudah ada (`ExistingCompanyCode`) atau mendaftarkan perusahaan baru.
- **Isolasi Data Ketat Multi-Tenant**: Seluruh kueri data (Proyek, Tugas, Timesheet, Presensi, Catatan, Anggota) secara ketat dibatasi berdasarkan `CompanyId` pengguna yang sedang login.
- **Otorisasi Penuh Administrator Sistem**: Administrator memiliki hak akses global lintas perusahaan dengan filter `companyId` pada modul Proyek, Tugas, dan Anggota Tim.

### 🔐 4. Keamanan Enterprise & Autentikasi JWT Bearer
- **JWT Bearer Token Architecture**: Otentikasi token JWT (HMAC-SHA256) dengan refresh token rotation dan validasi claims ketat.
- **Strict Swagger JWT Authorization**: Dokumentasi OpenAPI/Swagger UI di `/swagger` dilengkapi tombol modal **Authorize** untuk menguji endpoint berotentikasi Bearer JWT.
- **Brute-Force Lockout Protection**: Akun otomatis terkunci selama 30 menit jika gagal login 3x berturut-turut.

### 💼 5. Manajemen Proyek & Analitik Finansial
- **Pelacakan Keuangan Proyek (Project Financials)**: Pencatatan Pagu Anggaran (*Budget*) dan Biaya Aktual (*Actual Cost*) per proyek.
- **Indikator Visual Financial Burn Rate (%)**: Menampilkan serapan biaya secara real-time dengan kode warna dinamis: Hijau (<80%), Kuning/Amber (80-100%), dan Merah/Rose (>100% Peringatan Overbudget).
- **Alokasi Massal Tugas ke Proyek (Bulk Task Assignment)**: Modal checklist pada detail proyek untuk menugaskan sekumpulan tugas lepas ke dalam proyek dalam satu klik.

### 📊 6. Analitik Visual Distribusi Tugas Proyek & Pengurutan Hari Ini (`/tasks`)
- **Bagan Distribusi Tugas Proyek Interaktif (Stacked Bar & Donut)**: Visualisasi sebaran status tugas per proyek (Selesai, Berjalan, Belum Selesai, Terlambat) bertenaga Recharts. Mendukung toggle tampilan (Stacked Bar vs Donut) dan kemampuan interaktif **Click-to-Filter** langsung ke tabel daftar tugas di bawahnya.
- **Pengurutan Berbasis Hari Ini (Today-First Sorting)**: Secara otomatis memprioritaskan tugas yang memiliki batas waktu atau aktif hari ini pada urutan teratas (Tier 0), dilanjutkan dengan batas waktu terdekat.
- **Filter Tanggal Cepat**: Tersedia tombol chip filter cepat (`Semua Tanggal`, `Hari Ini / Sekarang`, `Minggu Ini`) serta indikator badge hijau menyala `Hari Ini` pada setiap baris tugas relevan.
- **Penyederhanaan Label**: Penyederhanaan label antarmuka menjadi **"Daftar Tugas"** yang lebih bersih dan profesional.

### ⏱️ 7. Timesheet, Multi-Timer, Floating Timer Bar & Grafik Beban Kerja
- **Pencatatan Jam Otomatis & Multi-Timer**: Menjalankan beberapa timer tugas bersamaan tanpa saling bertabrakan, terpantau langsung di bilah mengambang (*Floating Timer Bar*).
- **Grafik Batang Perbandingan Jam Kerja Anggota (`/reports`)**: Diagram batang komparatif interaktif di bagian atas halaman laporan yang menyajikan total jam kerja per anggota tim untuk mempermudah pemantauan alokasi beban kerja.
- **Input Durasi Cepat**: Tombol pintas penambahan jam kerja (+30m, +1h, +2h, +4h, +8h, Reset) langsung di formulir Task Studio.
- **Laporan Excel Timesheet Resmi (ClosedXML)**: Ekspor multi-sheet dengan rincian harian, rekapitulasi per proyek, konversi Man-Days, dan formula otomatis.

### 📅 8. Modul Presensi Terpadu & Rekonsiliasi Kehadiran Tim (`/attendance`)
- **Sinkronisasi Presensi Cerdas dari Tugas (8 Jam/Hari)**: Menghasilkan catatan kehadiran otomatis (8 jam WFO) dari tugas-tugas aktif anggota tim, melewati akhir pekan dan hari libur nasional.
- **Dukungan Tugas Aktif Berjalan**: Tugas yang masih berjalan (*In Progress*, dsb.) otomatis diperpanjang kehadirannya hingga hari ini (*today*).
- **Matriks Kehadiran Bulanan & Audit Harian Inklusif**: Penyajian matriks kehadiran staf lengkap 1..31 hari dan audit harian dengan resolusi multi-tenant yang inklusif untuk seluruh personel terdaftar (termasuk yang belum memiliki `CompanyId`), serta riwayat presensi mandiri bagi Administrator.

### 🎮 9. Standardisasi Modul Gamifikasi, Syarat 2 Hari Berturut-turut, 42 Master Badges Gaul & Streak
- **Syarat Kemunculan Menu Gamifikasi bagi Member (2 Hari Berturut-turut Mengisi Task)**: Menu **Gamifikasi & Hadiah** pada sidebar tidak muncul pertama kali bagi Member baru, dan otomatis terbuka setelah member mengisi task selama 2 hari kalender berturut-turut.
- **Standardisasi Tampilan & Navigasi Bersama**: Seluruh sub-halaman gamifikasi (`/gamification`, `/gamification/badges`, `/gamification/rewards`) mengadopsi struktur tata letak terpadu dengan header navigasi bersama (`gamification-nav.tsx`), glowing theme accents, dan 4 kartu metrik KPI standar (Total Poin, Level/Peringkat, Streak Hari, Total Lencana).
- **Koleksi 76 Master Badges Gaul (Kisaran Poin 10 – 100)**: Lencana prestasi bahasa gaul anak muda modern (*Si Paling Eksekutor*, *Kopi & Keringat*, *Jawara Timesheet*, *Pawang JSON*, *Dewa SQL*, *Sultan Check-In*, dll.) dengan rentang nilai lencana terstandarisasi antara **10 hingga 100 poin** berdasarkan tingkat kelangkaan (*Common*, *Rare*, *Epic*, *Legendary*).
- **Automated Badge Evaluation Engine**: Evaluasi otomatis metrik kerja nyata (tugas selesai, jam kerja, presensi WFO/WFH, catatan, kendala & solusi).
- **Aturan Streak & Reset 2 Hari**: Toleransi absen 2 hari berturut-turut sebelum streak di-reset ke Hari 1.
- **Milestone 30 Hari & Bonus 500 Poin**: Pengguna yang mencapai streak 30 hari berturut-turut mendapatkan bonus 500 poin dan hak mengklaim reward bulanan eksklusif.
- **Katalog Hadiah & Saldo Poin**: Penukaran poin (1 Poin = Rp 100) ke voucher pulsa/e-wallet, kopi, merchandise, dengan persetujuan Administrator.

### 📈 7. Audit Trail CRUD Line Chart & Filter Rentang Waktu (`/audit-trail`)
- **Grafik Garis Aktivitas CRUD Interaktif**: Endpoint `GET /api/audit-logs/crud-chart` memetakan seluruh aktivitas sistem ke dalam 4 kategori CRUD: Create (Hijau Emerald), Read (Biru Sky), Update (Kuning Amber), Delete (Merah Rose).
- **Filter Rentang Waktu Fleksibel**: Tombol pemilih rentang waktu interaktif (7 Hari, 14 Hari, dan 30 Hari Terakhir) disertai 4 kartu badge statistik total frekuensi operasi untuk audit keamanan real-time.

### 🎯 8. Dashboard Eksekutif & Eksklusi Cerdas Administrator (`/dashboard`)
- **Eksklusi Administrator dari Grafik Operasional**: Akun Administrator secara otomatis dikecualikan dari grafik produktivitas kerja dan distribusi tugas tim, memastikan metrik kinerja operasional tetap murni dan mencerminkan kontribusi tim pelaksana secara akurat.
- **Kartu Metrik & Widget Pengingat Check-In**: Rekapitulasi tugas aktif, jam kerja, presensi, serta spanduk pengingat streak harian terintegrasi.

### 📢 9. Modul Pengumuman Resmi & Modal Popup Terpadu
- **Pengelolaan Pengumuman oleh Administrator (`/announcements`)**: Admin mengelola pengumuman dengan status penayangan real-time, toggle switch aktif, dan live preview modal.
- **Kategori Pengumuman**: *Informasi Penting* (merah/rose urgent) dan *Pengumuman Umum* (ungu/indigo).
- **Anti-Overlap Sequencing Rule**: Dialog pengumuman tidak akan pernah bertumpuk dengan panduan pengguna atau tur spotlight.

### 🎨 10. 40 Tema Eye-Friendly & 5 Google Fonts Switcher
- **40 Tema Tampilan Dinamis**: 22 Tema Terang + 18 Tema Gelap ramah mata bertenaga CSS custom tokens.
- **Global Font Switcher**: 5 opsi Google Fonts pilihan (*Inter, Plus Jakarta Sans, Outfit, Poppins, Roboto*) instan tanpa reload halaman.
- **Tur Interaktif Layar (*Interactive Onboarding Tour*)**: 6 spotlight interaktif memandu pengguna baru.

### 🖥️ 11. Tata Letak Studio Bentang Penuh (Full-Width Responsive Studio Layout)
- **Desain Studio 12-Kolom Ergonomis**: Seluruh formulir kerja inti (Tugas, Proyek, Anggota, Catatan, Profil) mengadopsi struktur kanvas lebar (`w-full` dengan grid 8-kolom utama + 4-kolom sticky inspector).
- **Bilah Aksi Mengambang (*Sticky Bottom Action Bar*)**: Membentang penuh di bagian bawah layar memudahkan penyimpanan instan satu klik.

### 🧪 12. Paket Pengujian Mutu (QA) & E2E Test Matrix
- **Spreadsheet Pelacakan Interaktif ([`QA/Tracking_Test_Case_E2E_TrackerKerja.xlsx`](file:///c:/TEMP/VSCODE/TrackerKerjaModern/QA/Tracking_Test_Case_E2E_TrackerKerja.xlsx))**:
  - *Dashboard & Metrics*: Formula dinamis (`COUNTA`, `COUNTIF`, `% Completion`, `% Pass Rate`) dan tabel kemajuan 19 modul aplikasi.
  - *E2E Test Cases Master*: 72 skenario pengujian end-to-end terstruktur mencakup alur positif, negatif, keamanan RBAC, dan validasi data.
  - *Execution Cycles* & *Defect Log*.
- **Buku Panduan Standar QA ([`QA/README.md`](file:///c:/TEMP/VSCODE/TrackerKerjaModern/QA/README.md))**: Konvensi penamaan test case (`TC-[MODUL]-[NO]`), matriks keparahan defect, dan tata cara sign-off rilis.

### 🗄️ 13. Pemeliharaan Basis Data & Kompaksi Ruang Penyimpanan (VACUUM Engine)
- **Kompaksi Basis Data (`POST /api/settings/maintenance/shrink`)**: Menjalankan `VACUUM ANALYZE` (PostgreSQL) atau `VACUUM` (SQLite) untuk mereklamasi ruang penyimpanan disk pasca pembersihan data.
- **Inventori & Pembersihan Data Operasional (`POST /api/settings/maintenance/purge`)**: Opsi Reset Total dan Pembersihan Modular dengan proteksi ketat data master dan akun administrator.

---

## 🛠️ Teknologi & Arsitektur

| Komponen | Teknologi | Keterangan |
| :--- | :--- | :--- |
| **Frontend Framework** | Next.js 16 (React 19, TypeScript) | TurboPack bundler, App Router, Tailwind CSS, TailGrids UI Components |
| **Backend Framework** | ASP.NET Core 8.0 Web API | C# 12, Clean Architecture, Kestrel Web Server, .NET 8 LTS |
| **Database & ORM** | PostgreSQL 16 & SQLite (WAL Mode) | Entity Framework Core 8.0, Auto-seeding 42 Badges & Initial Rewards |
| **Autentikasi & Keamanan** | JWT Bearer Authentication | Token HMAC-SHA256, Refresh Token, Brute-Force Lockout Guard |
| **Containerization** | Docker & Docker Compose | Multi-container bridge network, persistent volumes (`pgdata`, `backend_uploads`) |
| **Engine Spreadsheet** | ClosedXML 0.104.2 | Format ARMS 21-kolom, Timesheet multi-sheet, Template Standar 9-kolom |
| **Dokumentasi API** | Swashbuckle OpenAPI (Swagger v3.1) | 100+ Endpoints terproteksi dengan Authorize Bearer Modal |
| **Styling & Theme** | CSS Custom Tokens & Google Fonts | 40 Dynamic Themes (22 Light + 18 Dark), 5 Google Fonts |
| **Client Libraries** | Lucide React, TanStack React Query, Sonner | Interaktivitas UI modern dan responsif |

---

## 🚀 Panduan Menjalankan Aplikasi

### 🐳 1. Menjalankan Menggunakan Docker (Sangat Disarankan)

Aplikasi dikemas dalam arsitektur multi-container siap produksi:

```bash
# Menjalankan kontainer di background (auto-build & auto-migrate DB)
docker compose up -d --build
```

#### Menggunakan Script Helper PowerShell (Windows):
```powershell
# Jalankan kontainer
.\docker-run.ps1 up

# Cek kesehatan koneksi PostgreSQL dan Backend API
.\docker-run.ps1 init-data

# Cek live streaming logs
.\docker-run.ps1 logs

# Cek status kontainer dan port
.\docker-run.ps1 status

# Hentikan kontainer
.\docker-run.ps1 down
```

> 📖 Untuk panduan lengkap Docker, volume data, backup, dan troubleshooting, lihat **[`DOCKER_GUIDE.md`](file:///c:/TEMP/VSCODE/TrackerKerjaModern/DOCKER_GUIDE.md)**.

---

### 💻 2. Menjalankan Mode Development Lokal

#### Menjalankan Backend (.NET 8):
```powershell
cd backend/src/TrackerKerja.WebApi
dotnet run --urls=http://localhost:5010
```

#### Menjalankan Frontend (Next.js 16):
```powershell
cd frontend
npm run dev
```

---

## 🌐 Endpoint & Akses Cepat

- **Frontend Web Application**: [http://localhost:3005](http://localhost:3005)
- **Backend Swagger REST API Documentation**: [http://localhost:5010/swagger](http://localhost:5010/swagger)
- **OpenAPI JSON Spec**: [http://localhost:5010/swagger/v1/swagger.json](http://localhost:5010/swagger/v1/swagger.json)
- **PostgreSQL Database**: Port `5571` (`trackerkerja_db`)

---

## 🔑 Kredensial Akun Bawaan (Default Demo Seeding)

Sistem telah dilengkapi dengan *clean default seeding* untuk pengujian dan evaluasi langsung:

### 🏢 Perusahaan Demo: **PT. Demo Aplikasi Sejahtera** (Kode: `DEMOAPP`)
Seluruh akun pengguna demo berikut menggunakan kata sandi bawaan yang seragam: **`Password123!`**

| Peran Akun | Alamat Email | Kata Sandi | Nama Lengkap | Jabatan / Role |
| :--- | :--- | :--- | :--- | :--- |
| **Frontend Developer** | `user.ui@demo.com` | `Password123!` | Frontend UI Specialist | Frontend Developer (Member) |
| **Backend Developer** | `user.backend@demo.com` | `Password123!` | Backend API Engineer | Backend Developer (Member) |
| **Project Manager** | `user.pm@demo.com` | `Password123!` | Project Manager Demo | Project Manager |

### 🛠️ Akun Administrator Bawaan (MaktabIT Technology - Kode: `MAKTABIT`)

| Peran Akun | Alamat Email | Kata Sandi | Nama Lengkap |
| :--- | :--- | :--- | :--- |
| **Super Administrator** | `admin@trackerkerja.local` | `AdminSecurePassword2026!` | Super Administrator |
| **System Administrator** | `admin@trackerkerja.com` | `AdminSecure@2026!!` | Administrator TrackerKerja |

> 📌 **Catatan Seeding**:
> - **2 Proyek Bawaan**: *Sistem Portal Layanan Pelanggan & Dashboard Terpadu* dan *Gateway Integrasi API Pembayaran & Transaksi Digital*.
> - **10 Tugas Contoh SDLC**: 5 tugas pada Proyek 1 dan 5 tugas pada Proyek 2, terdistribusi ke Frontend dan Backend.
> - **Data Bersih**: Tabel pengguna lama, riwayat presensi/timesheet, kalender, invoice, dan item invoice telah dikosongkan.
> - **Master Data Lengkap**: Seluruh master data perusahaan, hari libur nasional 2026, lencana gamifikasi, prioritas, status, kategori pekerjaan, dan kategori master item jasa/produk tetap utuh.

---

## 📚 Referensi Dokumentasi Lengkap

### Format Markdown (.md)
- 📐 **[`FSD.md`](FSD.md)** (atau [`documents/FSD_WORK_TRACKER_PRO.md`](documents/FSD_WORK_TRACKER_PRO.md)): **Dokumen Spesifikasi Fungsional (FSD)**, arsitektur modul, diagram Mermaid, tata letak studio bentang penuh, dan alur bisnis v4.9.
- 📘 **[`TSD.md`](TSD.md)** (atau [`documents/TSD_WORK_TRACKER_PRO.md`](documents/TSD_WORK_TRACKER_PRO.md)): **Dokumen Spesifikasi Teknis (TSD)**, controller & API retrieval procedures, arsitektur basis data relasional, katalog tabel, ERD lengkap, dan sample data v4.9.
- 📖 **[`USER_GUIDE.md`](USER_GUIDE.md)** (atau [`documents/USER_GUIDE.md`](documents/USER_GUIDE.md)): **Buku Panduan Pengguna (User Guide)** terpadu edisi v4.9 untuk Member, Client, Project Manager, dan Administrator.
- 🐳 **[`DOCKER_GUIDE.md`](DOCKER_GUIDE.md)**: Panduan lengkap Docker multi-container, persistent volumes, backup data, dan otomatisasi deployment v4.6.
- 🧪 **[`QA/README.md`](QA/README.md)**: Panduan pengujian mutu (QA), konvensi penamaan test case, prosedur rilis, dan standar pengujian end-to-end.
- 📊 **[`QA/Tracking_Test_Case_E2E_TrackerKerja.xlsx`](QA/Tracking_Test_Case_E2E_TrackerKerja.xlsx)**: Workbook spreadsheet pelacakan eksekutif 72 E2E Test Case dengan formula dinamis dan status tracking.
- 📮 **[`TrackerKerja_Postman_Collection.json`](TrackerKerja_Postman_Collection.json)**: Koleksi Postman 2.1 untuk pengujian otomatis 120+ REST API endpoints.
- 🌐 **[`TrackerKerja_Postman_Environment.json`](TrackerKerja_Postman_Environment.json)**: Environment Postman lokal.
