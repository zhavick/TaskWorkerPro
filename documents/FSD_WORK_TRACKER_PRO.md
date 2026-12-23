# DOKUMEN SPESIFIKASI FUNGSIONAL (FUNCTIONAL SPECIFICATION DOCUMENT - FSD)
## APLIKASI WORK TRACKER PRO (TRACKERKERJA)

---

### INFORMASI DOKUMEN
- **Nama Aplikasi**: Work Tracker Pro (TrackerKerja Modern)
- **Versi Dokumen**: 4.10 (Resumable Checkpoint Sync, Client Invoice `Sent` Notifications & Read-Only View, & Updated SIT/UAT QA Suite Edition)
- **Status**: Disetujui & Terimplementasi Penuh (Production-Ready)
- **Target Platform**: Web Application (Next.js 16 TurboPack Frontend / ASP.NET Core 8.0 Web API / Docker Multi-Container)
- **Basis Data**: Entity Framework Core 8.0 dengan PostgreSQL 16 & SQLite Database Engine
- **Engine Spreadsheet**: ClosedXML 0.104.2 (Format ARMS Resmi, Template Standar 26-Kolom Multi-Sheet `Task Tracker v2.xlsx`, & Timesheet Personal)
- **Dokumentasi REST API**: OpenAPI 3.0 via Swashbuckle Swagger UI (`/swagger`) dengan Strict JWT Bearer Authorization & Postman Collection (125+ Endpoints)
- **Repositori Source Code**: [https://github.com/zhavick/TaskWorkerPro.git](https://github.com/zhavick/TaskWorkerPro.git) (Branch `modern`)
- **Tanggal Rilis & Pembaruan**: 23 Desember 2026

---

## DAFTAR ISI
1. [Pendahuluan & Lingkup Sistem](#1-pendahuluan--lingkup-sistem)
2. [Arsitektur Sistem, Infrastruktur Container & Dashboard Analytics](#2-arsitektur-sistem-infrastruktur-container--dashboard-analytics)
3. [Entity Relationship Diagram (ERD) & Struktur Database](#3-entity-relationship-diagram-erd--struktur-database)
4. [Role-Based Access Control (RBAC) & Matriks Hak Akses](#4-role-based-access-control-rbac--matriks-hak-akses)
5. [Flow Proses & Spesifikasi Modul](#5-flow-proses--spesifikasi-modul)
   - [5.1 Modul Autentikasi Ganda (Dual Auth), Keamanan Sesi, Admin Approval & Multi-Tenancy](#51-modul-autentikasi-ganda-dual-auth-keamanan-sesi-admin-approval--multi-tenancy)
     - [5.1.1 Arsitektur Autentikasi Ganda: Cookie Web & JWT Bearer Token](#511-arsitektur-autentikasi-ganda-cookie-web--jwt-bearer-token)
     - [5.1.2 Keamanan Sesi & Auto-Logout Inaktivitas 1 Jam](#512-keamanan-sesi--auto-logout-inaktivitas-1-jam)
     - [5.1.3 Alur Persetujuan Registrasi Pengguna Baru (Admin Approval Workflow)](#513-alur-persetujuan-registrasi-pengguna-baru-admin-approval-workflow)
     - [5.1.4 Modul Multi-Tenancy Organisasi, Default MaktabIT Seeding & Company Isolation](#514-modul-multi-tenancy-organisasi-default-maktabit-seeding--company-isolation)
   - [5.2 Modul Sistem Desain Responsif & Mobile Navigation](#52-modul-sistem-desain-responsif--mobile-navigation)
   - [5.3 Modul Sistem Tema Tampilan Dinamis (40 Tema) & Global Font Switcher (5 Google Fonts)](#53-modul-sistem-tema-tampilan-dinamis-40-tema--global-font-switcher-5-google-fonts)
   - [5.4 Modul Manajemen Proyek & Kategori](#54-modul-manajemen-proyek--kategori)
   - [5.5 Modul Manajemen Tugas, Visualisasi Distribusi Proyek, Pengurutan Hari Ini & Penyatuan Timesheet Manual](#55-modul-manajemen-tugas-visualisasi-distribusi-proyek-pengurutan-hari-ini--penyatuan-timesheet-manual)
   - [5.6 Modul Kanban Board Interaktif & Mobile Segmented Switcher](#56-modul-kanban-board-interaktif--mobile-segmented-switcher)
   - [5.7 Modul Timesheet, Multi-Timer Serentak, Grafik Beban Kerja & Laporan Personal Excel (.xlsx)](#57-modul-timesheet-multi-timer-serentak-grafik-beban-kerja--laporan-personal-excel-xlsx)
   - [5.8 Modul Presensi & Rekonsiliasi Absensi Tim (Attendance Management)](#58-modul-presensi--rekonsiliasi-absensi-tim-attendance-management)
   - [5.9 Modul Catatan & Multi-File Upload Terorganisir Folder Pengguna](#59-modul-catatan--multi-file-upload-terorganisir-folder-pengguna)
   - [5.10 Modul Import & Export Excel (Filter Periode, Format Standar, Format ARMS)](#510-modul-import--export-excel-filter-periode-format-standar-format-arms)
   - [5.11 Modul Anggota Tim (Member), Direktori Pure Grid Card, Banner Profil & Hapus Permanen Akun](#511-modul-anggota-tim-member-direktori-pure-grid-card-banner-profil--hapus-permanen-akun)
   - [5.12 Modul Audit Trail, Aktivitas Sistem & Line Chart CRUD Interaktif](#512-modul-audit-trail-aktivitas-sistem--line-chart-crud-interaktif)
   - [5.13 Modul Master Data (Prioritas, Status & Milestone SDLC)](#513-modul-master-data-prioritas-status--milestone-sdlc)
   - [5.14 Modul Kalender Tugas Interaktif & Role-Based Scope Filter](#514-modul-kalender-tugas-interaktif--role-based-scope-filter)
   - [5.15 Modul SQL Beautifier & Query Tools](#515-modul-sql-beautifier--query-tools)
   - [5.16 Modul Multi-Instance Synchronization 500MB, Air-Gapped Package & Clean Data Engine](#516-modul-multi-instance-synchronization-500mb-air-gapped-package--clean-data-engine)
   - [5.17 Modul RESTful API (120+ Endpoints) & Strict Swagger JWT Bearer Authorization](#517-modul-restful-api-120-endpoints--strict-swagger-jwt-bearer-authorization)
   - [5.18 Modul Integrasi Server Email (SMTP) & Sub-Modul Template Email Event](#518-modul-integrasi-server-email-smtp--sub-modul-template-email-event)
   - [5.19 Pembaruan Navigasi, Branding Login Lottie Kustom, Onboarding Tour & Sticky Floating Save Bar](#519-pembaruan-navigasi-branding-login-lottie-kustom-onboarding-tour--sticky-floating-save-bar)
   - [5.20 Modul Gamifikasi, Standarisasi Antarmuka Terpadu, Daily Check-In, Master Badge Gaul & Klaim Hadiah](#520-modul-gamifikasi-standarisasi-antarmuka-terpadu-daily-check-in-master-badge-gaul--klaim-hadiah)
   - [5.21 Modul Tata Letak Studio Bentang Penuh (Full-Width Responsive Studio Layout)](#521-modul-tata-letak-studio-bentang-penuh-full-width-responsive-studio-layout)
   - [5.22 Paket Pengujian Mutu (Quality Assurance - QA) & Matriks Pelacakan End-to-End](#522-paket-pengujian-mutu-quality-assurance---qa--matriks-pelacakan-end-to-end)
   - [5.23 Modul Pengumuman Resmi & Modal Popup Terpadu (Announcement Module)](#523-modul-pengumuman-resmi--modal-popup-terpadu-announcement-module)
   - [5.24 Modul Panduan Pengguna Interaktif (Interactive User Guide & Role-Based Documentation)](#524-modul-panduan-pengguna-interaktif-interactive-user-guide--role-based-documentation)
   - [5.25 Modul Deteksi, Peringatan Dashboard & Pembersihan Duplikasi Tugas Redundan (Anti-Redundancy & Double-Entry Prevention)](#525-modul-deteksi-peringatan-dashboard--pembersihan-duplikasi-tugas-redundan-anti-redundancy--double-entry-prevention)
   - [5.26 Modul Invoice & Penagihan (Registrasi Instan Perusahaan, Master Item Jasa & Dokumen Cetak PDF A4)](#526-modul-invoice--penagihan-registrasi-instan-perusahaan-master-item-jasa--dokumen-cetak-pdf-a4)
   - [5.27 Modul Kuota Penyimpanan Perusahaan & Batas Ukuran File (Company Storage Limits)](#527-modul-kuota-penyimpanan-perusahaan--batas-ukuran-file-company-storage-limits)
   - [5.28 Modul Pembayaran Invoice & Kas Masuk (Invoice Payments & Incoming Cash Ledger)](#528-modul-pembayaran-invoice--kas-masuk-invoice-payments--incoming-cash-ledger)
6. [Spesifikasi Non-Fungsional, Keamanan & Privasi Data](#6-spesifikasi-non-fungsional-keamanan--privasi-data)
7. [Panduan Docker Containerization, Git Repository & Deployment](#7-panduan-docker-containerization-git-repository--deployment)
8. [Lampiran A: Pembaruan Fungsional v4.6](#lampiran-a-pembaruan-fungsional-v46)
9. [Lampiran B: Pembaruan Fungsional v4.7](#lampiran-b-pembaruan-fungsional-v47)
10. [Lampiran C: Pembaruan Fungsional v4.8](#lampiran-c-pembaruan-fungsional-v48)
11. [Lampiran D: Pembaruan Fungsional v4.9](#lampiran-d-pembaruan-fungsional-v49)

---

## 1. PENDAHULUAN & LINGKUP SISTEM

### 1.1 Latar Belakang
**Work Tracker Pro (TrackerKerja)** adalah platform manajemen tugas kerja, pelacakan waktu (timesheet), presensi kerja (attendance), dokumentasi teknis, utilitas database/SQL, dan analitik kinerja tim terintegrasi yang dirancang untuk mendukung operasional rekayasa perangkat lunak modern. Aplikasi dapat dijalankan secara mandiri (.NET runtime) maupun dikemas dalam container Docker Linux yang ringan, portable, dan siap produksi di lingkungan on-premise maupun cloud multi-instance.

### 1.2 Tujuan Sistem
1. **Visibilitas Operasional Penuh**: Status tugas real-time, beban kerja tim, log kendala operasional (*Obstacle*), dan solusi teknis (*Solution*).
2. **Hierarki Tugas**: Relasi terstruktur antara tugas induk (*Parent Task*) dan sub-tugas (*Child Task*).
3. **Pencatatan Jam Kerja & Multi-Timer**: Pelacakan jam kerja fleksibel dengan kemampuan menjalankan multi-timer serentak per user serta ekspor laporan timesheet personal Excel multi-sheet terproteksi.
4. **Presensi Terintegrasi & Rekonsiliasi**: Pencatatan kehadiran harian (Check-in/Check-out, WFH, Izin, Sakit, Cuti) dengan rekapitulasi tim bagi manajemen.
5. **Kalender Tugas dengan Kontrol Hak Akses**: Visualisasi deadline tugas dengan pembatasan hak akses berbasis peran (User hanya melihat tugas sendiri, Admin dapat memilih tugas sendiri atau seluruh tim).
6. **Utilitas Developer Terintegrasi**: SQL Beautifier, Validator, dan Minifier mendukung 15+ dialek database tanpa memerlukan tool pihak ketiga eksternal.
7. **Sinkronisasi Multi-Instance**: Dukungan sinkronisasi data antar node lokal ke server Host Induk terpusat secara online via REST API maupun offline via SQL Dump.
8. **Interoperabilitas Enterprise**: Pertukaran data spreadsheet format ARMS (21 kolom) dan format standar (9 kolom) dengan filter periode waktu dinamis.
9. **Responsivitas Multi-Device**: Antarmuka adaptif dengan off-canvas drawer, glassmorphic bottom bar, dan segmented kanban column switcher pada perangkat seluler.
10. **Ekosistem API Modern**: RESTful API lengkap (80+ endpoint) terdokumentasi OpenAPI Swagger v3.0 dan Postman Collection.

---

## 2. ARSITEKTUR SISTEM & INFRASTRUKTUR CONTAINER

Aplikasi dibangun menggunakan pola arsitektur **Multi-Tier Model-View-Controller (MVC) & RESTful Web API** yang di-enkapsulasi di dalam **Docker Container** dengan proteksi keamanan terstandarisasi enterprise:

```mermaid
flowchart TB
    subgraph ClientTier["1. PRESENTATION TIER (CLIENT-SIDE / RESPONSIVE)"]
        UI_Desktop["Desktop Web Interface (Sidebar & Multi-Column Grid)"]
        UI_Mobile["Mobile & Tablet UI (Off-Canvas Drawer, Glass Bottom Nav)"]
        ThemeFont_Engine["Theme & Font Engine (40 Tema Tampilan & 5 Google Fonts)"]
        Session_Guard["Session Inactivity Guard (session-manager.js - 1 Jam Timeout)"]
        Grid_Manager["AJAX Grid Table Manager (ajax-grid-manager.js - Zero Reload)"]
        Tour_Engine["Interactive Onboarding Tour (onboarding-tour.js - 6 Spotlights)"]
        JS_Libs["SortableJS / FullCalendar / Chart.js / Quill.js / CodeMirror / Lottie"]
        API_Consumers["REST API Clients / Swagger UI (Bearer JWT) / Postman / Node Sync"]
    end

    subgraph ContainerTier["2. APPLICATION CONTAINER TIER (DOCKER / ASP.NET CORE 8.0)"]
        Kestrel["Kestrel Web Server (Listening on Port 5000 / 8080)"]
        Pipeline["ASP.NET Core Middleware Pipeline (Dual Auth: Cookie + JWT Bearer, Routing, CORS)"]
        AuditFilter["Global AuditLogActionFilter (Audit Trail Logger)"]
        
        subgraph ControllersGroup["Controllers Layer"]
            MVC_Controllers["MVC Controllers:\n- HomeController / TaskController / ProjectController\n- NoteController / TimesheetController / AttendanceController\n- ImportController / CalendarController / SqlToolsController\n- MemberController / AuditTrailController / MasterDataController\n- ConfigurationController / JsonToolsController / UserGuideController\n- AccountController (Dual Auth & Login Lottie Redesign)"]
            API_Controllers["REST API Controllers (/api/*):\n- AuthApiController / TasksApiController / ProjectsApiController\n- NotesApiController / TimesheetsApiController / AttendanceApiController\n- CalendarApiController / SqlToolsApiController / SyncApiController\n- MembersApiController / ReportsApiController / MasterDataApiController\n- ConfigurationApiController / NotificationsApiController / EmailConfigApiController"]
        end

        SwaggerEngine["Swashbuckle OpenAPI / Strict Swagger Engine (JWT Bearer Authorize Modal)"]
        Services["Domain Engines & Services:\n- ClosedXML Spreadsheet Engine (ARMS 21-Kolom, Standard, Timesheet)\n- Storage & Cover Engine (wwwroot/uploads/{avatars, covers, notes})\n- Active Multi-Timer Synchronizer (Concurrent Timer Session)\n- DatabaseSyncService & FileAttachmentSyncService (Host Induk Sync)\n- Background-Safe EmailService (SMTP Engine with 7 Event Templates)\n- Attendance & WorkHour Calculator Engine\n- TaskPermissionService & JwtService (Token Generator & Validator)"]
        EFCore["Entity Framework Core 8.0 (AppDbContext SQLite Engine)"]
    end

    subgraph HostPersistence["3. STORAGE & HOST PERSISTENCE TIER (DOCKER VOLUMES)"]
        DB_Volume[("Host Volume: ./db_data/\nContainer: /app/data/trackerkerja.db\n(SQLite Database Engine)")]
        Upload_Volume["Host Volume: ./uploads/\nContainer: /app/wwwroot/uploads/\n- /uploads/avatars/\n- /uploads/covers/\n- /uploads/notes/{username}/"]
    end

    UI_Desktop <--> |HTTP GET & POST / AJAX| Kestrel
    UI_Mobile <--> |HTTP GET & POST / Touch Gestures| Kestrel
    API_Consumers <--> |REST JSON with Bearer JWT / HTTPS| Kestrel

    Kestrel --> Pipeline
    Pipeline --> AuditFilter
    AuditFilter --> MVC_Controllers & API_Controllers
    Pipeline --> SwaggerEngine

    MVC_Controllers & API_Controllers --> Services
    Services --> EFCore
    EFCore <--> |Read / Write SQL| DB_Volume
    Services <--> |Physical Disk I/O| Upload_Volume
```

### 2.1 Modul Dashboard Eksekutif & Eksklusi Cerdas Akun Administrator
Dashboard utama (`/dashboard`) berfungsi sebagai pusat pemantauan performa kerja terintegrasi:
- **Eksklusi Akun Administrator dari Metrik Operasional Tim**:
  - Akun dengan peran `Administrator` / `Admin` secara otomatis dikecualikan dari diagram tren produktivitas harian/mingguan (`GetProductivityChart`) dan distribusi status tugas anggota tim (`GetDistribution`).
  - **Rasional & Nilai Bisnis**: Akun administrator memegang otoritas manajerial dan pemeliharaan teknis sistem, bukan pelaksana tugas operasional langsung di lapangan. Pengecualian ini menjamin visualisasi kapasitas kerja, utilisasi jam, dan pembagian tugas mencerminkan kondisi riil anggota tim pelaksana tanpa bias administratif.
- **Kartu Metrik Kinerja Terpadu**: Menyajikan 4 ringkasan utama: *Tugas Aktif*, *Proyek Berjalan*, *Total Jam Kerja Terkumpul*, dan *Persentase Kehadiran Presensi Tim*.
- **Widget Spanduk Pengingat Streak Gamifikasi**: Terhubung langsung ke modul gamifikasi untuk mengingatkan batas toleransi streak 2 hari dan memfasilitasi daily check-in satu klik.

---

## 3. ENTITY RELATIONSHIP DIAGRAM (ERD) & STRUKTUR DATABASE

```mermaid
erDiagram
    Companies ||--o{ AspNetUsers : "employs"
    Companies ||--o{ Projects : "owns"
    Companies ||--o{ WorkTasks : "scopes"
    Companies ||--o{ WorkNotes : "stores"

    AspNetUsers ||--o{ WorkTasks : "assigned_to"
    AspNetUsers ||--o{ WorkSessions : "logs_time"
    AspNetUsers ||--o{ AttendanceRecords : "logs_attendance"
    AspNetUsers ||--o{ WorkNotes : "authors"
    AspNetUsers ||--o{ NoteAttachments : "uploads"
    AspNetUsers ||--o{ AuditLogs : "triggers"
    AspNetUsers ||--o{ UserBadges : "earns"

    Projects ||--o{ WorkTasks : "contains"
    Categories ||--o{ WorkTasks : "classifies"

    WorkTasks ||--o{ WorkTasks : "parent_of_subtasks"
    WorkTasks ||--o{ WorkSessions : "tracks_time"
    WorkTasks ||--o{ WorkNotes : "has_documentation"

    WorkNotes ||--o{ NoteAttachments : "includes_files"

    MasterPriorities ||--o{ WorkTasks : "sets_priority"
    MasterStatuses ||--o{ WorkTasks : "sets_status"
    MasterMilestones ||--o{ WorkTasks : "sets_milestone"

    Companies {
        int Id PK
        string Name
        string Code
        string Description
        string Address
        string ContactEmail
        datetime CreatedAt
    }

    EmailTemplates {
        int Id PK
        string EventCode
        string EventName
        string Category
        string Subject
        string BodyHtml
        string AvailableVariables
        bool IsActive
        datetime CreatedAt
        datetime UpdatedAt
    }

    AspNetUsers {
        string Id PK
        string FullName
        string Email
        string JobTitle
        string AvatarColor
        string ProfilePictureUrl
        string CoverPictureUrl
        int CompanyId FK
        bool IsApproved
        datetime ApprovedAt
        string ApprovedByUserId
        string RejectionReason
        datetime CreatedAt
    }

    UserBadges {
        int Id PK
        string UserId FK
        int BadgeId FK
        datetime UnlockedAt
        bool IsFeatured
        string AwardedBy
    }

    Projects {
        int Id PK
        string Name
        string Description
        string Color
        int Status
        int CompanyId FK
        string ClientName
        string ProjectManagerId FK
        decimal Budget
        decimal ActualCost
        string Tags
        datetime Deadline
        datetime CreatedAt
    }

    WorkTasks {
        int Id PK
        int ProjectId FK
        int CategoryId FK
        string AssignedToUserId FK
        int ParentTaskId FK
        int CompanyId FK
        string Title
        string Description
        int Priority
        int Status
        int Progress
        string Milestone
        string Obstacle
        string Solution
        datetime StartDate
        datetime DueDate
        datetime CreatedAt
        datetime UpdatedAt
    }

    WorkSessions {
        int Id PK
        int TaskId FK
        string UserId FK
        datetime StartTime
        datetime EndTime
        int Duration
        string Notes
    }

    AttendanceRecords {
        int Id PK
        string UserId FK
        datetime Date
        datetime CheckInTime
        datetime CheckOutTime
        string Status
        int WorkHoursMinutes
        string Notes
        string Location
        datetime CreatedAt
        datetime UpdatedAt
    }

    WorkNotes {
        int Id PK
        int TaskId FK
        string AuthorUserId FK
        string Title
        string ContentHtml
        string Category
        string Color
        bool IsPinned
        datetime CreatedAt
        datetime UpdatedAt
    }

    NoteAttachments {
        int Id PK
        int NoteId FK
        string UploadedByUserId FK
        string FileName
        string FilePath
        int FileSize
        string ContentType
        string FileExtension
        datetime UploadedAt
    }

    AuditLogs {
        int Id PK
        string UserId
        string UserEmail
        string ControllerName
        string ActionName
        string HttpMethod
        string Path
        int StatusCode
        int DurationMs
        datetime Timestamp
    }

    MasterMilestones {
        int Id PK
        string Name
        string Phase
        string Color
        string Icon
        int OrderIndex
        string Description
        bool IsDefault
    }

    MasterPriorities {
        int Id PK
        string Name
        string Color
        string Icon
        int OrderIndex
        string Description
        bool IsDefault
    }

    MasterStatuses {
        int Id PK
        string Name
        string Color
        bool IsDoneState
        int OrderIndex
        string Description
        bool IsDefault
    }

    DailyCheckIns {
        int Id PK
        string UserId FK
        date CheckInDate
        datetime CheckInTime
        int PointsEarned
        int StreakDay
        bool IsMonthlyMilestone
        string Notes
    }

    RewardItems {
        int Id PK
        string Name
        string Description
        int PointCost
        int Stock
        string Category
        string Icon
        string Color
        bool IsActive
        bool IsMonthlyMilestoneReward
        int OrderIndex
    }

    RewardClaims {
        int Id PK
        string UserId FK
        int RewardItemId FK
        int PointsSpent
        decimal PointValueSnapshot
        decimal RupiahEquivalent
        int Status
        string UserNotes
        string AdminNotes
        datetime ClaimedAt
        datetime ProcessedAt
        string ProcessedByUserId FK
    }

    MasterBadges {
        int Id PK
        string Code UK
        string Name
        string Description
        string Category
        string Icon
        string Color
        int Points
        int Rarity
        int TriggerType
        int TriggerThreshold
        bool IsActive
    }
```

---

## 4. ROLE-BASED ACCESS CONTROL (RBAC) & MATRIKS HAK AKSES

| Modul / Operasi | Administrator | Project Manager | System Analyst | Technical Writer | User Biasa |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **Login, Profil & Dashboard** | ✅ Akses Penuh | ✅ Akses | ✅ Akses | ✅ Akses | ✅ Akses |
| **Buat & Ubah Tugas Sendiri** | ✅ Akses Penuh | ✅ Akses | ✅ Akses | ✅ Akses | ✅ Akses |
| **Ubah Tugas Anggota Lain** | ✅ Akses Penuh | ✅ Akses *(Sesama Perusahaan)* | ✅ Akses *(Elevated)* | ✅ Akses *(Elevated)* | ❌ Dilarang |
| **Penyatuan Edit Tugas & Jam Kerja**| ✅ Akses Penuh | ✅ Akses *(Sesama Perusahaan)* | ✅ Akses *(Elevated)* | ✅ Akses *(Elevated)* | ✅ Akses *(Tugas Sendiri)* |
| **Mulai Timer pada Tugas Lain**| ✅ Akses Penuh | ✅ Akses *(Sesama Perusahaan)* | ✅ Akses *(Elevated)* | ✅ Akses *(Elevated)* | ❌ Dilarang |
| **Multi-Timer Serentak Sendiri**| ✅ Akses Penuh | ✅ Akses | ✅ Akses | ✅ Akses | ✅ Akses |
| **Presensi Mandiri (Check-in/out)**| ✅ Akses Penuh | ✅ Akses | ✅ Akses | ✅ Akses | ✅ Akses |
| **Rekonsiliasi Presensi Tim**| ✅ Akses Penuh | ❌ Dilarang | ❌ Dilarang | ❌ Dilarang | ❌ Dilarang |
| **Filter Kalender: Semua Tim**| ✅ Akses Penuh | ✅ Akses Tim Perusahaan | ❌ Terkunci Mandiri | ❌ Terkunci Mandiri | ❌ Terkunci Mandiri |
| **Filter Kalender: Tugas Sendiri**| ✅ Akses Penuh | ✅ Akses | ✅ Akses | ✅ Akses | ✅ Akses |
| **SQL Beautifier & Query Tools**| ✅ Akses Penuh | ✅ Akses | ✅ Akses | ✅ Akses | ✅ Akses |
| **Kustomisasi Banner Cover Profil**| ✅ Akses Penuh | ✅ Akses | ✅ Akses | ✅ Akses | ✅ Akses |
| **Multi-Instance Host Induk Sync**| ✅ Akses Penuh | ❌ Dilarang | ❌ Dilarang | ❌ Dilarang | ❌ Dilarang |
| **Ekspor Timesheet Personal** | ✅ Akses Penuh | ✅ Akses | ✅ Akses | ✅ Akses | ✅ Akses |
| **Hapus Tugas Sendiri** | ✅ Akses Penuh | ✅ Akses | ✅ Akses | ✅ Akses | ✅ Akses |
| **Hapus Tugas Orang Lain** | ✅ Akses Penuh | ❌ Dilarang | ❌ Dilarang | ❌ Dilarang | ❌ Dilarang |
| **Ekspor Excel (Standard & ARMS)**| ✅ Akses Penuh | ✅ Akses | ✅ Akses | ✅ Akses | ✅ Akses |
| **Manajemen Proyek (CRUD)** | ✅ Akses Penuh | ✅ Akses *(Proyek Perusahaan)* | ❌ Dilarang | ❌ Dilarang | ❌ Dilarang |
| **Import Tugas Excel** | ✅ Akses Penuh | ✅ Akses *(Tugas Perusahaan)* | ❌ Dilarang | ❌ Dilarang | ❌ Dilarang |
| **Manajemen Member & Reset Password**| ✅ Akses Penuh | ❌ Dilarang | ❌ Dilarang | ❌ Dilarang | ❌ Dilarang |
| **Hapus Permanen Anggota (Permanent Delete)**| ✅ Akses Penuh | ❌ Dilarang | ❌ Dilarang | ❌ Dilarang | ❌ Dilarang |
| **Master Data (Prioritas, Status, SDLC)**| ✅ Akses Penuh | ❌ Dilarang | ❌ Dilarang | ❌ Dilarang | ❌ Dilarang |
| **Konfigurasi & Audit Trail**| ✅ Akses Penuh | ❌ Dilarang | ❌ Dilarang | ❌ Dilarang | ❌ Dilarang |
| **Pengaturan SMTP & Email Templates**| ✅ Akses Penuh | ❌ Dilarang | ❌ Dilarang | ❌ Dilarang | ❌ Dilarang |

---

## 5. FLOW PROSES & SPESIFIKASI MODUL

### 5.1 Modul Autentikasi Ganda (Dual Auth), Keamanan Sesi, Admin Approval & Multi-Tenancy
- Menggunakan **ASP.NET Core Identity** terintegrasi EF Core SQLite, dikombinasikan dengan sistem arsitektur otentikasi ganda modern (*Dual Authentication Pipeline*).
- Manajemen password hashing (PBKDF2), lockout policies, dan token manajemen.
- Upload foto avatar tersimpan di `wwwroot/uploads/avatars/` dan cover profil di `wwwroot/uploads/covers/`.

#### 5.1.1 Arsitektur Autentikasi Ganda: Cookie Web & JWT Bearer Token
- **Cookie Session untuk Web Browser**:
  - Menggunakan skema `IdentityConstants.ApplicationScheme` dengan cookie terenkripsi (`AspNetCore.Identity.Application`).
  - Dilengkapi *Sliding Expiration* dan proteksi `SameSite = Lax` serta `HttpOnly`.
- **JWT (JSON Web Token) untuk RESTful API & Integrasi**:
  - Menggunakan skema `JwtBearerDefaults.AuthenticationScheme` dengan algoritma enkripsi simetris `HmacSha256` (`Jwt__Key`).
  - Endpoint `POST /api/auth/login` menghasilkan token JWT lengkap dengan klaim standar (`sub`, `email`, `jti`, `name`, `role`, `companyId`) dan waktu kedaluwarsa dinamis.
  - Seluruh REST API (`/api/*`) mewajibkan header `Authorization: Bearer <token>` atau API Key terproteksi.
  - Integrasi OpenAPI/Swagger UI menyertakan tombol dialog modal *Authorize* standar industri untuk pengujian endpoint API berotentikasi Bearer JWT.

#### 5.1.2 Keamanan Sesi & Auto-Logout Inaktivitas 1 Jam
- **Mesin Deteksi Idle Client-Side (`session-manager.js`)**:
  - Mengawasi interaksi pengguna secara real-time melalui event handler (`mousedown`, `mousemove`, `keydown`, `scroll`, `touchstart`, `click`) dengan mekanisme *event throttling* 3000ms untuk efisiensi CPU.
  - **Batas Waktu Inaktivitas (Timeout)**: 60 menit (1 Jam) tanpa aktivitas pengguna.
  - **Peringatan Dini Interaktif (Warning Modal)**: Pada menit ke-55 (5 menit sebelum penguncian sesi), sistem menampilkan dialog modal peringatan dengan hitung mundur detik visual (*visual countdown timer*) dan tombol aksi "Lanjutkan Sesi".
  - **Penguncian & Pengalihan Otomatis**: Jika hitung mundur berakhir tanpa interaksi, sistem secara otomatis menghapus sesi lokal dan mengalihkan pengguna ke `/Account/Login?reason=timeout` disertai banner pemberitahuan sesi kedaluwarsa demi keamanan data kerja.
- **Tombol Profil Dropdown Navbar**:
  - Tombol profil dropdown navbar (`#userProfileDropdownBtn`) menampilkan avatar, nama lengkap, badge jabatan, menu pintasan ke profil, kustomisasi cover, pemilih tema, dan tombol logout aman.

#### 5.1.3 Alur Persetujuan Registrasi Pengguna Baru (Admin Approval Workflow)
- **Registrasi Akun Baru**: Pengguna mendaftar melalui form web (`/Account/Register`) atau REST API (`POST /api/auth/register`). Akun baru secara bawaan memiliki atribut `IsApproved = false`.
- **Proteksi Akses (Blocking)**:
  - Sebelum disetujui, akun tidak diizinkan masuk ke sistem.
  - Percobaan login melalui Web UI akan diarahkan ke halaman login dengan pesan notifikasi kuning informatif: *"Pendaftaran Anda berhasil dan akun Anda sedang menunggu persetujuan (approval) dari Administrator."*
  - Percobaan login melalui REST API (`POST /api/auth/login`) akan langsung ditolak dengan status **HTTP 403 Forbidden** dan pesan rincian menunggu approval.
- **Tinjauan & Verifikasi Administrator**:
  - Administrator menerima notifikasi email otomatis event `ADMIN_NEW_USER_ALERT`.
  - Administrator dapat melihat daftar pendaftar yang menunggu approval di tab khusus pada direktori Anggota (`/Member`) atau melalui REST API `GET /api/members?isApproved=false`.
- **Tindakan Persetujuan / Penolakan**:
  - **Persetujuan (Approve)**: Admin menekan tombol *Setujui Akun* atau memanggil API `POST /api/members/{id}/approve`. Field `IsApproved` diubah menjadi `true`, `ApprovedAt` mencatat waktu persetujuan, dan `ApprovedByUserId` mencatat admin penanggung jawab. Sistem secara otomatis mengirimkan email konfirmasi `USER_APPROVED` kepada pengguna bersangkutan.
  - **Penolakan (Reject)**: Admin dapat menolak pendaftaran disertai catatan alasan penolakan (`RejectionReason`) melalui Web UI atau API `POST /api/members/{id}/reject`. Sistem mengirimkan email pemberitahuan penolakan `USER_REJECTED` dan menghapus rekaman registrasi akun.

#### 5.1.4 Modul Multi-Tenancy Organisasi, Default MaktabIT Seeding & Company Isolation
- **Penetapan MaktabIT Technology sebagai Tenant & Home Company Default**:
  - Entitas **MaktabIT Technology** (`MAKTABIT`, ID: 4) ditetapkan secara baku sebagai *default tenant* dan *home company* bagi akun Administrator sistem (`admin@trackerkerja.local`).
  - Entitas perusahaan non-operasional terdahulu (*Wahana Central Holding*) telah dihapus permanen dari basis data, dan seluruh keterkaitan data transaksional dialihkan secara aman ke MaktabIT Technology.
  - Skrip inisialisasi basis data (`DbInitializer.cs`, `02_init_seed.sql`, dan `03_demo_seed.sql`) secara otomatis menyertakan MaktabIT Technology ke dalam *master seed*, sehingga setiap deployment kontainer baru langsung memiliki entitas dan akun admin yang valid tanpa dependensi manual.
- **Pembersihan Redundansi & Duplikasi Akun Mock User Lintas Perusahaan**:
  - Mengeliminasi duplikasi data nama-nama user mock/dummy yang sebelumnya terduplikasi antara entitas Elistec dan holding, menjamin setiap personil memiliki identitas unik dan terasosiasi pada perusahaan yang tepat.
- **Registrasi Berbasis Kode Perusahaan (Zero-Knowledge Privacy Protection)**:
  - Antarmuka registrasi publik (`/Account/Register`) **tidak menampilkan daftar nama perusahaan yang sudah terdaftar** untuk mencegah kebocoran informasi dan enumerasi entitas klien oleh pihak luar.
  - Alur pendaftaran menyediakan 2 tab terpisah:
    1. **Masukkan Kode Perusahaan (`CompanyOption = existing`)**: Calon pengguna wajib menginput kode perusahaan yang sah (`ExistingCompanyCode`, otomatis diformat uppercase). Sistem memverifikasi kecocokan kode di database; jika tidak ditemukan, registrasi ditolak dengan pesan peringatan.
    2. **Daftarkan Perusahaan Baru (`CompanyOption = new`)**: Calon pengguna mendaftarkan entitas perusahaan baru dengan melengkapi Nama Perusahaan (`NewCompanyName`) dan Kode Perusahaan Unik (`NewCompanyCode`, minimal 3 karakter alfanumerik uppercase). Sistem memvalidasi keunikan kode agar tidak terjadi duplikasi.
- **Isolasi Data Penuh (Strict Multi-Tenant Scoping)**:
  - Seluruh query data (Proyek, Tugas, Catatan Kerja, Presensi, Sesi Timesheet, Kalender, dan Laporan) secara ketat dibatasi berdasarkan `CompanyId` milik pengguna yang sedang login melalui `TaskPermissionHelper` dan filter LINQ EF Core.
  - Pengguna non-admin sama sekali tidak dapat melihat, mencari, maupun mengelola entitas milik perusahaan lain.
- **Otorisasi Penuh Administrator Sistem**:
  - Administrator sistem (Global Admin) memiliki hak akses penuh lintas perusahaan.
  - Pada halaman Proyek (`/Project`), Tugas (`/Task`), dan Anggota Tim (`/Member`), Administrator disediakan dropdown pemilih filter perusahaan (`companyId`) untuk melihat data per entitas spesifik maupun seluruh perusahaan sekaligus.
- **Indikator Identitas Perusahaan di Navbar Topbar**:
  - Bilah atas (topbar layout) secara dinamis menampilkan badge perusahaan aktif pengguna: `[KODE] Nama Perusahaan` untuk member reguler, atau `[ADMIN] Semua Tim / Perusahaan` untuk Administrator.

#### 5.1.5 Alur Reset Kata Sandi Mandiri, User Claim Link & Kebijakan Lockout Akun
- **Formulir Permintaan Reset (`/Account/ForgotPassword`)**:
  - Pengguna memasukkan alamat email terdaftar untuk meminta pengaturan ulang kata sandi akun.
- **Kondisi Pengiriman Tautan Reset**:
  - **Skenario 1 (Email SMTP Aktif & Terkonfigurasi)**: Sistem mengirimkan tautan reset aman via email (`/Account/ResetPassword?email={email}&token={token}`) dengan masa berlaku 15 menit.
  - **Skenario 2 (Email SMTP Belum Disetting / Nonaktif)**: Sistem otomatis beralih ke mode **Tautan Klaim Pengguna (User Claim Link)** pada antarmuka web (`/Account/PasswordResetClaim`). Layar menyajikan tautan klaim langsung terenkripsi yang dapat disalin atau dibuka langsung oleh pengguna dalam satu klik.
- **Kebijakan Proteksi Lockout (Strict Security Policy)**:
  - **Masa Berlaku Token**: Token reset berlaku ketat selama **15 menit** (`DataProtectionTokenProviderOptions.TokenLifespan`).
  - **Penguncian Otomatis (Lockout 30 Menit)**: Jika token yang dimasukkan telah kedaluwarsa atau pengguna melakukan kesalahan konfirmasi re-entry kata sandi sebanyak **3 kali**, akun bersangkutan langsung **DIKUNCI selama 30 menit** (`LockoutEnabled = true`, `LockoutEnd = UtcNow + 30 min`).
  - Selama masa lockout, seluruh percobaan login dan permintaan reset ditolak demi pencegahan serangan *brute force*.
  - **Pembukaan Kunci Akun**: Administrator dapat membuka kunci akun secara instan melalui direktori anggota (`/Member`) dengan fitur *Unlock User* atau *Reset Password Admin*.

### 5.2 Modul Sistem Desain Responsif & Mobile Navigation
- **Off-Canvas Drawer Navigation**: Menggantikan sidebar pada layar `< 1024px` dengan transisi halus dan latar belakang *backdrop blur*.
- **Glassmorphic Bottom Navigation**: Navigasi bawah melayang khusus smartphone dengan 5 tombol utama (*Home*, *Tugas*, *Elevated +*, *Proyek*, *Menu*).
- **Safe Area Inset**: Mengakomodasi gesture navigation dan notch smartphone modern.

### 5.3 Modul Sistem Tema Tampilan Dinamis (40 Tema) & Global Font Switcher (5 Google Fonts)
- **40 Tema Tampilan Eye-Friendly**:
  - **22 Tema Terang (Light Themes)**: *Indigo Nebula* (Default), *Emerald Forest*, *Ocean Azure*, *Sunset Crimson*, *Cyberpunk Neon*, *Royal Amethyst*, *Amber Gold*, *Slate Minimalist*, *Nordic Teal*, *Midnight Titanium*, serta 12 varian tema terang eye-friendly dengan kontras seimbang.
  - **18 Tema Gelap (Dark Themes)**: *Nordic Frost*, *Midnight OLED*, *Cyberpunk Synthwave*, *Emerald Matrix*, *Dracula Eclipse*, *Abyssal Ocean*, *Solar Ember*, dan varian tema gelap ramah mata (*eye-friendly dark*).
  - Dikelola melalui CSS Custom Property Token System (`themes.css` & `theme-manager.js`) tanpa perlu memuat ulang halaman.
- **Global Font Switcher (5 Google Fonts)**:
  - Pengguna dapat mengganti tipografi seluruh aplikasi secara instan melalui pemilih font pada menu tema:
    1. **Inter** (`inter`): Standar UI modern, sangat seimbang, tajam & nyaman dibaca pada semua resolusi.
    2. **Plus Jakarta Sans** (`jakarta`): Font geometris kontemporer, ramah & elegan khas aplikasi SaaS modern.
    3. **Outfit** (`outfit`): Tipografi sans-serif modern dengan lekukan halus dan visual berkelas tinggi.
    4. **Poppins** (`poppins`): Bentuk geometris rounded yang bersahabat, energik, dan mudah dipindai mata.
    5. **Roboto** (`roboto`): Klasik Google yang presisi, efisien dengan densitas informasi tinggi.
  - Menggunakan script Anti-FOUC di tag `<head>` agar tema dan font langsung teraplikasi sebelum perenderan DOM, mencegah kedipan visual saat halaman dimuat.

### 5.4 Modul Manajemen Proyek, Analitik Finansial & Alokasi Massal Tugas
- **Pengelompokan & Hierarki Kerja**: Pengelompokan tugas berdasarkan proyek multi-bulan dan kategori pekerjaan teknis dengan agregasi progress penyelesaian otomatis.
- **Manajemen Keuangan Proyek (Project Financials & Burn Rate)**:
  - Pencatatan Anggaran (*Budget*) dan Biaya Aktual (*Actual Cost*) per proyek.
  - Indikator Visual *Financial Burn Rate* (Persentase Serapan Biaya): Formula $\frac{\text{ActualCost}}{\text{Budget}} \times 100\%$ dengan kode warna adaptif (Emerald untuk $<80\%$, Amber untuk $80-100\%$, dan Rose untuk serapan *Overbudget* $>100\%$).
- **Identitas Klien & Project Manager (PM)**:
  - Kolom Nama Klien (*ClientName*) dan pemilihan Project Manager (*ProjectManagerId*) dari daftar anggota tim.
- **Alokasi Massal Tugas ke Proyek (Bulk Task Assignment)**:
  - Pada detail proyek (`/Project/Detail/{id}`), manajer dapat menambahkan tugas-tugas yang belum terikat ke proyek secara massal menggunakan checklist multi-seleksi modal.
- **Standarisasi Tata Letak Lebar (Wide Screen Layout)**:
  - Antarmuka Proyek diselaraskan dengan tata letak lebar penuh (*wide layout*) serasi dengan modul Kalender dan Presensi.

### 5.5 Modul Manajemen Tugas, Visualisasi Distribusi Proyek, Pengurutan Hari Ini & Penyatuan Timesheet Manual
- **Penyederhanaan Label Antarmuka**:
  - Label utama pada halaman tugas (`/tasks`) disederhanakan dari label lama *"Daftar Tugas Operasional"* menjadi **"Daftar Tugas"** guna menyajikan hierarki tipografi yang bersih, modern, dan ergonomis.
- **Visualisasi Distribusi Tugas Proyek (Interactive Project Task Chart)**:
  - Ditenagai oleh endpoint `GET /api/tasks/project-chart` yang menghitung agregasi tugas per proyek secara real-time berdasarkan 4 kuadran status: Selesai (*Done*), Sedang Berjalan (*In Progress*), Belum Selesai (*To Do*), dan Terlambat (*Overdue*).
  - **Dua Mode Tampilan Visual**:
    1. **Stacked Bar Chart**: Diagram batang bertumpuk proporsional dengan segmentasi warna status intuitif (Done: Hijau Emerald `#10b981`, In Progress: Biru `#3b82f6`, To Do: Amber `#f59e0b`, Overdue: Rose `#ef4444`).
    2. **Donut Chart**: Diagram lingkaran distribusi proporsi beban tugas antar proyek.
  - **Interaktivitas Click-to-Filter**: Pengguna dapat mengklik langsung salah satu batang proyek pada diagram, dan sistem secara instan menyaring tabel daftar tugas di bawahnya untuk hanya menampilkan tugas-tugas dari proyek terkait tanpa reload halaman.
  - **Panel Dapat Dilipat (*Collapsible Toggle*)**: Dilengkapi tombol sembunyikan/tampilkan grafik untuk menghemat ruang vertikal layar saat pengguna ingin fokus penuh pada tabel data tabular.
- **Logika Pengurutan Berbasis Hari Ini (Today-First Sorting) & Filter Tanggal Cepat**:
  - **Algoritma Sorting Cerdas**: Parameter kueri `sortBy=today` (beserta alias `now`, `currentdate`) memprioritaskan tugas:
    - *Tier 0 (Prioritas Tertinggi)*: Tugas yang memiliki tanggal jatuh tempo hari ini (`DueDate.Date == Today`) atau sedang aktif dikerjakan hari ini ditempatkan di posisi paling atas tabel.
    - *Tier 1 (Tenggat Lainnya)*: Tugas lainnya diurutkan secara kronologis berdasarkan kedekatan batas waktu (`DueDate` Ascending).
  - **Default Sort pada Antarmuka**: Halaman daftar tugas secara otomatis menerapkan pengurutan `today` secara default saat pertama kali dimuat.
  - **Chip Filter Tanggal Cepat (*Quick Date Filter Chips*)**: Disediakan tombol chip interaktif di atas tabel:
    1. `Semua Tanggal`: Menampilkan seluruh tugas tanpa batasan waktu.
    2. `Hari Ini / Sekarang`: Menyaring tugas yang berbatas waktu atau berstatus aktif pada hari berjalan.
    3. `Minggu Ini`: Menyaring tugas yang dijadwalkan jatuh tempo dalam minggu berjalan.
  - **Indikator Visual Baris Tugas (Glowing Emerald Badge)**: Setiap baris tugas yang memiliki batas waktu hari ini atau aktif hari ini diberi penanda visual badge `Hari Ini` dengan efek cahaya hijau emerald (*glowing pulse*) yang mencolok dan memudahkan fokus kerja harian.
- **Parent-Child Hierarchy & Sub-Tasks**: Kemampuan menghubungkan sub-tugas ke tugas induk dengan pencarian cepat berbasis Select2.
- **Log Kendala & Solusi**: Kolom `Obstacle` dan `Solution` untuk dokumentasi teknis hambatan kerja dan mitigasi solusi.
- **Progress Slider (0–100%)**: Tombol cepat (0%, 25%, 50%, 75%, 100%) dengan auto-sync status *Done*.
- **Filter Periode Ekspor**: Ekspor tugas berdasarkan rentang waktu fleksibel (*Today, Yesterday, Last 7 Days, Last 30 Days, This Month, Last Month, Custom*).
- **Penyatuan Formulir Edit Tugas & Pengisian Jam Kerja Manual (`SaveTaskAndSession`)**:
  - Form pada Task Studio mengintegrasikan kolom input pencatatan jam kerja manual: *Durasi Jam*, *Durasi Menit*, *Tanggal Sesi Kerja*, dan *Catatan Sesi*.
  - Aksi simpan tunggal mengeksekusi pembaruan data tugas sekaligus mencatat entitas `WorkSessions` baru secara atomik dalam satu transaksi database, mengeliminasi kebutuhan navigasi ganda ke menu timesheet terpisah.
- **Integrasi Kartu Catatan & Dokumentasi Terkait pada Halaman Edit Tugas (`/tasks/[id]`)**:
  - Pada halaman detail dan pengubahan tugas (`/tasks/[id]`), disediakan kartu khusus **"Catatan & Dokumentasi Terkait"** tepat di bawah daftar riwayat sesi kerja.
  - Memungkinkan pembuatan catatan cepat (*Quick-Create Note*) langsung di tempat dengan atribut `taskId` yang secara otomatis terikat ke tugas aktif.
  - Menyajikan daftar kartu mini catatan terkait lengkap dengan nama penulis dan waktu pembuatan.
  - Menyediakan tautan navigasi instan ke halaman utama Catatan yang terfilter otomatis (`/notes?taskId=[id]`), di mana halaman `/notes` menampilkan spanduk filter aktif biru dan tombol reset filter.

### 5.6 Modul Kanban Board Interaktif & Mobile Segmented Switcher
- Papan visual bertenaga **SortableJS** dengan drag-and-drop kartu real-time.
- **Mobile Segmented Switcher**: Tab pil (`📋 Todo`, `🔄 In Progress`, `🔍 Review`, `✅ Done`) pada smartphone untuk kemudahan akses kolom tanpa horizontal scrolling.

### 5.7 Modul Timesheet, Multi-Timer Serentak, Grafik Beban Kerja & Laporan Personal Excel (.xlsx)
- **Multi-Timer Serentak**: Kolom `UserId` pada `WorkSessions` memastikan pengguna dapat mengaktifkan beberapa timer tugas secara bersamaan tanpa saling mengganggu, terpantau langsung di Floating Timer Bar.
- **Visualisasi Analitik Beban Kerja Karyawan (Member Comparison Bar Chart pada Laporan Timesheet)**:
  - Diagram batang interaktif Recharts di bagian atas halaman laporan (`/reports`).
  - Mengagregasi total jam kerja yang dikumpulkan per anggota tim dalam rentang tanggal filter yang ditentukan.
  - Membantu pimpinan proyek dan manajer tim membandingkan alokasi waktu kerja, mendeteksi ketimpangan beban kerja, dan memonitor kapasitas tim secara visual dan transparan.
- **Laporan Timesheet Personal (ClosedXML)**:
  - **Sheet 1 ("Timesheet Personal")**: Informasi metadata karyawan, tabel rincian sesi harian, dan formula otomatis `=SUM(...)`.
  - **Sheet 2 ("Rekap per Proyek")**: Ringkasan alokasi waktu dan persentase kontribusi per proyek.
  - **Proteksi Privasi**: Non-admin hanya dapat mengunduh rekaman waktu miliknya sendiri.

### 5.8 Modul Presensi & Rekonsiliasi Absensi Tim (Attendance Management)
- **Pencatatan Mandiri Karyawan**:
  - Tombol **Check In** dan **Check Out** dengan live timer durasi kerja harian yang berdetak setiap detik.
  - Pilihan status kehadiran: `Hadir (WFO/WFH/Hybrid/Remote)`, `Sakit`, `Izin`, `Cuti`, `Dinas Luar`, dan `Libur`.
  - Input catatan aktivitas harian dan informasi lokasi kerja.
- **Sinkronisasi Presensi Cerdas dari Tugas (8 Jam/Hari)**:
  - Tombol aksi otomatisasi presensi `POST /api/attendances/sync-from-tasks` yang memindai seluruh tugas aktif anggota tim.
  - Menghasilkan rekaman presensi sah 8.0 jam kerja penuh (WFO, 08:00–17:10 WIB) untuk setiap hari kerja (Senin–Jumat), dengan secara cerdas melewati akhir pekan dan hari libur nasional resmi.
  - **Dukungan Tugas Aktif Berjalan**: Tugas berstatus belum selesai (`Status != TaskStatus.Done`) yang aktif secara dinamis diperpanjang rentang presensinya hingga hari ini (*today*).
  - **Inklusi Administrator**: Akun Administrator yang mengelola atau mengerjakan tugas otomatis mendapatkan rekaman presensi mandiri.
- **Rekonsiliasi Tim & Matriks Kehadiran Bulanan Inklusif**:
  - Tampilan **Matriks Kehadiran Bulanan (Monthly Grid Matrix)** 1 s.d. 31 hari per anggota tim dengan kode warna status: Hadir (Hijau), Sakit (Merah), Izin (Kuning), Cuti (Biru Sky), dan Dinas Luar (Ungu).
  - **Multi-Tenant Inklusif**: Logika kueri backend menjamin seluruh personel tim yang telah disetujui (termasuk yang belum memiliki `CompanyId` atau bernilai `null`) tampil utuh di matriks bulanan dan audit harian.
  - Form audit harian dan rekonsiliasi manual: koreksi jam masuk/pulang, pengubahan tipe kehadiran, dan input presensi manual.
  - REST API endpoint terpadu: `GET /api/attendances/today`, `POST /api/attendances/clock-in`, `POST /api/attendances/clock-out`, `GET /api/attendances/my-history`, `GET /api/attendances/my-summary`, `GET /api/attendances/monthly`, `GET /api/attendances/reconciliation`, `POST /api/attendances/sync-from-tasks`.

### 5.9 Modul Catatan & Multi-File Upload Terorganisir Folder Pengguna
- Editor teks kaya WYSIWYG bertenaga **Quill.js**.
- Lampiran berkas multi-file diisolasi rapi pada folder `wwwroot/uploads/notes/{username}/`.
- Format penamaan file fisik unik `{yyyyMMdd_HHmmss}_{GUID8}_{CleanFileName}.ext`.

### 5.10 Modul Import & Export Excel (Filter Periode, Format Standar, Format ARMS & Diff Engine)
- **Format Standar (9 Kolom)**: Fitur wizard preview interaktif, penugasan PIC massal (*Bulk Assign*), dan lembar kerja operasional `"Daftar Tugas"` dengan kolom terpadu `Kendala & Solusi`.
- **Format ARMS Enterprise (21/23 Kolom)**: Ekspor dan impor tugas berstandar enterprise dengan lembar kerja `"Template"` dan referensi validasi `"Lookup"`, mencakup kode tugas, milestone waterfall SDLC, kendala, solusi, dan catatan.
- **Hak Akses & Scoping Ekspor Tugas Berbasis Peran (RBAC Multi-Tenant)**:
  - **Administrator / SuperAdmin**: Memiliki kendali penuh (*Full Access*) ke seluruh data tugas dan proyek lintas perusahaan (*Cross-Company & Cross-Project*).
    - Default ekspor tidak dibatasi ke perusahaan aktif login admin (`CompanyId = null`), mencegah masalah baris kosong (*empty rows*) saat tugas berada di entitas perusahaan lain.
    - Dilengkapi dropdown pemilih perusahaan (*Company Selector*) untuk mengekspor data seluruh perusahaan sekaligus ("Semua Perusahaan") atau mengerucutkan pada perusahaan tertentu.
  - **Project Manager**: Hak akses dibatasi secara ketat (*Strict Scoping*) khusus untuk proyek dan perusahaan miliknya sendiri (`ProjectManagerId == currentUserId` atau proyek di bawah perusahaannya yang ia tangani). Akses ekspor data perusahaan lain akan ditolak sistem dengan respon `403 Forbidden`.
  - **Staff / Member**: Dibatasi hanya untuk mengekspor tugas yang ditugaskan kepada akunnya sendiri (*My Tasks Only*) dalam ruang lingkup perusahaannya.
- **Kompatibilitas Format Ekspor untuk Impor Ulang Langsung (Re-Import Ready)**:
  - Berkas spreadsheet hasil ekspor (baik format Standar 9-kolom maupun format ARMS 23-kolom) dapat langsung diunggah kembali ke sistem melalui fitur *Import Task* tanpa perlu modifikasi manual.
  - Parser impor (`TaskExcelImportService`) secara cerdas mengekstrak format gabungan `[Kendala: ...] [Solusi: ...]` dari kolom `Kendala & Solusi` pada format Standar serta mendukung alias nama kolom tenggat waktu fleksibel (*Tenggat Waktu, Tenggat, Due Date*).
- **Preset Waktu Ekspor Menyeluruh (All-Time Default)**:
  - Modal ekspor menyediakan pilihan preset waktu yang fleksibel (*Semua Waktu, Harian, Mingguan, Bulanan, Rentang Kustom*), dengan nilai default `"Semua Waktu"` agar seluruh data tugas historis tidak terpotong secara tidak sengaja.
- **Re-upload Task Excel dengan Diff Engine & In-Place Update (Anti-Duplikasi)**:
  - Kemampuan mengunggah kembali berkas spreadsheet yang sama maupun berkas revisi berulang kali tanpa menciptakan duplikasi tugas di basis data.
  - **Pencocokan Identitas Multi-Kunci**: Identifikasi tugas via kode tugas sistem (`TK-xxxx`), tag indeks `code:xxxx`, kode tugas asli spreadsheet, atau kombinasi proyek dan normalisasi judul.
  - **Deteksi Perbedaan Field-by-Field (Smart Diff)**: Membandingkan seluruh properti (*Title, Status, Progress, Priority, PIC, StartDate, DueDate, Milestone, Obstacle, Solution, Description*).
  - **Pratinjau Statistik & Filter Tab**: Modal impor menyajikan 5 metrik kartu (Total Baris, Tugas Baru, Diperbarui/Diff, Sama Persis, Error), tab pemilih status baris, dan badge pill visual yang memperjelas field mana yang mengalami perubahan.
  - **In-Place Update Aman**: Mengubah data tugas yang cocok secara in-place tanpa mengubah ID tugas, relasi proyek, riwayat sesi, dan atribut tenant `CompanyId`.
- **Dukungan Kolom Catatan & Migrasi Otomatis (Notes Migration)**:
  - Parser spreadsheet mendeteksi kolom 'Catatan' / 'Notes' (seperti kolom 21 pada format ARMS).
  - Jika tugas di sistem lokal belum memiliki catatan atau catatan yang ada masih kosong (`null`, spasi kosong, atau tag HTML kosong seperti `<p></p>`), sistem impor secara otomatis membuat atau memperbarui entitas `WorkNote` menggunakan data catatan dari spreadsheet sistem lama.

### 5.11 Modul Anggota Tim (Member), Grouping Perusahaan Admin, Pure Grid Card & Hapus Permanen Akun
- **Grouping Anggota Berdasarkan Perusahaan (Khusus Login Administrator)**:
  - Pada antarmuka Direktori Anggota Tim (`/Member`), Administrator disajikan tampilan yang secara otomatis terkelompok (*grouped*) berdasarkan nama perusahaan masing-masing anggota.
  - Setiap grup entitas perusahaan memiliki header tersendiri dengan:
    1. Ikon entitas perusahaan.
    2. Nama Perusahaan dan badge Kode Perusahaan unik (misal: `[ELISTEC]`).
    3. Jumlah total personel yang bernaung di perusahaan tersebut.
    4. Indikator mini KPI teragregasi (rasio tugas terselesaikan vs total tugas, dan akumulasi jam kerja tim).
  - Pengguna reguler (non-admin) tetap melihat tampilan flat grid anggota khusus di perusahaannya sendiri sesuai prinsip isolasi data multi-tenant.
- **Arsitektur Kartu Anggota Modular (`_MemberCard.cshtml`)**:
  - Komponen profil kartu anggota tim dienkapsulasi ke dalam partial view terpisah guna memastikan konsistensi visual dan performa render yang optimal.
- **Direktori Pure Grid Card Layout**:
  - Tampilan direktori tim berbasis *Pure Grid Card* responsif (`grid-cols-1 md:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4`) dengan visual kartu tim modern, avatar inisial berwarna, badge jabatan, dan ringkasan metrik jam kerja.
  - Proteksi *Anti-Overflow & Truncation* pada kartu anggota untuk menjamin estetika tata letak tetap rapi pada teks nama, email, dan jabatan yang panjang tanpa merusak layout.
- **Kustomisasi Banner Cover Profil (`CoverPictureUrl`)**:
  - Pengguna dapat mengunggah gambar sampul (cover banner) kustom untuk mempercantik halaman profil pribadi (`/Account/Profile`).
  - Penyimpanan file cover terorganisir di `wwwroot/uploads/covers/` dengan fallback visual ke vektor SVG modern (`default-profile-cover.svg`).
- **Fitur Hapus Permanen Pengguna (*Permanent User Deletion*)**:
  - Disediakan khusus untuk peran Administrator melalui tombol aksi berbahaya (*danger action*) pada detail anggota.
  - Dilengkapi mekanisme konfirmasi verifikasi ganda (*Double Confirmation Modal*) yang mewajibkan admin mengetikkan nama lengkap pengguna target dan menginput kata sandi admin untuk mencegah ketidaksengajaan.
  - Menghapus akun pengguna dari basis data ASP.NET Identity, membersihkan relasi terkait, dan membebaskan penugasan tugas secara aman.
- **Admin Direct Password Reset**: Administrator dapat mereset kata sandi anggota tim secara langsung via Web UI atau REST API `POST /api/members/{id}/reset-password`.

### 5.12 Modul Audit Trail, Aktivitas Sistem & Line Chart CRUD Interaktif
- **Pencatatan Otomatis Seluruh Aktivitas**: Seluruh request HTTP pengubah data (`POST`, `PUT`, `DELETE`, `PATCH`) dan akses penting secara otomatis diintersepsi oleh `AuditLogActionFilter` dan dicatat ke tabel `AuditLogs` mencakup identitas user, IP address, controller, action, status code, durasi eksekusi (ms), dan timestamp presisi.
- **Visualisasi Tren Aktivitas CRUD (Interactive Multi-Line Chart)**:
  - Ditenagai endpoint `GET /api/audit-logs/crud-chart?days={7|14|30}` yang mengklasifikasikan log aktivitas ke dalam 4 kategori CRUD:
    1. **Create (C)**: Aksi `CREATE`, `ADD`, `INSERT`, `REGISTER` atau HTTP Method `POST` (Garis Hijau Emerald `#10b981`).
    2. **Read (R)**: Aksi `READ`, `GET`, `VIEW`, `FETCH`, `EXPORT`, `DOWNLOAD` atau HTTP Method `GET` (Garis Biru Sky `#0284c7`).
    3. **Update (U)**: Aksi `UPDATE`, `EDIT`, `MODIFY`, `PATCH`, `APPROVE`, `REJECT`, `RESET` atau HTTP Method `PUT`/`PATCH` (Garis Kuning Amber `#f59e0b`).
    4. **Delete (D)**: Aksi `DELETE`, `REMOVE`, `PURGE`, `DESTROY` atau HTTP Method `DELETE` (Garis Merah Rose `#ef4444`).
  - **Filter Rentang Waktu Interaktif**: Switcher tombol cepat untuk menampilkan data **7 Hari Terakhir** (default), **14 Hari Terakhir**, dan **30 Hari Terakhir**.
  - **Kartu Ringkasan Metrik Operasi**: 4 kartu statistik di atas grafik menampilkan total frekuensi operasi Create, Read, Update, dan Delete untuk periode yang dipilih, mempermudah inspeksi anomali lonjakan modifikasi data atau penghapusan massal.
- **Modal Detail Aktivitas**: Menampilkan modal popup elegan rincian setiap baris log audit termasuk payload data dan query string.
- **Ekspor Audit Log**: Fasilitas ekspor rekaman audit trail ke format CSV untuk kebutuhan audit kepatuhan regulasi eksternal.

### 5.13 Modul Master Data (Prioritas, Status, Milestone SDLC & Master Data Client untuk Invoice)
- Pengelolaan referensi Master Prioritas, Master Status, Kategori, dan Master Milestone SDLC Waterfall (*Requirement Analysis*, *System Design*, *Implementation*, *Testing & QA*, *Deployment*, *Maintenance*).
- **Modul Master Data Client (`clients`) & Integrasi Penagihan Invoice (`/invoices`)**:
  - Menyediakan pengelolaan entitas **Master Data Klien (`Client`)** pada halaman Konfigurasi Sistem (`/configuration` -> Tab *Master Data & SDLC* -> Sub-tab *Klien (Client)*) yang mencakup atribut: Nama Klien, Kode Klien, Email Penagihan, Nomor Telepon, Nama Kontak PIC (*Contact Person*), NPWP / Tax ID, Alamat Penagihan, Catatan, Status Aktif, serta referensi opsional ke tabel perusahaan (`SourceCompanyId`).
  - **Sinkronisasi Otomatis dari Tabel Perusahaan (`companies`)**: Tombol aksi **"Ambil dari Tabel Perusahaan"** (`POST /api/master/clients/sync-from-companies`) memungkinkan Administrator atau Project Manager menyalin/mensinkronkan data dari tabel `companies` ke tabel `clients` secara otomatis tanpa duplikasi, maupun memilih perusahaan sebagai template saat menambah klien baru.
  - **Pemilihan Klien Terpadu pada Pembuatan Invoice (`/invoices`)**:
    - Saat membuat atau mengedit Invoice, pengguna dapat memilih klien langsung dari daftar gabungan (**Tabel Master Clients** dan **Tabel Companies** melalui endpoint `GET /api/invoices/client-options` / `GET /api/master/clients/invoice-options`) atau mengisi rincian klien secara manual.
    - Memilih entitas dari tabel `clients` atau `companies` secara otomatis mengisi Nama Klien, Email Klien, dan Alamat Penagihan Klien pada formulir invoice.
    - Apabila pengguna memilih klien dari tabel `companies` atau menginput manual dengan mencentang opsi *"Simpan juga ke Master Data Client"*, sistem secara otomatis mencatat/menautkan `ClientId` pada tabel `clients` dan menyimpannya ke kolom `invoices.client_id`.

### 5.14 Modul Kalender Tugas Interaktif & Role-Based Scope Filter
- Antarmuka kalender visual bertenaga **FullCalendar v6** dengan tampilan Bulan (*Month*), Minggu (*Week*), dan Hari (*Day*).
- **Kontrol Akses Berbasis Peran (RBAC Scoping)**:
  - **Member Biasa**: Otomatis dikunci pada cakupan *Tugas Saya* (`filter=mine`). Hanya menampilkan tugas yang ditugaskan ke pengguna yang sedang aktif.
  - **Administrator**: Memiliki dropdown pemilih filter live (*Real-time Scope Switcher*) di toolbar kalender:
    1. **Semua Tugas Tim** (`filter=all`): Menampilkan seluruh penugasan tim dengan badge nama PIC dan avatar.
    2. **Tugas Saya Sendiri** (`filter=mine`): Menyaring tampilan kalender khusus tugas milik Administrator yang sedang aktif.
- **Interaksi & Detail Tugas**:
  - Klik pada event kalender membuka modal rincian tugas: Judul, Proyek, Kategori, PIC (Nama & Avatar), Prioritas, Status, Milestone, Rentang Tanggal, serta Tombol Aksi Cepat (*Lihat Detail* / *Edit Tugas*).
  - Integrasi API Endpoint: `GET /api/calendar/events?start={date}&end={date}&filter={mine|all}`.

### 5.15 Modul SQL Beautifier & Query Tools
- Modul pemformat dan validasi kueri SQL mandiri terintegrasi di dalam aplikasi tanpa ketergantungan tool pihak ketiga.
- **15+ Dialek Database yang Didukung**:
  - *Standard SQL*, *PostgreSQL*, *MySQL*, *SQL Server (T-SQL)*, *Oracle PL/SQL*, *SQLite*, *BigQuery*, *Snowflake*, *Redshift*, *IBM DB2*, *MariaDB*, *CockroachDB*, *Couchbase N1QL*, *Spark SQL*, *Trino / Presto*.
- **Fitur Utama**:
  - **Beautify / Format**: Indentasi terstruktur, pengaturan format huruf besar/kecil kata kunci (*Keywords Uppercase/Lowercase/Preserve*), dan posisi tanda koma (*Comma Start/End*).
  - **Minify SQL**: Mengompres kueri menjadi satu baris efisien untuk integrasi script atau konfigurasi.
  - **Syntax Validator**: Memeriksa pasangan tanda kurung, struktur klausa (`SELECT`, `FROM`, `WHERE`, `GROUP BY`, `ORDER BY`), dan tanda kutip literal.
  - **Aksi Cepat**: Copy ke Clipboard, Download file `.sql`, Clear buffer, dan Sample Query Loader.
- **REST API Endpoints**:
  - `POST /api/sqltools/format`
  - `POST /api/sqltools/minify`
  - `POST /api/sqltools/validate`

### 5.16 Modul Multi-Instance Synchronization 500MB, Air-Gapped Package & Clean Data Engine
- Menghubungkan beberapa instance TrackerKerja terdistribusi (misalnya server lokal cabang, laptop pengembang, atau node backup) ke satu **Server Host Induk** terpusat dengan sinkronisasi basis data menyeluruh dan berkas lampiran fisik (*file attachments & uploads*).
- **Cakupan 12+ Modul Transaksional Lengkap**:
  - **Data Database**: *Companies*, *Users*, *Projects*, *Categories*, *Tasks*, *Sessions*, *Attendances*, *Notes*, *NoteAttachments*, *AuditLogs*, *Master Data*, *Invoices*, *InvoiceItems*, *InvoicePayments*, *Clients*, *Documents*, dan *Messages*.
  - **Berkas Fisik (Uploads)**: Seluruh lampiran catatan pada `wwwroot/uploads/notes/{username}/*`, berkas dokumen repository `wwwroot/uploads/documents/*`, lampiran pesan percakapan, foto avatar profil `wwwroot/uploads/avatars/*`, cover profil `wwwroot/uploads/covers/*`, dan asset media sistem.
- **Metode Sinkronisasi Komprehensif**:
  1. **Metode 1: Online REST API Sync (Push & Pull dengan Direct HTTP & Delta Streaming)**:
     - **Push Sync ke Host**: Mengirimkan transaksi database DML beserta paket arsip berkas lampiran yang dikonversi ke Base64 (`FilesZipBase64`) ke endpoint `/api/sync/receive` di server Host Induk.
     - **Pull Sync dari Host**: Mengambil dan menyelaraskan seluruh data transaksi dan berkas lampiran terbaru dari server Host Induk ke instance lokal melalui `POST /api/sync/pull`. Dilengkapi mekanisme fallback HTTP langsung untuk mengambil tabel-tabel finansial (Invoices, Invoice Items, Invoice Payments, Clients) secara utuh jika server induk menggunakan paket arsip versi sebelumnya.
     - **Autentikasi & Keamanan**: Menggunakan **API Secret Key** (`X-Sync-Key` / `ApiSecretKey`), Authorization Bearer Token, opsi *Allow Untrusted SSL Certificates*, dan proteksi request body streaming.
     - **Dukungan Opsi Berkas**: Opsi toggle *Sertakan Berkas Uploads & Lampiran* (`IncludeFiles` / `SyncFiles = true|false`) untuk efisiensi bandwidth bila hanya sinkronisasi data teks.
  2. **Metode 2: Full Package Archive Export & Import (.zip / Offline Air-Gapped)**:
     - **Export Full Package (.zip)**: Menghasilkan paket arsip `.zip` mandiri berstruktur standar yang berisi:
       - `manifest.json`: Metadata instance pengirim, versi, timestamp, statistik tabel, dan total file/ukuran.
       - `sync_data.sql`: Script SQL DML transaksional terurut sesuai dependensi foreign key.
       - `uploads/`: Direktori lengkap berkas lampiran catatan, dokumen, avatar, dan cover.
     - **Import Full Package (.zip / .sql)**: Menerima unggahan berkas `.zip` (full package) maupun berkas `.sql` mandiri. Sistem otomatis mengekstrak berkas lampiran ke direktori fisik target dan mengeksekusi SQL script secara atomik (*Transaction Rollback on Error*).
  3. **Metode 3: Manual SQL Dump (.sql)**:
     - Ekspor skrip SQL DML murni untuk migrasi data tabular tanpa berkas fisik.

- **Dukungan Paket Sinkronisasi Skala Besar (Next.js 16 500MB Streaming Proxy)**:
  - Pada arsitektur container produksi Next.js 16, konfigurasi rewrite proxy ditingkatkan secara eksplisit: `proxyClientMaxBodySize: "500mb"` dan `proxyTimeout: 300_000` (5 menit) pada `next.config.ts`.
  - Mengeliminasi limitasi default 10MB Next.js yang sebelumnya memicu galat `Request body exceeded 10MB / socket hang up (500 ECONNRESET)` saat mengunggah berkas zip berukuran puluhan hingga ratusan megabyte.
  - Kompatibel dengan Nginx reverse proxy yang dikonfigurasi dengan `client_max_body_size 500m;`.

- **Kompatibilitas Basis Data PostgreSQL 16 & Npgsql 8+ Strict UTC**:
  - Driver Npgsql versi 8+ memberlakukan aturan ketat penolakan nilai tanggal `DateTimeOffset` yang memiliki timezone offset non-UTC (seperti `+07:00` WIB) saat ditulis ke kolom tipe `timestamp with time zone`.
  - `AppDbContext` mengimplementasikan konversi global `DateTimeOffsetToUtcConverter` dan `NullableDateTimeOffsetToUtcConverter` di dalam metode `ConfigureConventions`, memastikan seluruh data tanggal otomatis dinormalisasi menjadi UTC (`Offset = 0`) sebelum disimpan, mencegah terjadinya `ArgumentException: Cannot write DateTimeOffset with Offset=...`.

- **Fitur Pengosongan Basis Data (Clean Data) & Opsi Clean & Fresh Import**:
  - **Endpoint Pengosongan Data**: `POST /api/sync/clear-data` yang mengosongkan seluruh tabel operasional (Tugas, Proyek, Presensi, Sesi, Catatan, Invoice, Pembayaran, Pesan, Dokumen) dengan tetap mempertahankan akun Administrator utama dan entitas master perusahaan default (`MaktabIT Technology`).
  - **Checkbox "Clean & Fresh Import"**: Pada modal sinkronisasi dan form penarikan data remote, pengguna dapat mencentang opsi pengosongan data terlebih dahulu (`cleanBeforeSync: true`) sehingga impor data baru berjalan steril dan tidak terbentur konflik kunci duplikat.

- **Mekanisme Cerdas Migrasi Catatan Kosong (Empty Notes Auto-Migration & Field Backfilling)**:
  - **Deteksi Konten Kosong**: Sistem menerapkan evaluasi `IsContentEmpty(string? content)` yang tidak hanya mengecek string kosong atau spasi putih, melainkan juga mendeteksi dan mengeliminasi format tag HTML kosong hasil *rich-text editor* (misalnya: `<p></p>`, `<p><br></p>`, `<p>&nbsp;</p>`, `<div></div>`).
  - **Migrasi Catatan Tugas (`WorkNote`)**: Apabila entitas catatan di sistem lokal masih kosong, dan payload sinkronisasi dari sistem lama membawa data catatan yang terisi, data catatan dari sistem lama otomatis dipindahkan ke catatan lokal, termasuk sinkronisasi judul (`Title`), kategori, warna kartu, dan berkas lampiran.
  - **Pemetaan Relasi Tugas (`taskIdLookup`) & Lampiran (`noteIdLookup`)**: Mengatasi perbedaan ID tugas (*primary key*) antara sistem lama dan lokal dengan mencocokkan `TaskId` yang telah dimerge, serta menghubungkan lampiran berkas (`NoteAttachments`) ke ID catatan lokal yang bersangkutan secara presisi.
  - **Backfilling Catatan Sesi & Presensi**: Mendukung pembaruan otomatis catatan kerja kosong pada riwayat sesi kerja (`WorkSession.Notes`), presensi kehadiran (`Attendance.Notes`), dan deskripsi tugas (`WorkTask.Description`).

- **REST API Endpoints Modul Sinkronisasi**:
  - `GET /api/sync/ping` — Memeriksa koneksi host, status database, total entitas, serta total dan ukuran berkas upload.
  - `POST /api/sync/push` — Menginisiasi pengiriman data lokal dan berkas lampiran ke server host induk.
  - `POST /api/sync/pull` — Menginisiasi penarikan data dan berkas lampiran dari server host induk ke lokal (dengan opsi `cleanBeforeSync`).
  - `POST /api/sync/receive` — Menerima dan memproses payload sinkronisasi (database & berkas) di server host induk.
  - `POST /api/sync/clear-data` — Mengosongkan data operasional untuk persiapan impor bersih (clean import).
  - `GET /api/sync/export-package` — Mengunduh arsip paket sinkronisasi `.zip` (SQL + Berkas Lampiran).
  - `POST /api/sync/import-package` — Mengunggah dan mengeksekusi paket arsip `.zip` atau skrip `.sql` hingga 500MB.

#### 5.16.1 Arsitektur Antarmuka Konfigurasi Sistem 4-Tab Modular
- Antarmuka halaman Konfigurasi Sistem (`/Configuration`) ditata secara ergonomis menjadi **4 Tab Utama Terpadu**:
  1. **Tab 1: Sinkronisasi Host Induk & Cabang** (`tab-cfg-sync`): Pengaturan sinkronisasi multi-instance, pengujian koneksi host induk, dan riwayat sinkronisasi.
  2. **Tab 2: Database & Pemeliharaan** (`tab-cfg-database`): Monitoring kapasitas database SQLite (ukuran berkas, page count, journal mode), fitur Shrink/Vacuum, pencadangan snapshot berkas `.db`, dan ekspor/impor skrip SQL.
  3. **Tab 3: Server Email & Notifikasi** (`tab-cfg-email`): Pengaturan koneksi server SMTP (host, port, SSL/TLS, otentikasi), uji koneksi diagnostik realtime (latency ms), dan manajemen template email event berbasis WYSIWYG.
  4. **Tab 4: Umum & Swagger API** (`tab-cfg-general`): Pengaturan Global Base URL, informasi runtime aplikasi, dan tautan langsung ke Swagger REST API Documentation.

### 5.17 Modul RESTful API (100+ Endpoints) & Strict Swagger JWT Bearer Authorization
- 100+ endpoint RESTful dengan respons terstandarisasi JSON:
```json
{
  "isSuccess": true,
  "message": "Operation description",
  "data": { },
  "errors": null,
  "timestamp": "2026-09-24T10:00:00Z"
}
```
- **Strict Swagger JWT Bearer Authorization**:
  - Seluruh endpoint API terproteksi mewajibkan token JWT melalui header `Authorization: Bearer <token>`.
  - Swagger UI interaktif di `/swagger` dilengkapi tombol modal **Authorize** untuk memasukkan JWT Bearer Token langsung di browser.
  - Dilengkapi berkas Postman Collection & Environment siap pakai untuk otomasi pengujian.

### 5.18 Modul Integrasi Server Email (SMTP) & Sub-Modul Template Email Event
- **Latar Belakang & Arsitektur**:
  - Modul integrasi email menyediakan saluran komunikasi otomatis (*notification channel*) antara sistem TrackerKerja dengan seluruh pemangku kepentingan (karyawan, manajer, dan administrator).
  - Seluruh konfigurasi server SMTP disimpan secara dinamis pada tabel `SystemSettings` di database SQLite tanpa membutuhkan restart aplikasi maupun build ulang kontainer.
- **Konfigurasi Parameter SMTP**:
  - `Email_SmtpHost`: Server host SMTP (misal `smtp.gmail.com`, `smtp.office365.com`, `smtp.mailtrap.io`).
  - `Email_SmtpPort`: Port koneksi SMTP (misal `587` untuk STARTTLS, `465` untuk SSL, `2525`).
  - `Email_SenderEmail`: Alamat surat elektronik pengirim default.
  - `Email_SenderName`: Nama tampilan pengirim (*Display Name*).
  - `Email_SenderPassword`: Kata sandi pengirim / *App Password* (disimpan terenkripsi/aman dan disamarkan `••••••••` pada UI).
  - `Email_EnableSsl`: Sakelar enkripsi TLS/SSL (default: aktif).
  - `Email_RequireAuth`: Sakelar kebutuhan otentikasi kredensial jaringan.
  - `Email_IsEnabled`: Sakelar master aktif/nonaktif pengiriman email sistem.
- **Uji Koneksi Mandiri (Test SMTP Connection & Live Diagnostics)**:
  - Form uji koneksi mandiri pada `/Configuration` dan API `POST /api/email-config/test`.
  - Mengirimkan email uji coba berformat HTML ke alamat penerima test yang ditentukan.
  - Mengukur latensi koneksi dalam milidetik (*Latency ms*).
  - Menyajikan kotak diagnostik interaktif (*Diagnostics Box*) yang mencatat respon handshake protokol mail (misal `250 OK`, status enkripsi TLS, status kredensial).
- **Sub-Modul Template Email Berbasis Event**:
  - Model entitas `EmailTemplate` mencakup: `EventCode`, `EventName`, `Category`, `Subject`, `BodyHtml`, `AvailableVariables`, `IsActive`, `CreatedAt`, `UpdatedAt`.
  - **7 Event Default Bawaan Sistem**:
    1. `USER_REGISTERED`: Dikirimkan kepada pendaftar baru bahwa akun telah berhasil dicatat dan sedang menunggu verifikasi admin.
    2. `ADMIN_NEW_USER_ALERT`: Dikirimkan kepada seluruh Administrator bahwa ada pengguna baru yang mendaftar dan membutuhkan persetujuan.
    3. `USER_APPROVED`: Dikirimkan kepada pengguna saat akunnya disetujui oleh admin beserta tombol tautan masuk ke aplikasi.
    4. `USER_REJECTED`: Dikirimkan kepada pendaftar jika pengajuan ditolak, menyertakan alasan penolakan.
    5. `PASSWORD_RESET_NOTIFICATION`: Dikirimkan kepada pengguna saat password mereka di-reset oleh admin beserta kata sandi baru.
    6. `TASK_ASSIGNED`: Dikirimkan kepada PIC penanggung jawab saat ada tugas baru yang dialokasikan kepadanya.
    7. `TASK_STATUS_CHANGED`: Dikirimkan kepada PIC saat status tugas mengalami perubahan.
  - **Mesin Render Placeholder Variabel Dinamis**:
    - Mendukung format `{Variabel}` maupun `{{Variabel}}` secara *case-insensitive*.
    - Variabel global otomatis: `{AppName}`, `{AppUrl}`, `{CurrentYear}`, `{CurrentDate}`, `{CurrentTime}`, `{RecipientEmail}`, `{RecipientName}`.
    - Variabel kontekstual event: `{FullName}`, `{JobTitle}`, `{CompanyName}`, `{AdminName}`, `{RejectionReason}`, `{NewPassword}`, `{TaskTitle}`, `{TaskCode}`, `{ProjectName}`, `{Priority}`, `{Status}`, `{DueDate}`, `{ActionUrl}`.
  - **Live Preview Modal**:
    - Administrator dapat melihat pratinjau rendering template HTML secara langsung sebelum menyimpannya.
  - **Reset ke Bawaan (Factory Defaults)**:
    - Fitur memulihkan seluruh 7 template HTML bawaan sistem ke format standar jika diperlukan.
- **Background-Safe Dispatcher**:
  - Pemanggilan pengiriman email pada operasi CRUD (`AccountController`, `MemberController`, `TaskController`) diisolasi dalam thread asinkron `Task.Run()` dengan *scoped service provider*.
  - Kegagalan server SMTP (misal timeout atau jaringan offline) dicatat di log sistem dan **tidak pernah menggagalkan atau membatalkan transaksi CRUD bisnis pengguna**.
- **REST API Endpoints Modul Email**:
  - `GET /api/email-config` — Mengambil konfigurasi SMTP saat ini (kata sandi tersamar).
  - `PUT /api/email-config` — Memperbarui konfigurasi SMTP.
  - `POST /api/email-config/test` — Melakukan uji koneksi SMTP diagnostik.
  - `GET /api/email-config/templates` — Mengambil seluruh daftar template email.
  - `GET /api/email-config/templates/{id}` — Mengambil detail satu template email.
  - `POST /api/email-config/templates` — Membuat atau memperbarui template email.
  - `DELETE /api/email-config/templates/{id}` — Menghapus template email kustom.
  - `POST /api/email-config/templates/{id}/preview` — Melakukan render pratinjau live template.

### 5.19 Pembaruan Navigasi, Branding Login Lottie Kustom, Onboarding Tour & Sticky Floating Save Bar
- **Kustomisasi Animasi Lottie & Branding Halaman Login (`/configuration`)**:
  - Administrator dapat mengkustomisasi tampilan visual halaman login secara mandiri melalui menu **Konfigurasi Sistem -> Tab Pengaturan Profil Aplikasi & Entitas Perusahaan**.
  - **Upload Berkas Lottie JSON**: Pengguna dapat mengunggah berkas animasi `.json` Lottie kustom yang disimpan di direktori server dan langsung diaktifkan sebagai latar animasi halaman login.
  - **Dukungan Fallback Gambar Grafis Biasa**: Jika berkas animasi Lottie tidak tersedia, antarmuka menyediakan opsi pengunggahan berkas gambar biasa (`.png`, `.jpg`, `.jpeg`, `.svg`, `.webp`) atau mengembalikan ke animasi Lottie bawaan sistem (*factory default*).
  - Tampilan login responsif menyesuaikan mode gelap/terang instan tanpa reload, dilengkapi dropdown entitas perusahaan dan banner notifikasi status sesi (`?reason=timeout`, pending approval, atau gagal masuk).
- **Harmonisasi Tombol Simpan Terpadu (Single-Action Sticky Floating Save Bar)**:
  - Antarmuka halaman Konfigurasi Sistem kini dilengkapi bilah aksi mengambang (*Sticky Floating Bottom Action Bar*) yang selalu tampak di bagian bawah layar.
  - Menghilangkan kebingungan pengguna (*double save button issue*) dengan menyediakan satu tombol aksi simpan atomik untuk seluruh tab pengaturan (profil aplikasi, entitas perusahaan, gamifikasi, format, sinkronisasi, dan batas kuota).
- **Tur Interaktif Layar (*Interactive Onboarding Tour* - `onboarding-tour.js`)**:
  - 6 spotlight navigasi interaktif memandu pengguna baru memahami alur operasional: Ringkasan Metrik Dashboard, Manajemen Tugas & Multi-Timer, Kalender Kerja, Presensi Mandiri, SQL Beautifier, dan Theme & Font Switcher.
  - Dapat diakses kembali sewaktu-waktu melalui menu profil navbar atau pintasan bantuan.
### 5.20 Modul Gamifikasi, Syarat Aktivasi 2 Hari Berturut-turut, Daily Check-In, Aturan Streak, Master Badge Gaul & Klaim Hadiah
Modul ini mengimplementasikan sistem gamifikasi komprehensif untuk meningkatkan kedisiplinan dan retensi pengguna melalui pengumpulan poin, streak check-in, lencana prestasi, dan penukaran hadiah nyata:
- **5.20.0 Syarat Kemunculan & Aktivasi Menu Gamifikasi bagi Member (Mengisi Task 2 Hari Berturut-turut)**:
  - **Menu Gamifikasi Tersembunyi pada Awalnya bagi Member Baru**: Bagi pengguna dengan peran **Member / Staff** (`isStaff`), menu navigasi **Gamifikasi & Hadiah** pada bilah samping (*Sidebar*) serta spanduk pengingat check-in pada Dashboard **tidak dimunculkan pertama kali** saat akun baru dibuat atau belum memenuhi syarat konsistensi tugas.
  - **Aturan 2 Hari Berturut-turut Mengisi Task (`ConsecutiveTaskDays >= 2`)**: Menu **Gamifikasi & Hadiah** beserta hak akses check-in harian dan klaim reward akan **muncul dan aktif secara otomatis** apabila member telah mengisi/mencatat tugas kerja (*task creation, task progress update, atau work session timesheet*) selama minimal **2 hari kalender berturut-turut**.
  - **Akses Penuh bagi Administrator & Project Manager**: Pengguna dengan peran Administrator dan Project Manager selalu dapat melihat menu Gamifikasi & Hadiah setiap saat untuk keperluan pemantauan tim, pengelolaan katalog hadiah, serta persetujuan klaim poin.
- **5.20.1 Saldo Awal & Aturan Akumulasi Poin Bulanan (Aturan 15 & 30 Hari)**:
  - Saldo poin gamifikasi untuk setiap pengguna selalu **dimulai dari 0** pada awal periode bulanan.
  - Akumulasi poin check-in dihitung berdasarkan pencapaian disiplin check-in pengguna:
    1. **Pencapaian 15 Hari**: Pengguna yang konsisten menjalankan daily check-in selama 15 hari memperoleh **1/2 (50%)** dari total akumulasi poin target check-in bulanan.
    2. **Pencapaian 30 Hari (Penuh)**: Pengguna yang menyelesaikan daily check-in hingga 30 hari penuh memperoleh **1x (100%)** total akumulasi saldo poin secara utuh.
  - **Aturan Pembukaan Lencana & Poin Hadiah (Syarat Login & Klaim 22 Hari Bulanan)**:
    - **Mekanisme Default**: Perolehan lencana (*Badge*) **tidak otomatis langsung menambahkan ke saldo poin**. Poin diperoleh dengan cara login berkala dan klaim poin harian (*Daily Check-In*).
    - **Target 22 Hari Login Bulanan**: Jika pengguna melakukan login selama minimal **22 hari dalam sebulan** (setara hari kerja efektif standar) dan mengklaim poin, maka seluruh lencana beserta poin dari badge akan terbuka secara otomatis dan dikreditkan ke saldo poin pengguna (`totalCurrentPoints`).
    - **Kondisi Belum Terpenuhi**: Jika pengguna belum mencapai target 22 hari login dalam bulan berjalan, lencana berstatus terkunci (*locked*) dan poin badge tidak ditambahkan ke saldo aktif pengguna.
    - **Konfigurasi Administrator**: Aturan ini dapat disesuaikan pada halaman `/configuration` -> Tab *Gamifikasi & Poin Hadiah* melalui toggle *Syarat Login Bulanan*, target hari (`MonthlyBadgeUnlockDaysThreshold`, default: 22 hari), serta opsi rule lama (*BadgeDirectPointsEnabled*).
- **5.20.2 Daily Check-In Harian & Aturan Streak (Reset 2 Hari)**:
  - Setiap pengguna yang terautentikasi dapat melakukan klaim poin check-in 1 kali per hari kalender melalui endpoint `POST /Gamification/CheckIn`.
  - Poin yang diperoleh per check-in diatur secara dinamis melalui pengaturan master data (`Gamification_DailyCheckInPoints`, default: 10 poin).
  - **Aturan Streak**: Jika pengguna check-in setiap hari berurutan, nilai `StreakDay` bertambah `+1` per hari.
  - **Aturan Toleransi & Reset**: Jika pengguna tidak melakukan check-in selama 2 hari berturut-turut (`gap >= 2 hari`), hitungan streak otomatis di-reset kembali ke awal (Hari 1). Jika selisihnya 1 hari (kemarin check-in, hari ini check-in), streak berlanjut.
- **5.20.3 Monthly Streak Milestone (Streak 30 Hari)**:
  - Pengguna yang mencapai streak berturut-turut selama **30 hari (1 bulan)** membuka status pencapaian bulanan (`IsMonthlyMilestone = true`), memperoleh bonus poin besar (`Gamification_MonthlyStreakBonusPoints`, default: 500 poin), serta berhak mengklaim reward berkategori `IsMonthlyMilestoneReward = true`.
- **5.20.4 Koleksi 70+ Master Badge Gaul & Modern Anak Muda (Kisaran Nilai Poin 10 hingga 100)**:
  - Seluruh lencana master menggunakan penamaan dan deskripsi berbahasa Indonesia gaya modern anak muda yang memotivasi (*Si Paling Eksekutor*, *Kopi & Keringat*, *Jawara Timesheet*, *Pawang JSON*, *Dewa SQL*, *Sultan Check-In*, *MVP Idola Kantor*, dll.).
  - **Standar Rentang Nilai Poin Lencana (`10` hingga `100` Poin)**: Setiap Master Badge memiliki nilai poin permanen yang berada secara ketat pada kisaran **10 hingga 100 poin** (`10 <= Points <= 100`) sesuai tingkat kelangkaan (*Rarity*: *Common* 10–30 poin, *Rare* 45–60 poin, *Epic* 75–85 poin, dan *Legendary* 95–100 poin). Pembuatan maupun pembaruan Master Badge oleh Administrator divalidasi pada rentang 10–100 poin.
  - Evaluasi badge otomatis terjadi setiap kali ada aksi relevan (tugas selesai, jam kerja terkumpul, presensi, catatan, beautify JSON, beautify SQL, login, logout, check-in count, dan streak harian).
- **5.20.5 Modul Klaim Hadiah & Pembatasan Saldo Poin**:
  - Saldo poin yang dapat ditukarkan dihitung secara ketat hanya dari akumulasi:
    $$\text{Poin Tersedia} = (\text{Poin Badge Efektif} + \text{Poin Akumulasi Check-In} + \text{Bonus Milestone}) - \text{Poin Klaim Terpakai}$$
    di mana Poin Badge Efektif bernilai penuh jika pengguna telah mencapai target 22 hari login bulanan (atau jika opsi rule lama diaktifkan), dan bernilai 0 jika belum mencapai target bulanan.
  - **Nilai Tukar Poin (Konversi Rupiah)**: Secara default **1 Poin = Rp 100** (`Gamification_PointValueRupiah`, dapat dikustomisasi Administrator pada Master Data).
  - Pengguna mengajukan klaim hadiah dengan mengisi rincian kontak/alamat. Stok barang berkurang seketika dan status klaim berstatus `Pending`.
- **5.20.6 Manajemen Master Data Hadiah & Alur Approval Admin**:
  - Administrator mengelola katalog hadiah (Nama, Biaya Poin, Stok, Kategori, Ikon FontAwesome, Warna, dan status reward bulanan).
  - Administrator dapat memproses persetujuan klaim: **Setujui (Approved)**, **Selesaikan (Completed)**, atau **Tolak (Rejected)**. Jika ditolak, sistem otomatis mengembalikan stok barang dan mengembalikan poin ke saldo pengguna.
- **5.20.7 Integrasi Card & Widget Pengingat Check-In pada Dashboard Utama**:
  - **Kartu Metrik ke-5 (Personal Metrics)**: Dashboard menampilkan kartu *Daily Check-In & Streak* di samping 4 kartu metrik utama. Jika pengguna belum check-in, kartu menampilkan tombol *Check-In Sekarang (+10 Poin)* dengan indikator api menyala.
  - **Spanduk Pengingat Wajib Hari Ini**: Spanduk cerdas beranimasi di bawah salam personal yang memberitahukan sisa streak, peringatan reset 2 hari, dan tombol aksi langsung tanpa reload peramban.
- **5.20.8 Standarisasi Tata Letak & Arsitektur Navigasi Bersama Modul Gamifikasi**:
  - **Harmonisasi Tampilan Antar Modul**: Seluruh sub-halaman pada modul gamifikasi (`/gamification` - Peringkat, `/gamification/badges` - Koleksi Lencana, dan `/gamification/rewards` - Katalog Hadiah) distandarisasi untuk menyajikan bahasa desain yang konsisten dan seragam dengan modul utama lainnya.
  - **Komponen Header Navigasi Bersama (`gamification-nav.tsx`)**: Mengenkapsulasi spanduk hero dengan *glassmorphism backdrop*, *glowing gradient border*, judul modul yang dinamis, deskripsi fitur, serta bilah tab navigasi horizontal yang mulus tanpa reload halaman penuh.
  - **4 Kartu Metrik KPI Standar**: Setiap sub-halaman menampilkan 4 kartu indikator kinerja gamifikasi utama:
    1. *Saldo Poin Terkumpul* (beserta nilai konversi Rupiah).
    2. *Level / Peringkat Pengguna* (status liga performa anggota).
    3. *Streak Hari Berjalan* (dengan indikator toleransi batas reset 2 hari).
    4. *Total Lencana yang Diraih* (dengan rasio pencapaian terhadap 42 Master Badge).
- **5.20.9 Tab Konfigurasi Gamifikasi Dinamis, Nilai Tukar Poin Rupiah & Plafon Anggaran Klaim Bulanan**:
  - **Manajemen Nilai Tukar Poin Dinamis (`/configuration` -> Gamifikasi & Poin Hadiah)**:
    - Administrator memiliki kendali penuh untuk menentukan rasio konversi poin ke Rupiah secara dinamis (`PointValueRupiah`).
    - Nilai default acuan sistem: **10 Poin = Rp 100** (atau Rp 10 / poin).
    - Tombol preset cepat (*Quick Preset Buttons*):
      1. *Standar Kantor (10 Poin = Rp 100)* -> Rp 10 / poin.
      2. *Menengah (10 Poin = Rp 250)* -> Rp 25 / poin.
      3. *Premium (10 Poin = Rp 500)* -> Rp 50 / poin.
      4. *Ultra Disiplin (10 Poin = Rp 1.000)* -> Rp 100 / poin.
      5. *Setara 1:1 (1 Poin = Rp 100)* -> Rp 100 / poin.
    - *Live Interactive Simulator*: Kalkulator interaktif simulasi penukaran instan yang secara real-time memperlihatkan estimasi ekuivalen Rupiah untuk 50, 100, 250, 500, dan 1.000 poin sesuai rasio yang sedang diedit sebelum disimpan.
  - **Plafon Anggaran Bulanan Pengeluaran Klaim (*Monthly Claim Expense Budget Limit*)**:
    - Administrator menetapkan pagu maksimal biaya reward yang dapat dicairkan perusahaan per bulan kalender (`MonthlyClaimExpenseBudgetLimit`).
    - *Progress Bar Utilisasi Anggaran Realtime*: Menampilkan persentase serapan anggaran klaim bulan berjalan dengan indikator warna dinamis:
      - Hijau Normal: Pengeluaran < 75% dari plafon anggaran.
      - Kuning Warning: Pengeluaran 75% - 89% dari plafon anggaran.
      - Merah Kritis / Overbudget: Pengeluaran $\ge$ 90% dari plafon anggaran.
  - **4 Metrik Keuangan Klaim Komprehensif**:
    1. *Sisa Kuota Anggaran Bulan Berjalan*: Menampilkan sisa anggaran Rupiah yang masih aman untuk persetujuan klaim hadiah bulan ini.
    2. *Total Pengeluaran Disetujui Bulan Ini*: Akumulasi nilai Rupiah klaim berstatus Approved / Delivered pada bulan aktif.
    3. *Total Pengeluaran All-Time*: Total kumulatif pengeluaran reward yang pernah disetujui sistem sejak awal operasional.
    4. *Total Klaim Pending Review*: Jumlah transaksi pengajuan klaim hadiah karyawan yang menunggu verifikasi admin beserta total poin yang dicairkan.
  - **Kebijakan Batasan Transaksi Klaim Hadiah**:
    - *Batas Minimum Poin per Klaim* (`MinimumPointsPerClaim`): Standar minimal saldo poin untuk dapat mengajukan 1 transaksi klaim (mencegah penukaran receh mikro).
    - *Batas Maksimum Poin per Transaksi* (`MaximumPointsPerTransaction`): Pagu atas penukaran poin dalam satu kali pengajuan.
    - *Pengaturan Perolehan Check-In & Streak*: Nilai poin per check-in harian (`DailyCheckInPoints`, default: 10 poin) dan bonus bulanan streak 30 hari (`MonthlyStreakBonusPoints`, default: 500 poin).
    - *Toggle Status Modul Klaim* (`IsClaimRewardEnabled`): Fitur darurat bagi Administrator untuk mengaktifkan atau menjeda sementara modul penukaran hadiah tanpa mematikan sistem gamifikasi keseluruhan.
    - *Aturan Pembukaan Lencana & Syarat Login 22 Hari Bulanan*:
      - *Toggle Syarat Login Bulanan* (`Gamification:RequireMonthlyLoginForBadgeUnlock`, default: `true`): Mewajibkan pengguna check-in secara konsisten per bulan kalender agar lencana dan poin badge dapat dibuka.
      - *Target Hari Login & Klaim Bulanan* (`Gamification:MonthlyBadgeUnlockDaysThreshold`, default: `22` hari): Jumlah hari kehadiran/check-in bulanan yang harus dipenuhi (dengan preset: 15, 20, 22, 25, 28 hari).
      - *Opsi Kompatibilitas Rule Lama* (`Gamification:BadgeDirectPointsEnabled`, default: `false`): Pilihan fleksibilitas bagi instansi/tim yang tetap ingin poin badge langsung masuk tanpa syarat hari login bulanan.

### 5.21 Modul Tata Letak Studio Bentang Penuh (Full-Width Responsive Studio Layout)
Seluruh formulir kerja inti telah dimodernisasi dari struktur sempit (`max-w-4xl`, `max-w-2xl`) menjadi tata letak studio bentang penuh (`w-full` dengan CSS Grid 12-kolom `lg:grid-cols-12`) yang mengoptimalkan penggunaan monitor resolusi tinggi (1080p, 1440p, 4K) dan tetap responsif pada perangkat seluler:
- **5.21.1 Detail & Edit Tugas (`/Task/Edit/{id}`)**:
  - *Header Eksekutif Bentang Penuh*: Kode tugas, kode induk, tanggal, judul tugas, dan total durasi waktu kerja.
  - *Kolom Kiri (8 Kolom)*: Input judul tugas, deskripsi kerja, panel dokumentasi kendala (*Obstacle*) bernuansa amber dan solusi (*Solution*) bernuansa emerald, pencatatan jam kerja manual terintegrasi (+30m, +1h, +2h, +4h, +8h, Reset), riwayat sesi kerja (*Work Sessions*), dan catatan terkait.
  - *Kolom Kanan (4 Kolom - Sticky)*: Dropdown status alur kerja, slider progress persentase (0-100%), penugasan PIC, prioritas, milestone waterfall SDLC, asosiasi proyek/kategori, jadwal mulai/deadline, dan hierarki sub-tugas (*Child Tasks*).
  - *Bilah Aksi Mengambang (Sticky Bottom Action Bar)*: Membentang penuh di bawah layar memuat ringkasan status dan tombol *"Simpan Semua Perubahan"*.
- **5.21.2 Edit Catatan & Dokumentasi (`/Note/Edit/{id}`)**:
  - Kolom utama 8-kolom menyajikan area pengetikan editor Quill.js yang luas (min-height 420px) serta panel upload dan riwayat lampiran multi-file terorganisir per folder user.
  - Kolom samping 4-kolom memuat kategori, warna aksen catatan, penautan ke tugas, sematkan (pin), dan tombol simpan.
- **5.21.3 Edit Anggota Tim (`/Member/Edit/{id}`)**:
  - Kolom utama 8-kolom memuat nama lengkap, email, spesialisasi jabatan, dan nomor kontak WhatsApp.
  - Kolom samping 4-kolom memuat pengaturan hak akses peran (*Role Admin vs Member*), pemilih 8 warna aksen avatar dengan pratinjau inisial langsung, dan tombol simpan.
- **5.21.4 Profil Pengguna & Ultra-Wide Cover (`/Account/Profile`)**:
  - Banner cover foto profil membentang panoramik penuh (*Ultra-Wide Panoramic Banner*).
  - Formulir identitas akun, pemilihan galeri cover latar, dan ganti kata sandi tertata proporsional tanpa pembatasan lebar horizontal.
- **5.21.5 Edit Proyek & Manajemen Finansial (`/Project/Edit/{id}`)**:
  - Kolom utama 8-kolom memuat nama proyek, deskripsi ruang lingkup, tags, klien, serta anggaran finansial (*Budget*) dan biaya aktual (*Actual Cost*).
  - Kolom samping 4-kolom memuat status alur kerja (*Active, Completed, Archived*), Project Manager (PM), pemilih perusahaan (*Corporate Code*), target deadline, dan tema warna visual proyek.

### 5.22 Paket Pengujian Mutu (Quality Assurance - QA) & Matriks Pelacakan End-to-End
Sistem dilengkapi paket artefak pengujian mutu terstandarisasi untuk menjamin keandalan fungsional, performa, dan keamanan lintas rilis:
- **5.22.1 Repositori Artefak QA & Berkas Pelacakan Interaktif (`QA/Tracking_Test_Case_E2E_TrackerKerja.xlsx`)**:
  - *Sheet Dashboard & Metrics*: Ringkasan statistik eksekutif dengan formula dinamis (`COUNTA`, `COUNTIF`, `% Completion`, `% Pass Rate`) dan tabel kemajuan 19 modul aplikasi.
  - *Sheet E2E Test Cases Master*: Repositori 65+ skenario pengujian end-to-end terstruktur mencakup alur positif, negatif, keamanan RBAC, dan validasi data dengan dropdown validation serta conditional formatting.
  - *Sheet Execution Cycles*: Pelacakan siklus rilis pengujian (*Smoke/Sanity, Multi-Company Regression, ClosedXML ARMS Interop, Full E2E Sprint, dan UAT*).
  - *Sheet Defect Log*: Pencatatan temuan bug terhubung dengan ID Test Case, tingkat keparahan (*Severity*), dan penugasan developer.
- **5.22.2 Cakupan 65+ Skenario Uji E2E Melintasi 19 Modul Sistem**:
  - Menguji Autentikasi Ganda, Multi-Company Isolation, Manajemen Proyek, Parenting Tugas, Kanban Board, Timesheet & Multi-Timer, Presensi & Rekonsiliasi, Catatan & Upload File, Import/Export ClosedXML (9-kolom & ARMS 21-kolom), Direktori Tim, Kalender, Developer Tools (SQL & JSON), Audit Trail, Master Data, Gamifikasi, Notifikasi SMTP, Sinkronisasi Host Induk, Tema & Font Engine, serta REST API & Swagger Bearer Token.
- **5.22.3 Standar Operasional QA (`QA/README.md`)**:
  - Konvensi penamaan test case (`TC-[MODUL]-[NO]`), matriks keparahan defect (*Blocker, Major, Moderate, Minor*), dan tata cara sign-off pengujian.

### 5.23 Modul Pengumuman Resmi & Modal Popup Terpadu (Announcement Module)
Modul terpusat bagi Administrator untuk menyiarkan informasi operasional penting, agenda tim, pemeliharaan sistem, atau pengumuman umum kepada seluruh pengguna melalui dialog modal popup interaktif:
- **5.23.1 Pengelolaan Pengumuman oleh Administrator (`/Announcement`)**:
  - *Tabel Manajemen Pengumuman*: Menampilkan seluruh pengumuman dengan indikator status penayangan real-time (*Sedang Tayang, Akan Datang, Kedaluwarsa*), status aktif toggle switch AJAX, pencarian teks, dan filter kategori.
  - *Statistik Eksekutif*: Ringkasan metrik: Total Pengumuman, Sedang Tayang, Informasi Penting, Pengumuman Umum, dan Kedaluwarsa.
  - *Simulator Pratinjau Modal (Live Preview Modal)*: Tombol ikon mata (*Pratinjau*) untuk menyimulasikan bagaimana dialog popup akan tampil di layar pengguna.
- **5.23.2 Form Pembuatan & Pengeditan Pengumuman (`/Announcement/Create`, `/Announcement/Edit/{id}`)**:
  - *Judul Pengumuman (`Title`)*: Maksimal 200 karakter.
  - *Status Kategori (`Status`)*:
    1. **Informasi Penting**: Peringatan mendesak (*urgent*), aksen visual merah/rose dengan lencana darurat dan penempatan prioritas teratas di antrean popup.
    2. **Pengumuman Umum**: Pemberitahuan reguler kerja, kabar terbaru, atau agenda tim bernuansa ungu/indigo.
  - *Tanggal Pemberitahuan / Pengumuman (`AnnouncementDate`)*: Tanggal dimulainya penayangan modal popup ke pengguna.
  - *Tanggal Berakhir (`EndDate`)*: Batas akhir masa berlaku pengumuman (otomatis berhenti tayang setelah tanggal ini).
  - *Isi Pengumuman (`Content`)*: Teks instruksi kerja atau pengumuman lengkap dengan dukungan multibaris.
  - *Status Aktif (`IsActive`)*: Toggle switch untuk mengaktifkan atau menonaktifkan penayangan secara instan.
  - *Interactive Live Simulation Card*: Kartu pratinjau di kolom samping yang secara real-time merespons input ketikan admin sebelum form disubmit.
- **5.23.3 Dampak Modal Popup ke Pengguna (User-Facing Modal Popup)**:
  - Komponen partial view `Views/Shared/_AnnouncementModal.cshtml` terpasang secara global pada layout aplikasi.
  - Pengumuman aktif diambil melalui endpoint `GET /Announcement/GetActiveAnnouncements`.
  - Desain popup responsif beranimasi halus, memuat informasi masa berlaku (*"Berlaku s/d [Tanggal]"*), identitas penerbit (*"Administrator"*), banner urgensi khusus bila bertipe Informasi Penting, dan navigasi stepper bila terdapat lebih dari 1 pengumuman aktif.
  - Opsi *"Jangan tampilkan lagi"*: Menyimpan preferensi pengguna di `localStorage` per ID pengumuman sehingga pengguna tidak terganggu berulang kali.
- **5.23.4 Aturan Urutan Tampilan dengan Panduan (Anti-Overlap Sequencing Rule)**:
  - **Pencegahan Tumpukan Visual**: Modal popup pengumuman dijamin **TIDAK PERNAH** tampil berbarengan atau bertumpukan dengan panduan pengguna (baik Onboarding Welcome Modal, Interactive Spotlight Tour, maupun User Guide Modal).
  - **Mekanisme Antrean Cerdas**: Bila salah satu panduan sedang terbuka (`#onboardingWelcomeModal.classList.contains('active')`, `OnboardingTour.isActive`, atau `!#userGuideModal.classList.contains('hidden')`), modal pengumuman secara tertib menahan diri di latar belakang.
  - **Pemicu Otomatis Pasca-Tutup**: Segera setelah pengguna menutup panduan (mengeklik tombol X, Tutup, atau menekan tombol `Esc`), sistem menangkap event global `wtp:panduan_closed` serta mutasi DOM, kemudian memunculkan modal pengumuman secara mulus dengan transisi animasi 350ms.

### 5.24 Modul Panduan Pengguna Interaktif (Interactive User Guide & Role-Based Documentation)
- **Halaman Khusus (`/guide`) & Modal Pintas (`UserGuideModal`)**:
  - Menyediakan pusat bantuan dan dokumentasi sistem komprehensif 16 bab langsung di dalam aplikasi web tanpa ketergantungan dokumen fisik eksternal.
- **Navigasi Tab Interaktif & Mode Pembaca Dokumen Ganda**:
  - **Mode Dokumen Berkelanjutan (*Continuous Document Reader*)**: Pengguna dapat membaca pelan-pelan dari awal hingga akhir layaknya membaca dokumen utuh dengan fitur *Reading Progress Bar*, *Anchor Links*, dan tombol *Kembali ke Atas*.
  - **Mode Fokus Per Bab (*Chapter-by-Chapter Focus*)**: Menyajikan bab terpilih secara eksklusif dengan tombol navigasi *« Bab Sebelumnya* dan *Bab Selanjutnya »*.
- **Penyaringan Berbasis Peran (*Role Audience Filter*)**:
  - Tombol pengalih audiens: **Semua Panduan**, **Khusus Tim / Non-Admin 👤**, dan **Khusus Administrator 🛡️**.
  - Menyematkan badge penanda peran pada setiap bab dan sub-point panduan.
- **Pencarian Cepat (*Instant Topic Search*)**:
  - Kolom pencarian realtime yang memfilter bab dan sub-point panduan berdasarkan kata kunci secara instan.
- **Pintasan Aksi Langsung (*Direct Action Links*)**:
  - Tombol tautan cepat pada header setiap bab untuk langsung membuka modul yang bersangkutan (misal: *Buka Modul Tugas*, *Buka Kalender*, *Buka Gamifikasi*, *Buka Konfigurasi*).

### 5.25 Modul Deteksi, Peringatan Dashboard & Pembersihan Duplikasi Tugas Redundan (Duplicate Tasks Detection & Redundancy Cleanup)
Untuk menjaga integritas basis data dari anomali data ganda akibat proses import berulang, sinkronisasi paralel, atau human error:
- **5.25.1 Kriteria Deteksi Duplikasi Identik Tanpa Perbedaan Sedikitpun**:
  - Sistem mendeteksi tugas-tugas yang memiliki kesamaan identik 100% pada seluruh atribut inti:
    1. Judul Tugas (`Title`) sama persis (setelah normalisasi spasi dan case-insensitive).
    2. Asosiasi Proyek (`ProjectId`) sama persis.
    3. Personel yang Ditugaskan (`AssignedToUserId`) sama persis.
    4. Afiliasi Perusahaan (`CompanyId`) sama persis.
  - Kueri agregasi mengelompokkan tugas berdasarkan hash tuple di atas yang memiliki `COUNT(*) > 1`.
- **5.25.2 Audit Integritas & Peringatan Redundansi pada Dashboard Utama (`/dashboard`)**:
  - API endpoint `GET /api/dashboard/stats` dan `GET /api/dashboard/duplicate-tasks` mengembalikan metrik integritas:
    - `duplicateTasksCount`: Total jumlah tugas salinan yang redundan.
    - `duplicateGroupsCount`: Total kelompok/grup judul tugas yang mengalami duplikasi.
    - `duplicateSample`: Daftar sampel tugas duplikat dengan detail judul, proyek, PIC, dan tanggal dibuat.
  - *Emergency Banner Alert*: Spanduk peringatan darurat bernuansa amber/rose pada dashboard atas yang secara transparan menginformasikan: *"Terdeteksi X Tugas Duplikat pada Y Kelompok Kerja"* beserta tombol aksi cepat:
    - Tombol **"Bersihkan Semua Otomatis"** untuk eksekusi langsung.
    - Tombol **"Periksa Detail Duplikat"** untuk membuka dialog modal inspeksi.
- **5.25.3 Aksi Pembersihan 1-Klik & Modal Kelola Duplikat**:
  - Modal interaktif menyajikan daftar kelompok duplikat dengan perbandingan tanggal pembuatan (data asli tertua vs data salinan baru).
  - Tombol hapus individual per salinan (`DELETE /api/dashboard/duplicate-tasks/{id}`).
  - Tombol pembersihan massal seluruh salinan duplikat (`POST /api/dashboard/duplicate-tasks/cleanup`).
- **5.25.4 Smart Re-linking (Perlindungan Dependensi Data Relasional)**:
  - Sebelum menghapus rekaman tugas salinan, sistem menjalankan prosedur pengalihan otomatis (*smart re-linking*):
    1. **Sesi Kerja (`Sessions`)**: Seluruh sesi timesheet yang tercatat pada tugas salinan dialihkan ke ID tugas asli (`OriginalTaskId`).
    2. **Catatan Kerja (`Notes`)**: Seluruh catatan kerja dialihkan ke ID tugas asli.
    3. **Sub-Task (`Tasks.ParentTaskId`)**: Subtask turunan yang menginduk pada tugas salinan diarahkan kembali ke tugas asli.
  - Setelah seluruh dependensi teralihkan secara utuh, tugas salinan dihapus secara aman dari basis data sehingga tidak ada jam kerja atau dokumentasi yang hilang.
- **5.25.5 Validasi Pencegahan Input Ganda (Anti-Redundancy & Double-Entry Prevention)**:
  - Validasi pencegahan diimplementasikan pada dua gerbang utama:
    1. **Pembuatan Tugas Manual (`TasksController.CreateTask`)**: Memeriksa apakah tugas dengan judul, proyek, dan PIC yang sama sudah pernah dibuat dalam rentang waktu yang berdekatan.
    2. **Sinkronisasi Multi-Instance (`SyncService`)**: Memeriksa keberadaan tugas serupa sebelum melakukan *insert* guna menjamin data tidak bertambah menjadi 2x lipat besarnya dari jumlah data pertama.

### 5.26 Modul Invoice & Penagihan: Registrasi Instan Perusahaan, Master Item Jasa & Dokumen Cetak PDF A4 (Invoices, Instant Client Registration & PDF Export)
Modul penagihan profesional terintegrasi untuk kebutuhan administrasi keuangan proyek:
- **5.26.1 Pembaruan Status Invoice Real-Time pada UI Grid**:
  - Pembaruan status invoice (Draft, Terkirim, Sebagian, Lunas, Dibatalkan) melalui dropdown atau tombol aksi langsung memperbarui UI grid seketika (*instant cache invalidation & refetch*) tanpa reload halaman, memastikan label status dan badge warna selalu mencerminkan data aktual.
- **5.26.2 Modal Registrasi Instan Perusahaan Klien Baru dari Form Invoice**:
  - Pada formulir pembuatan atau pengeditan invoice, pemilih perusahaan/klien dilengkapi tombol cepat **"+ Perusahaan / Klien Baru"**.
  - Jika nama perusahaan yang akan ditagihkan belum terdaftar dalam master data, operator dapat mengeklik tombol tersebut untuk memunculkan modal pembuatan perusahaan baru secara instan di tempat (*in-place modal*).
  - Data perusahaan baru langsung tersimpan ke basis data dan otomatis terpilih pada invoice yang sedang dibuat tanpa kehilangan data formulir yang sudah diisi.
  - Perusahaan yang baru dibentuk dapat dikelola lebih lanjut layaknya entitas penuh di dalam aplikasi (menambahkan anggota tim, proyek, dan kontak PIC).
- **5.26.3 Master Katalog Item Tagihan & Jasa (`MasterInvoiceItems`) & Kategori Terpusat (`MasterItemCategories`)**:
  - Pengelolaan katalog standar jasa dan produk penagihan: Kode Item, Nama Item/Jasa, Deskripsi, Satuan (Jam, Hari, Bulan, Paket), dan Harga Satuan Standar.
  - **Kategori Item Jasa sebagai Master Data (`MasterItemCategories`)**:
    - Kategori item jasa dan produk yang sebelumnya bertipe teks statis kini telah diintegrasikan menjadi entitas Master Data tersendiri.
    - Dikonfigurasikan langsung melalui menu **Konfigurasi Sistem > Master Data & SDLC > Subtab Kategori Item & Jasa**.
    - Dilengkapi atribut Nama Kategori, Kode Singkat, Palet Warna Hex, Ikon Grafis, Urutan Tampilan (*OrderIndex*), Cakupan Kepemilikan (Global untuk semua perusahaan atau spesifik perusahaan tertentu), dan Status Aktif.
    - Pada halaman Katalog Item Jasa (`/invoices/items`), opsi dropdown kategori terhubung secara dinamis dengan data master ini, dan setiap baris item menampilkan badge warna serta ikon sesuai konfigurasi master.
    - Proteksi integritas relasi: Kategori yang masih terikat dengan item katalog aktif tidak dapat dihapus sembarangan dan sistem memberikan saran penonaktifan (*soft-deactivation*).
  - Operator dapat memilih item dari katalog atau mengetik rincian kustom dengan kalkulasi subtotal, diskon, PPN (Pajak), dan total otomatis.
- **5.26.4 Dokumen Cetak & Ekspor PDF Standar A4 Profesional**:
  - Halaman khusus `/invoices/[id]/pdf` serta dialog modal pratinjau PDF interaktif.
  - Layout dokumen dirancang proporsional sesuai standar kertas A4: kop surat perusahaan, nomor invoice resmi, tanggal terbit & jatuh tempo, rincian klien, tabel item bergaris rapi, ringkasan kalkulasi pajak, petunjuk rekening transfer bank, serta tanda tangan otoritas.
  - Dilengkapi tombol cetak langsung (*window.print*) dengan styling CSS print media yang bersih tanpa elemen antarmuka web yang mengganggu.

### 5.27 Modul Kuota Penyimpanan Perusahaan & Batas Ukuran File (Company Storage Quotas & Upload File Size Limits)
Modul tata kelola penyimpanan data (*storage governance*) untuk menjaga kapasitas disk server tetap terkontrol:
- **5.27.1 Pengaturan Batas Kuota Penyimpanan per Perusahaan**:
  - Administrator dapat menentukan batas kuota penyimpanan maksimal (dalam Megabytes atau Gigabytes) untuk setiap tenant perusahaan melalui menu Konfigurasi Sistem.
  - Sistem melacak total pemakaian ruang penyimpanan secara real-time dari seluruh berkas lampiran catatan, dokumen, dan avatar milik pengguna perusahaan terkait.
  - Indikator persentase penggunaan kuota penyimpanan ditampilkan pada kartu konfigurasi perusahaan.
- **5.27.2 Batas Maksimal Ukuran File Unggahan (*Max Upload File Size*)**:
  - Pengaturan batas ukuran maksimal per berkas unggahan (default: 10 MB per berkas, dapat dikonfigurasi).
  - Validasi ukuran file dilakukan di sisi klien (*pre-flight client check*) dan di sisi server (*ASP.NET Core request filter*) guna mencegah *denial of service* dan konsumsi bandwidth berlebih.

### 5.28 Modul Pembayaran Invoice & Kas Masuk (Invoice Payments & Incoming Cash Ledger)
Modul tata kelola transaksi finansial masuk (*accounts receivable & cash inflow*) untuk memantau dan mencatat pelunasan tagihan dari klien secara akurat dan transparan:
- **5.28.1 Integrasi Alur Bisnis & Menu Navigasi**:
  - Dapat diakses langsung melalui submenu navigasi *Invoice & Tagihan > Pembayaran Tagihan* (`/invoices/payments`).
  - Halaman mengadopsi standar tata letak kartu metrik eksekutif, filter dinamis, tabel data modern dengan badge metode pembayaran, serta aksi cepat pencatatan transaksi baru.
- **5.28.2 4 Kartu KPI Finansial Kas Masuk Real-Time**:
  - **Total Kas Masuk**: Akumulasi seluruh nominal pembayaran berstatus berhasil yang telah diterima sistem.
  - **Pembayaran Bulan Ini**: Total penerimaan kas pada bulan kalender berjalan untuk evaluasi target *cashflow*.
  - **Rata-rata Pembayaran**: Rata-rata nominal per transaksi pembayaran yang masuk.
  - **Total Transaksi**: Total kuantitas transaksi pembayaran yang tercatat dalam sistem.
- **5.28.3 Formulir Input Pembayaran Tagihan (Standard Cash Inflow Form)**:
  - Form modal pencatatan pembayaran memuat 5 elemen data utama yang divalidasi ketat:
    1. **Tanggal Pembayaran**: Pemilih tanggal (*Interactive Datepicker*) dengan default hari ini.
    2. **Nama Klien**: Dropdown pemilih klien terintegrasi dengan Master Data Klien (`clients`) dan entitas perusahaan.
    3. **Metode Pembayaran**: Pilihan baku (*hardcoded options*):
       - `CASH` (Tunai)
       - `BANK TRANSFER` (Transfer Antar Bank)
       - `CREDIT` (Kartu Kredit / Nota Kredit)
       - `OTHERS` (Metode Lainnya / Giro)
    4. **Nominal Pembayaran**: Angka desimal presisi tinggi dengan format mata uang Rupiah (`Rp`), validasi nominal $\ge 0$.
    5. **Catatan Transaksi**: Area teks fleksibel (*Textarea*) hingga maksimal 1.500 karakter untuk mencantumkan nomor referensi transfer bank, nomor bukti setor kas, memo penagihan, atau keterangan khusus.
- **5.28.4 Filter, Pencarian & Ekspor Laporan Multi-Format**:
  - Filter rentang tanggal fleksibel (Tanggal Mulai dan Tanggal Akhir).
  - Filter metode pembayaran (`CASH`, `BANK TRANSFER`, dll.), filter perusahaan tenant, dan filter klien.
  - Kotak pencarian cerdas yang memfilter secara instan pada kolom catatan transaksi dan nama klien.
  - Ekspor data transaksi dalam format **Microsoft Excel (.xlsx)**, **CSV**, dan **Cetak PDF Ringkas**.
- **5.28.5 REST API Endpoints Pembayaran**:
  - `GET /api/invoices/payments` — Mengambil daftar pembayaran dengan filter halaman, rentang tanggal, metode, klien, dan pencarian.
  - `POST /api/invoices/payments` — Mencatat transaksi pembayaran baru dan memperbarui status pelunasan invoice terkait.
  - `DELETE /api/invoices/payments/{id}` — Menghapus rekaman pembayaran (khusus Administrator).

---

## 6. SPESIFIKASI NON-FUNGSIONAL, KEAMANAN & PRIVASI DATA

### 6.1 Keamanan & Proteksi Data
1. **Anti-CSRF Protection**: Form mutasi state dilindungi token `@Html.AntiForgeryToken()`.
2. **Role-Based Authorization**: Filter `[Authorize(Roles = "Admin")]` dan verifikasi hak akses berbasis job title.
3. **Pencegahan SQL Injection**: Seluruh akses database menggunakan parameterized LINQ queries EF Core.
4. **Sanitasi Path & File Storage**: Proteksi path traversal (`../`) dan validasi MIME type serta ekstensi file upload.
5. **Proteksi Zip-Slip Path Traversal**: Verifikasi ketat path ekstraksi saat mengurai arsip zip payload sinkronisasi (`Path.GetFullPath(dest).StartsWith(baseDirectory)`) guna mencegah penimpaan berkas di luar folder `wwwroot/uploads`.
6. **Data Protection & Secret Handling**: Enkripsi cookie session dan verifikasi token autentikasi API Secret Key.

### 6.2 Performa & Keandalan
1. **Index Optimization**: Indeks database pada `Tasks.ProjectId`, `Tasks.AssignedToUserId`, `Tasks.ParentTaskId`, `AttendanceRecords.UserId`, `AttendanceRecords.Date`, dan `AuditLogs.Timestamp`.
2. **Efisiensi File Streaming**: Endpoint download berkas menggunakan `PhysicalFileResult` stream native ASP.NET Core.
3. **SQLite Database Compaction**: Fitur *Shrink Database (VACUUM)* untuk menjaga ukuran file basis data tetap ringkas.

---

## 7. PANDUAN DOCKER CONTAINERIZATION, GIT REPOSITORY & DEPLOYMENT

### 7.1 Multi-Stage Dockerfile
Aplikasi dikompilasi menggunakan multi-stage build resmi Microsoft:
- **Build Stage**: `mcr.microsoft.com/dotnet/sdk:8.0` (NuGet restore & Release build).
- **Runtime Stage**: `mcr.microsoft.com/dotnet/aspnet:8.0` (Ukuran image ringan & aman).
- **Binding Port**: `http://+:5000` dan `http://+:8080`.

### 7.2 Docker Compose & Persistent Volumes
```yaml
services:
  trackerkerja:
    image: trackerkerja:latest
    build:
      context: .
      dockerfile: Dockerfile
    container_name: trackerkerja_app
    restart: unless-stopped
    ports:
      - "5000:5000"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ASPNETCORE_URLS=http://+:5000
      - ConnectionStrings__DefaultConnection=Data Source=data/trackerkerja.db
      - GlobalBaseUrl=http://localhost:5000
      - Jwt__Key=TrackerKerja_SuperSecretKey_Production_2026_Min256BitsLongKey!
      - Jwt__Issuer=TrackerKerja
      - Jwt__Audience=TrackerKerjaClient
    volumes:
      - ./db_data:/app/data
      - ./uploads:/app/wwwroot/uploads
```

### 7.3 Perintah Menjalankan Aplikasi

#### 1. Via Docker Compose:
```bash
docker compose up -d --build
```

#### 2. Via PowerShell Script Helper (Windows):
```powershell
.\docker-run.ps1 init-data
.\docker-run.ps1 up
```

#### 3. Via .NET CLI (Development):
```bash
dotnet run --urls=http://localhost:5000
```

---

### 7.4 Repositori GitHub & Sinkronisasi Kode

- **URL Repositori**: 👉 **`https://github.com/zhavick/TaskWorkerPro.git`**
- **Branch Utama**: `modern`
- **Script Push Otomatis**:
```powershell
.\git-push.ps1
```

---

### 📦 Berkas Referensi Terkait
- **Dokumentasi Teknis**: [TSD.md](TSD.md)
- **Buku Panduan Pengguna**: [USER_GUIDE.md](USER_GUIDE.md)
- **Ringkasan Proyek**: [README.md](README.md)
- **Panduan Docker**: [DOCKER_GUIDE.md](DOCKER_GUIDE.md)
- **Panduan QA & SOP**: [QA/README.md](QA/README.md)
- **Spreadsheet Pelacakan QA**: [Tracking_Test_Case_E2E_TrackerKerja.xlsx](QA/Tracking_Test_Case_E2E_TrackerKerja.xlsx)
- **Postman Collection**: [TrackerKerja_Postman_Collection.json](TrackerKerja_Postman_Collection.json)
- **Postman Environment**: [TrackerKerja_Postman_Environment.json](TrackerKerja_Postman_Environment.json)


---

## Lampiran A: Pembaruan Fungsional v4.6

> Tanggal pembaruan: 10 Desember 2026. Lampiran ini merangkum perubahan fungsional sejak rilis v4.5.

### A.1 Preferensi Notifikasi Pengguna (`/profile/notification`)
- **Tujuan**: pengguna dapat mengaktifkan / menonaktifkan jenis notifikasi dan preferensi tersimpan permanen per akun.
- **Aturan bisnis**: default seluruh preferensi **aktif**. Notifikasi yang dinonaktifkan **tidak dibuat dan tidak dikirim real-time**.

| Toggle | Kategori Notifikasi | Efek Saat Dinonaktifkan |
| :--- | :--- | :--- |
| Penugasan & Perubahan Tugas | `Task`, `Project` | Notifikasi tugas/proyek tidak dikirim ke pengguna. |
| Pengingat Batas Waktu (Due Date) | `Deadline` | Pengingat 24 jam sebelum tenggat tidak dikirim. |
| Pengumuman Resmi Manajemen | `Announcement` | Popup pengumuman saat login tidak tampil dan notifikasi pengumuman tidak dikirim. |
| Peringatan Keamanan & Sesi | `Security` | Notifikasi login baru / percobaan login gagal tidak dikirim. |

- **Pengingat tenggat otomatis**: tugas yang belum selesai dengan `DueDate` dalam 24 jam ke depan diingatkan satu kali per 48 jam.
- **Peringatan keamanan**: dikirim ke pemilik akun pada login berhasil dan pada setiap percobaan login gagal.
- **Catatan**: saluran email belum tersedia; preferensi hanya mengatur notifikasi di dalam aplikasi (lonceng, toast real-time, popup).

### A.2 Perbandingan Jumlah Data Sebelum Sinkronisasi
- Sebelum **Push** (child → host) atau **Pull** (host → child), sistem membandingkan total data pada 12 entitas (perusahaan, pengguna, proyek, tugas, catatan, lampiran, sesi/timesheet, presensi, badge, invoice, dokumen, pesan).
- Dialog menampilkan kolom *Lokal (Child)*, *Host Induk*, dan *Selisih*.
- **Peringatan risiko tertimpa**: bila tujuan sinkronisasi memiliki data lebih banyak daripada sumber (host untuk Push, lokal untuk Pull), entitas terkait disebutkan dan tombol berubah menjadi *"Tetap Lanjutkan"*.
- Bila opsi *Kosongkan data sebelum sinkronisasi* aktif pada Pull, ditampilkan peringatan bahwa seluruh data lokal akan dihapus.
- Bila perbandingan gagal (host tidak terjangkau), sinkronisasi **dibatalkan** demi keamanan data.
- **Batasan**: perbandingan hanya pada jumlah baris, bukan kesamaan isi data.

### A.3 Durasi Pekerjaan Sesuai Jam Kerja & Jadwal Presensi
- Pengaturan baru pada `/configuration`: **"Sesuaikan dengan waktu kerja"** (checkbox).
  - **Dicentang**: durasi pekerjaan yang diinput pada Task ditempatkan di dalam jam kerja pengguna (mis. 08:00–17:00).
  - **Tidak dicentang**: durasi dimulai dari waktu saat ini.
- Pada `/attendance`: jadwal default **clock-in 08:00** dan **clock-out 17:00**; pengguna dapat mengubah jadwal dan mengaktifkan **randomisasi** jam presensi dalam rentang menit tertentu. Presensi otomatis dari tugas memakai jadwal ini.

### A.4 Impor Excel dengan Rekonsiliasi Jumlah Data
- **Preview**: kartu & filter *Duplikat File*, badge `Duplikat #Baris`, banner rekonsiliasi (baru vs diperbarui vs sudah ada vs duplikat dalam file vs error vs baris kosong vs sheet diabaikan).
- **Hasil**: ringkasan *Baris Diproses, Tugas Baru Masuk, Diperbarui, Duplikat di File, Dilewati/Error, Proyek/User Baru* dan daftar **Rincian Selisih** (nomor baris Excel, sheet, judul, kategori, alasan).
- **Perbaikan**: tugas berjudul sama pada **proyek berbeda** tidak lagi saling menimpa.

### A.5 Perbaikan & Penyempurnaan Lain
- **Cek Duplikasi Tugas** (`/tasks`): tombol yang menampilkan popup daftar nama tugas yang terduplikasi.
- **Kanban**: warna kartu tugas mengikuti palet tema aktif (terbaca baik pada mode terang & gelap).
- **Dashboard (Project Manager)**: chart *Pencapaian Pengerjaan Tim (Timesheet)* menampilkan seluruh anggota tim, bukan hanya PM.
- **Profil**: riwayat karir & skill (`/profile/career`); *Posisi/Status Kerja* kini opsional dan penyimpanan diperbaiki; foto profil tidak bertabrakan dengan cover panoramik; galeri cover bertema awan, gunung, perkebunan, pantai, kota modern, dan gurun.
- **Impor paket ZIP** berjalan di latar belakang dengan toast progres persisten di bawah layar (pengguna dapat tetap bekerja; jangan reload paksa halaman).
- **Ekspor ZIP / SQL** memuat seluruh tabel data (termasuk `invoice_payments` dan `master_item_categories`) **kecuali audit trail**.
- **Reward Store**: Administrator dapat menghapus katalog hadiah.
- **Ekspor Excel** pada halaman Tugas, Timesheet, dan Laporan diperbaiki.
- Tab *Jejak Audit* dihapus dari halaman Konfigurasi (Audit Trail tetap tersedia pada menu `/audit-trail`).

---

## Lampiran B: Pembaruan Fungsional v4.7

> Tanggal pembaruan: 14 Desember 2026. Lampiran ini merangkum perubahan fungsional sejak rilis v4.6.

### B.1 Kolaborasi & Sharing Proyek dengan Perusahaan Client (`/projects/[id]` & `/projects`)
- **Daftar Perusahaan Client & User Login**: Kartu *Kolaborasi & Sharing Client* pada halaman detail proyek (serta dropdown Perusahaan Client pada modal tambah/edit proyek) kini memuat **seluruh perusahaan terdaftar** beserta daftar user pada perusahaan tersebut dan status kesiapan loginnya (`Dapat Login` vs `Belum Disetujui` / `Nonaktif`).
- **Sharing & Target Notifikasi User Client**: Administrator atau Project Manager perusahaan pemilik proyek dapat langsung membagikan proyek ke perusahaan client terdaftar mana pun, memilih user client yang dituju untuk menerima notifikasi langsung, dan menyimpan pengaturan sharing tanpa terhalang syarat relasi awal.
- **Visibilitas Proyek bagi User Client yang Login**: User perusahaan client yang telah login otomatis melihat proyek yang dibagikan pada halaman `/projects` dan dapat membuka informasi lengkap proyek beserta daftar & progres tugas di `/projects/[id]` dalam mode baca (*read-only*). Pengguna dari perusahaan lain yang tidak dibagikan tetap menerima penolakan akses (`403 Forbidden`).

### B.2 Perbaikan Pusat Notifikasi & Riwayat Aktivitas (`/notifications`)
- **Penghapusan & Status Dibaca Akurat**: Menghapus mekanisme *auto-re-seeding* notifikasi contoh yang sebelumnya membuat notifikasi yang sudah dihapus atau dibaca muncul kembali sebagai *belum dibaca*.
- **Broadcast & Penghapusan Administrator**: Administrator dapat mengirim notifikasi broadcast (resolusi `CompanyId` otomatis tanpa fallback hardcoded ID `1`), menandai dibaca, dan menghapus notifikasi lintas perusahaan dengan pembaruan tampilan secara instan dan umpan balik error yang jelas.

### B.3 Auto-Split Download Paket Sinkronisasi > 200 MB
- Ketika paket ekspor sinkronisasi offline (`.ZIP` atau `.SQL`) berukuran **melebihi 200 MB**, sistem secara otomatis memecah file unduhan menjadi beberapa bagian (*part*) berukuran masing-masing **100 MB** (`part01`, `part02`, dst.) dan menampilkan daftar tombol unduh per bagian pada halaman Konfigurasi.

### B.4 Server-Side CLI Import Runner (`.ZIP` / `.SQL`)
- Administrator server dapat melakukan impor paket `.zip` atau `.sql` secara langsung melalui terminal server menggunakan perintah `--import-cli` atau skrip pendamping `import-cli.ps1` (Windows) dan `import-cli.sh` (Linux/macOS/Docker) tanpa batasan timeout HTTP browser.

### B.5 Perbandingan Pre-Sync Modul Invoice & Master Item Invoice
- Dialog perbandingan jumlah data Host vs Child sebelum sinkronisasi (`POST /api/sync/compare`) kini wajib menampilkan baris hitungan untuk **Invoice**, **Item Invoice**, **Pembayaran Invoice**, dan **Master Item Invoice**.
- Modul **Master Data Rincian Item Invoice** tersedia di halaman Konfigurasi (`/configuration`) dan `/invoices/items` agar rincian item penagihan mudah dikelola lintas proyek.
- Halaman `/invoices` mendukung akses URL langsung untuk kemudahan peninjauan data tagihan.

### B.6 Progress Bar Impor Excel & Penyelarasan Format Ekspor Excel
- **Progress Bar Impor Excel**: Modal *Impor Tugas dari Excel* menampilkan bilah progres langsung (*real-time*) saat fase unggah/analisis file maupun fase penyimpanan (*commit*) batch tugas.
- **Format Standar (`Task Tracker v2.xlsx`)**: Output ekspor Excel standar disesuaikan penuh ke struktur multi-sheet 26 kolom beserta perbaikan parsing nama berkas `Content-Disposition` UTF-8.
- **Format ARMS**: Output ekspor Excel format ARMS diselaraskan dengan struktur resmi `task_tracker_company_export`.

### B.7 Penyempurnaan Developer Tools & Master Data Hari Libur
- **JSON & SQL Beautifier → Catatan Kerja**: Hasil pemformatan pada Developer Tools dapat langsung disimpan ke modul **Catatan (`WorkNote`)**.
- **Master Data Hari Libur**: Perbaikan submit modal penambahan hari libur, filter lintas perusahaan, sinkronisasi sequence PostgreSQL, dan pembaruan grid otomatis setelah penyimpanan.
- **Integrasi Data Seed & Deployment Terbaru**: Paket ekspor terbaru telah terintegrasi ke `database/init/sync_data.sql` & `sync_data.json` berikut 161 berkas upload bawaan dan sinkronisasi sequence di `01_init_schema.sql`.

---

## Lampiran C: Pembaruan Fungsional v4.8

> Tanggal pembaruan: 17 Desember 2026. Lampiran ini merangkum penambahan dan penyempurnaan fungsional sejak rilis v4.7.

### C.1 Pembersihan Data (Purge) Parsial per Perusahaan Ber-Task (`RESET-PARTIAL-<COMPANY ALIAS>`)
- Pada menu **Konfigurasi → Pemeliharaan Data** (`/configuration`), Administrator memiliki tiga opsi pembersihan operasional:
  1. **Reset Total (`RESET-TOTAL`)**: menghapus seluruh data operasional lintas perusahaan (dengan mempertahankan akun Administrator, Master Data, dan Pengumuman).
  2. **Reset Parsial per Perusahaan (`RESET-PARTIAL-<COMPANY ALIAS>`)**: hanya menampilkan dan mengizinkan pembersihan pada **perusahaan yang saat ini memiliki data tugas (task)**. Administrator memilih perusahaan target dan cakupan data operasional di perusahaan tersebut (Tugas & Sesi Kerja wajib, serta opsional Proyek, Catatan Kerja, Presensi Karyawan, dan User Non-Admin perusahaan tersebut), lalu mengetik kata kunci `RESET-PARTIAL-<COMPANY ALIAS>` (mis. `RESET-PARTIAL-ELISTEC`).
  3. **Pembersihan Modular Global (`KONFIRMASI`)**: membersihkan kategori operasional terpilih lintas sistem.
- **Jaminan Isolasi Multi-Perusahaan**: pada mode `RESET-PARTIAL-<COMPANY ALIAS>`, data seluruh perusahaan lain yang sedang di-*maintain* tetap 100% utuh sehingga Administrator tidak perlu melakukan eksport dan import ulang.

### C.2 Kelengkapan Kolom Hasil Ekspor Tugas Excel
- Ekspor tugas ke Excel pada seluruh mode (Format Standar `Task Tracker v2.xlsx`, Format `ARMS`, serta halaman **Laporan** `/reports`) melengkapi pengisian keenam kolom operasional: `start_date`, `jenis_task`, `module_name`, `complete_date` (`completed_date`), `kendala`, dan `solusi`, serta mempertahankan nilai-nilai tersebut saat berkas diimpor kembali.

### C.3 Pembagian Batch Otomatis Sinkronisasi & Impor Skala Besar
- Untuk mencegah kegagalan serialisasi payload besar (`The JSON value of length ... is too large and not supported`), proses sinkronisasi dan impor data berskala besar secara otomatis dipecah ke dalam beberapa batch berdasarkan **pembagian domain data** dan **periode waktu bulanan (`yyyy-MM`)**, dilengkapi pengiriman berkas lampiran terpartisi (`20 MB` per chunk) serta mekanisme *auto-fallback*.

### C.4 CLI Import melalui Server Induk dengan 5 Informasi Otorisasi
- Utilitas CLI Import (`import-cli.ps1` / `import-cli.sh` / `--import-cli`) mengizinkan Administrator menarik dan mengimpor data langsung dari **Server Induk** melalui terminal dengan memasukkan 5 informasi: **1. Token**, **2. Password Admin** (divalidasi terhadap akun Administrator sistem), **3. Host Server Induk**, **4. SSL Enable (`true`/`false`)**, dan **5. Pengosongan Data (`true`/`false`)**.

### C.5 Pembaruan Modul User Guide di Dalam Aplikasi (`/guide` & Modal Bantuan)
- Halaman **Buku Panduan Pengguna** (`/guide`) dan modal **Panduan Sistem & Pusat Bantuan** (`?` di topbar) diperbarui ke versi **v4.8** (19 Bab) agar selaras penuh dengan seluruh modul enterprise, alur sinkronisasi batch/CLI, ekspor Excel, dan pembersihan parsial per perusahaan.


---

## Lampiran D: Pembaruan Fungsional v4.9

> Tanggal pembaruan: 19 Desember 2026. Lampiran ini merangkum penambahan dan penyempurnaan fungsional sejak rilis v4.8.

### D.1 Modul Gantt Chart, Task Dependency & Kapasitas Beban Kerja Tim (`/workload-planner`)
- **Gantt Chart**: timeline seluruh tugas (filter proyek, PIC, status, pencarian) dengan bar progress, penanda *Blocked* (pendahulu belum selesai), dan penanda *Konflik Jadwal*.
- **Task Dependency**: relasi pendahulu → penerus bertipe `FinishToStart`, `StartToStart`, `FinishToFinish`, dan `Blocker` dengan *lag days* dan catatan. Sistem menolak relasi diri sendiri, relasi duplikat, dan relasi melingkar (*circular dependency*, baik langsung maupun bertingkat).
- **Workload Planner**: kapasitas standar **40 jam/minggu** per anggota, status utilisasi `Available` (< 70%), `Optimal` (70–100%), `Overloaded` (> 100%), filter keahlian (`UserSkill`), navigasi minggu, serta alokasi 1-klik tugas yang belum ditugaskan (*unassigned*).
- **Ekspor/Impor Excel**: ekspor 3 sheet (Jadwal Gantt, Task Dependencies, Kapasitas Tim), unduh template, dan impor ketergantungan (dicatat pada `ImportLogs`).

### D.2 Modul Sign-Off Deliverable / UAT & BAST Digital (`/sign-offs`)
- **Status**: `Draft` → `PendingClientApproval` → `Approved` / `RevisionRequested` / `Rejected`.
- **Dokumen**: nomor otomatis `BAST-YYYYMM-XXXX` atau `UAT-YYYYMM-XXXX`, judul, milestone, checklist deliverable, proyek, perusahaan klien, serta PIC klien.
- **Keputusan**: hanya perwakilan perusahaan klien terkait (atau PM/Admin untuk dokumen internal tanpa perusahaan klien) yang dapat memutuskan. *Revisi* dan *Tolak* wajib disertai catatan. Pengajuan ulang pasca-revisi menaikkan penghitung revisi.
- **Segel digital**: persetujuan menghasilkan hash **SHA-256** (`DigitalSignatureHash`, 64 karakter); dokumen yang telah disetujui tidak dapat diubah lagi. Tersedia pratinjau & cetak **Sertifikat BAST Digital** serta riwayat persetujuan (*approval timeline*).
- **Ekspor/Impor Excel**: rekap dokumen, template impor, dan impor dokumen draf.

### D.3 Integrasi Wajib Kedua Modul
| Integrasi | Implementasi |
| :--- | :--- |
| Audit Trail | Modul `Gantt & Beban Kerja Tim` dan `UAT & BAST Digital` tercatat otomatis beserta ringkasan aksi Bahasa Indonesia dan filter modul. |
| Import / Export | Excel per modul + paket sinkronisasi (Online Sync, ZIP, SQL Dump) memuat `task_dependencies`, `deliverable_sign_offs`, `deliverable_sign_off_histories`, serta flag modul perusahaan. |
| Menu | Grup **OPERASIONAL KERJA**: *Gantt & Beban Kerja* dan *UAT & BAST Digital*, disaring menurut matriks modul perusahaan. |
| Matriks Modul Perusahaan | Kolom `EnableWorkload` dan `EnableSignOff` (default aktif) pada Matriks Modul di `/configuration`; modul nonaktif ditolak `403` bagi non-admin (perusahaan klien tetap dapat memproses dokumen yang ditujukan kepadanya). |

### D.4 Penyempurnaan Fungsional Lainnya
- **Tanggal mulai tugas otomatis**: bila tidak diisi saat tugas dibuat, `StartDate` = waktu pembentukan tugas.
- **Generate otomatis 8 jam Timesheet**: (1) satu tugas dengan tanggal akhir pada hari tersebut → 8 jam penuh; (2) dua tugas atau lebih dengan tanggal akhir sama → 8 jam dibagi di antara tugas; (3) tugas dengan irisan rentang waktu berbeda → 8 jam hari itu dibagi bersama tugas yang beririsan.
- **Komunikasi & berbagi proyek perusahaan pembuat–klien**: user perusahaan klien dan pembuat dapat saling berkirim pesan dan melihat profil; proyek perusahaan pembuat dapat dibagikan ke klien.
- **Hak akses Invoice, Item, dan Pembayaran**: hanya Project Manager ke atas; role lain ditolak (`403`).
- **Pembayaran kurang bayar**: kolom nominal pada pembayaran; bila kurang dari tagihan, pembayaran tetap tercatat dan selisih ditampilkan pada kartu **Selisih** (di antara *Menunggu Pembayaran* dan *Overdue*).
- **Repositori dokumen**: ZIP diizinkan dalam batas ukuran file perusahaan; dokumen MS Office tanpa pratinjau (tombol unduh); Markdown dirender sebagai Markdown; pengunggah dapat mengedit dokumennya, PM hingga Admin dapat mengedit dan menghapus.
- **Profil**: jenis kelamin, agama, hobi; timeline karir; hingga 10 skill ber-progress bar; cover lebih besar; halaman profil publik (`/profile/[id]`) berisi ringkasan tugas, foto & cover, *last login*, proyek, dan chart.

### D.5 Pembaruan Dokumentasi & User Manual In-App
- `README.md`, `FSD.md`, `TSD.md`, `USER_GUIDE.md`, `POSTMAN_GUIDE.md` serta salinan di `documents/` diperbarui ke v4.9.
- Halaman `/guide` dan modal bantuan (`?`) diperbarui ke v4.9 dengan bab baru untuk Gantt & Workload Planner, UAT & BAST Digital, dan ringkasan fitur v4.9.

---

## Lampiran E: Pembaruan Fungsional v4.10

> Tanggal pembaruan: 23 Desember 2026. Lampiran ini merangkum penambahan fungsional sejak rilis v4.9.

### E.1 Sinkronisasi Lanjutan (Resumable Checkpoint)
- Apabila proses sinkronisasi (**Push Multi-Batch**, pengiriman *chunk* berkas besar, atau **Impor ZIP**) terputus/gagal di tengah jalan, progres batch yang telah sukses otomatis tersimpan.
- Ketika Administrator menjalankan sinkronisasi kembali, sistem hanya melanjutkan pengiriman/pemrosesan **bagian yang belum terimport** sehingga tidak perlu mengulang dari awal.
- Halaman `/configuration` → tab **Sinkronisasi** menyediakan banner **Checkpoint Sinkronisasi Tersedia** dengan tombol **Lanjutkan (Resume)** dan **Reset & Mulai Ulang**.

### E.2 Notifikasi Invoice Terkirim (`Sent`) & Akses Lihat Read-Only bagi Perusahaan Client
- Ketika invoice diubah statusnya menjadi **`Sent` (Terkirim)**, seluruh user aktif & disetujui di perusahaan client penerima otomatis menerima notifikasi di dalam aplikasi bahwa mereka menerima invoice dari perusahaan pengirim (beserta tautan langsung `/invoices?viewInvoiceId={id}`).
- User perusahaan client (termasuk non-PM) dapat membuka dan mencetak PDF invoice tersebut dalam mode baca (*read-only*). Invoice berstatus `Draft` tetap disembunyikan dan seluruh aksi ubah/hapus/bayar tetap dibatasi untuk perusahaan pengirim.

### E.3 Pembaruan Dokumentasi & Skrip QA untuk SIT/UAT
- Folder `QA/` (`QA/README.md` dan `QA/sanity_test_runner.py`) diperbarui ke standar **26 modul** untuk mendukung siklus pengujian **SIT** & **UAT**.
