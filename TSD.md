# 📘 TECHNICAL SPECIFICATION DOCUMENT (TSD)
# WORK TRACKER PRO (TRACKERKERJA MODERN)

> **Dokumen Spesifikasi Teknis: Arsitektur Pengambilan Data, Controller, API Endpoint, Layanan Backend, Desain Basis Data Relasional, dan Otomasi Deployment**  
> **Versi Sistem:** v4.10 Resumable Checkpoint Sync, Client Invoice `Sent` Notifications & Read-Only View, & Updated SIT/UAT QA Suite Edition  
> **Target Framework:** Next.js 16 (React 19, TypeScript), .NET 8.0 (C# 12 Web API), Entity Framework Core 8  
> **Mesin Basis Data:** PostgreSQL 16 & SQLite 3 (Write-Ahead Logging / WAL Mode)  
> **Status Dokumen:** Approved & Published  
> **Tanggal Rilis:** 23 Desember 2026  

---

## DAFTAR ISI

1. [INFORMASI DOKUMEN & RINGKASAN ARSITEKTUR](#1-informasi-dokumen--ringkasan-arsitektur)
   - 1.1 Metadata & Riwayat Versi
   - 1.2 Ringkasan Arsitektur Aplikasi
   - 1.3 Pola Pengambilan Data (Data Access Pattern & Lifecycles)
   - 1.4 Pipeline Autentikasi Ganda (Dual Authentication Pipeline)
2. [SPESIFIKASI TEKNIS PENGAMBILAN DATA BERDASARKAN MODUL](#2-spesifikasi-teknis-pengambilan-data-berdasarkan-modul)
   - 2.1 Modul Manajemen Tugas & Sub-Tugas (Tasks, Subtasks, Kanban & Obstacles)
   - 2.2 Modul Proyek, Analitik Finansial & Alokasi Massal Tugas (Projects & Milestones)
   - 2.3 Modul Timesheet & Multi-Timer Sesi Kerja (Timesheets & WorkSessions)
   - 2.4 Modul Presensi Terpadu & Rekonsiliasi Kehadiran (Attendance Records)
   - 2.5 Modul Direktori Anggota Tim, Profil & Manajemen Akun (Members & Identity)
   - 2.6 Modul Dokumentasi Kerja & Lampiran Berkas (Work Notes & Attachments)
   - 2.7 Modul Sinkronisasi Multi-Instance & Paket Offline (Sync Engine & Delta Streaming)
   - 2.8 Modul Gamifikasi, Penghargaan Badge & Leaderboard (Gamification Engine)
   - 2.9 Modul Integrasi Email SMTP & Template Dinamis (Email Engine)
   - 2.10 Modul Audit Trail & Log Keamanan Sistem (Audit Logging)
   - 2.11 Modul Developer Tools (SQL Beautifier & JSON Tools)
   - 2.12 Modul Master Data & Pengaturan Sistem (Master Data & Settings)
   - 2.13 Modul Dashboard Eksekutif & Visualisasi Metrik (Dashboard Analytics)
   - 2.14 Modul Autentikasi, Token JWT & Validasi Sesi (Auth & Session Guard)
   - 2.15 Arsitektur Tata Letak Studio Bentang Penuh (Full-Width Responsive Studio Layout)
   - 2.16 Spesifikasi Teknis Pengujian Mutu Terpadu (QA Verification Engine & E2E Test Matrix Architecture)
   - 2.17 Modul Pengumuman Resmi & Modal Popup Terpadu (Announcement Module)
   - 2.18 Modul Kompaksi Basis Data & Defragmentasi Storage (VACUUM Engine)
   - 2.19 Panduan Docker Containerization, Git Helper & Postman Collection
   - 2.20 Modul Panduan Pengguna Interaktif (Interactive User Guide & Role-Based Documentation)
   - 2.21 Modul Deteksi Integritas, Peringatan Dashboard & Pembersihan Duplikasi Tugas Redundan (Duplicate Tasks Detection & Redundancy Cleanup Engine)
   - 2.22 Modul Konfigurasi Gamifikasi Dinamis, Nilai Tukar Poin Rupiah & Plafon Anggaran Klaim Bulanan (Dynamic Gamification Settings & Claim Budgeting Engine)
   - 2.23 Modul Invoice & Penagihan: Registrasi Instan Perusahaan, Master Item Jasa & Dokumen Cetak PDF A4 (Invoices, Instant Client Registration & PDF Export)
   - 2.24 Modul Kuota Penyimpanan Perusahaan & Batas Ukuran File (Company Storage Quotas & Upload File Size Limits)
   - 2.25 Modul Pembayaran Invoice & Kas Masuk (Invoice Payments & Incoming Cash API Architecture)
   - 2.26 Sinkronisasi Paket Skala Besar 500MB, Air-Gapped Clean Data & PostgreSQL Npgsql 8+ Strict UTC Converter
3. [SECTION KHUSUS: DATABASE SPECIFICATION & ARCHITECTURE](#3-section-khusus-database-specification--architecture)
   - 3.1 Filosofi Desain Basis Data & Storage Engine
   - 3.2 Entity Relationship Diagram (ERD Lengkap)
   - 3.3 Relasi Antar Tabel & Foreign Key Constraints
   - 3.4 Katalog Skema Tabel, Tipe Data & Atribut Kolom
   - 3.5 Contoh Data Representatif (Sample Data Nyata per Tabel)
   - 3.6 Strategi Indeks, Integritas Data & Konkurensi WAL
4. [STANDAR KEAMANAN AKSES DATA & TRANSAKSI](#4-standar-keamanan-akses-data--transaksi)
   - 4.1 Transaksi Atomik Multi-Tabel (`IDbContextTransaction`)
   - 4.2 Proteksi SQL Injection & Parameterized LINQ
   - 4.3 Isolasi Multi-Tenancy Berbasis `CompanyId` & Registrasi Kode Perusahaan
   - 4.4 Keamanan File Upload & MIME Whitelisting
5. [LAMPIRAN A: PEMBARUAN TEKNIS v4.6](#lampiran-a-pembaruan-teknis-v46-10-desember-2026)
   - A.1 Preferensi Notifikasi · A.2 Perbandingan Data Pra-Sinkronisasi · A.3 Durasi Tugas & Jadwal Presensi · A.4 Impor Excel & Rekonsiliasi · A.5 Dashboard PM · A.6 Profil & Karir · A.7 Ekspor/Impor & Lain-lain
6. [LAMPIRAN B: PEMBARUAN TEKNIS v4.7](#lampiran-b-pembaruan-teknis-v47-14-desember-2026)
7. [LAMPIRAN C: PEMBARUAN TEKNIS v4.8](#lampiran-c-pembaruan-teknis-v48-17-desember-2026)
8. [LAMPIRAN D: PEMBARUAN TEKNIS v4.9](#lampiran-d-pembaruan-teknis-v49-19-desember-2026)

---

## 1. INFORMASI DOKUMEN & RINGKASAN ARSITEKTUR

### 1.1 Metadata & Riwayat Versi

| Properti Dokumen | Rincian Teknis |
| :--- | :--- |
| **Nama Dokumen** | Technical Specification Document (TSD) Work Tracker Pro (TrackerKerja Modern) |
| **Kode Dokumen** | TSD-WTP-4.9-202612 |
| **Versi Aplikasi** | v4.8 Company Partial Purge (`RESET-PARTIAL-<ALIAS>`), Complete Task Excel Export, Auto-Batched Sync & Remote CLI Import Edition |
| **Arsitek Sistem** | Senior Systems & Software Engineering Team |
| **Klasifikasi Akses** | Internal Development Team, Technical Leads, DevOps, & DB Administrator |
| **Tanggal Pembaruan** | 19 Desember 2026 (v4.9, lihat Lampiran D) |

---

### 1.2 Ringkasan Arsitektur Aplikasi

TrackerKerja dibangun menggunakan arsitektur hybrid **ASP.NET Core 8.0**:
1. **Server-Side Rendered (SSR) Presentation Layer**: Menggunakan ASP.NET Core MVC (Razor Views `.cshtml`) untuk peramban desktop dan antarmuka operasional pengguna internal.
2. **RESTful Web API Layer**: Menggunakan ASP.NET Core API Controllers (`[ApiController]`) di bawah prefix route `/api/*` untuk melayani panggilan AJAX asinkron (*zero page reload*), integrasi klien eksternal, dan pertukaran data sinkronisasi multi-instance.
3. **Business Logic & Service Layer**: Berisi layanan inti seperti `DatabaseSyncService`, `ExcelSyncService`, `EmailService`, `GamificationService`, dan `JwtService`.
4. **Data Access Layer**: Didukung oleh **Entity Framework Core 8.0** (`AppDbContext`) yang berinteraksi langsung dengan berkas basis data SQLite 3 melalui driver `Microsoft.EntityFrameworkCore.Sqlite`.

```mermaid
graph TD
    subgraph Client Layer
        WebBrowser["Web Browser (Razor Views + Vanilla JS + AJAX)"]
        ExternalClient["External Client / Swagger UI / Child Instances"]
    end

    subgraph Security & Middleware Pipeline
        AuthMiddleware["Authentication Middleware (Cookie + JWT Bearer)"]
        AuditFilter["AuditLogActionFilter (Automated Audit Logging)"]
        SessionGuard["Session Inactivity Guard (60 Min Max / 5 Min Alert)"]
    end

    subgraph Application Controller Layer
        MVCControllers["MVC Controllers (Task, Timesheet, Member, Attendance, etc.)"]
        ApiControllers["API Controllers (/api/tasks, /api/attendance, /api/sync, etc.)"]
    end

    subgraph Service Layer
        SyncService["DatabaseSyncService (Push / Pull / ZIP)"]
        ExcelService["ExcelSyncService (ClosedXML Standard & ARMS)"]
        EmailService["EmailService (MailKit SMTP + Dynamic Templates)"]
        GamifyService["GamificationService (Badges, EXP, Triggers)"]
        JwtService["JwtService (HMAC-SHA256 Token Engine)"]
    end

    subgraph Data Access Layer
        AppDbContext["Entity Framework Core 8 (AppDbContext)"]
        SQLiteDB[("SQLite 3 Database (trackerkerja.db - WAL Mode)")]
        FileStorage[("Physical File Storage (/wwwroot/uploads/)")]
    end

    WebBrowser --> AuthMiddleware
    ExternalClient --> AuthMiddleware
    AuthMiddleware --> AuditFilter
    AuditFilter --> SessionGuard
    SessionGuard --> MVCControllers
    SessionGuard --> ApiControllers

    MVCControllers --> AppDbContext
    MVCControllers --> ServiceLayer
    ApiControllers --> AppDbContext
    ApiControllers --> ServiceLayer

    SyncService --> AppDbContext
    SyncService --> FileStorage
    ExcelService --> AppDbContext
    GamifyService --> AppDbContext
    EmailService --> AppDbContext
    JwtService --> AppDbContext

    AppDbContext --> SQLiteDB
```

---

### 1.3 Pola Pengambilan Data (Data Access Pattern & Lifecycles)

Pengambilan data di seluruh sistem mengikuti standar efisiensi tingkat enterprise:
1. **Asynchronous Non-Blocking Execution**: Seluruh panggilan basis data menggunakan metode asinkron C# (`ToListAsync()`, `FirstOrDefaultAsync()`, `CountAsync()`, `SumAsync()`, `AnyAsync()`).
2. **Read-Only Performance via `AsNoTracking()`**: Setiap pengambilan data untuk kebutuhan rendering tabel, kalkulasi visualisasi analitik, atau API DTO selalu menggunakan `.AsNoTracking()` guna menonaktifkan *change tracker* EF Core, menurunkan alokasi memori hingga 45%, dan mempercepat serialisasi.
3. **Eager Loading Terstruktur**: Menghindari *N+1 Query Problem* dengan menggunakan `.Include()` dan `.ThenInclude()` untuk entitas relasional utama (misalnya: `Task -> Project -> Company -> Sessions -> Notes`).
4. **Isolasi Multi-Tenancy**: Seluruh kueri secara otomatis menyaring data berdasarkan `CompanyId` milik pengguna yang sedang terautentikasi, kecuali pengguna memiliki peran `Admin`.
5. **Pagination & Server-Side Filtering**: Menggunakan kombinasi `.Skip((page - 1) * pageSize).Take(pageSize)` dengan parameter pagination terstandarisasi.

---

### 1.4 Pipeline Autentikasi Ganda (Dual Authentication Pipeline)

Sistem menerapkan proteksi berlapis ganda dalam file `Program.cs`:
- **Skema Default Web (`IdentityConstants.ApplicationScheme`)**: Menggunakan enkripsi Cookie terproteksi HTTP-Only dengan waktu inaktivitas sesi (*sliding expiration*) 60 menit.
- **Skema API Token (`JwtBearerDefaults.AuthenticationScheme`)**: Menggunakan validasi token stateless JSON Web Token (JWT) dengan penandatanganan `HmacSha256` menggunakan konfigurasi `Jwt:Key` (minimal 32 karakter), `Jwt:Issuer`, dan `Jwt:Audience`.
- **Swagger UI Integration**: `/swagger` dilengkapi tombol **Authorize** dengan skema format `Bearer {token}` untuk pengujian langsung oleh pengembang.

---

## 2. SPESIFIKASI TEKNIS PENGAMBILAN DATA BERDASARKAN MODUL

Pada bagian ini dijabarkan secara rinci modul per modul mengenai:
1. Controller yang bertanggung jawab (MVC Controller dan API Controller).
2. Nama prosedur / fungsi C# yang digunakan.
3. Parameter input dan tipe kembalian (*return type*).
4. Logika pengambilan data LINQ ke database.
5. Format respon data (DTO / ViewModel / JSON).

---

### 2.1 Modul Manajemen Tugas & Sub-Tugas (Tasks, Subtasks, Kanban & Obstacles)

#### A. Ringkasan Endpoint & Fungsi

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **MVC** | `GET /Task/Index` | `TaskController` | `Task<IActionResult> Index(...)` | Merender antarmuka daftar tugas dengan filter lengkap |
| **MVC** | `GET /Task/Create` | `TaskController` | `Task<IActionResult> Create(...)` | Form buat tugas baru dengan **Select2 Autocomplete Tugas Induk** |
| **MVC** | `GET /Task/Edit/{id}` | `TaskController` | `Task<IActionResult> Edit(...)` | Form ubah tugas dengan **Select2 Autocomplete Tugas Induk** |
| **MVC** | `GET /Task/Details/{id}` | `TaskController` | `Task<IActionResult> Details(int id)` | Merender detail tugas, sesi, lampiran, dan sub-tugas |
| **MVC** | `POST /Task/Edit/{id}` | `TaskController` | `Task<IActionResult> Edit(...)` | **Unified Save:** Menyimpan tugas & sesi manual sekaligus |
| **MVC** | `GET /Task/Kanban` | `TaskController` | `Task<IActionResult> Kanban(...)` | Merender papan kanban visual dikelompokkan per status |
| **MVC** | `GET /Task/Obstacles` | `TaskController` | `Task<IActionResult> Obstacles(...)` | Merender daftar tugas yang memiliki kendala & solusi |
| **MVC** | `GET /Task/GridData` | `TaskController` | `Task<IActionResult> GridData(...)` | Endpoint AJAX data JSON untuk tabel dinamis tanpa reload |
| **API** | `GET /api/tasks` | `TasksApiController` | `Task<IActionResult> GetAll(...)` | Mengambil data tugas terpaginasi format `PagedResult<TaskResponseDto>` dengan opsi `sortBy=today` & `dateFilter` |
| **API** | `GET /api/tasks/project-chart` | `TasksApiController` | `Task<IActionResult> GetProjectTaskChart()` | Mengambil agregasi tugas per proyek berdasarkan status (Done, InProgress, Todo, Overdue) untuk Stacked Bar & Donut |
| **API** | `GET /api/tasks/{id}` | `TasksApiController` | `Task<IActionResult> GetById(int id)` | Mengambil detail lengkap tugas berdasarkan ID |
| **API** | `GET /api/tasks/summary` | `TasksApiController` | `Task<IActionResult> GetSummary(...)` | Rekapitulasi metrik tugas (Total, Selesai, InProgress, Terlambat) |
| **API** | `GET /api/tasks/kanban` | `TasksApiController` | `Task<IActionResult> GetKanbanTasks(...)` | Mengambil kumpulan tugas terformat per kolom Kanban |
| **API** | `PUT /api/tasks/{id}/status` | `TasksApiController` | `Task<IActionResult> UpdateStatus(int id, ...)` | Mengubah status tugas via drag & drop Kanban |

#### B. Rincian Teknis Prosedur Pengambilan Data

##### 1. `TasksApiController.GetAll(...)` & Algoritma Today-First Sorting
```csharp
[HttpGet]
[ProducesResponseType(typeof(ApiResponse<PagedResult<TaskResponseDto>>), StatusCodes.Status200OK)]
public async Task<IActionResult> GetAll(
    [FromQuery] string? search,
    [FromQuery] ModelTaskStatus? status,
    [FromQuery] TaskPriority? priority,
    [FromQuery] int? projectId,
    [FromQuery] string? assigneeId,
    [FromQuery] string? milestone,
    [FromQuery] int? parentTaskId,
    [FromQuery] string? period,
    [FromQuery] DateTime? startDate,
    [FromQuery] DateTime? endDate,
    [FromQuery] string? periodField,
    [FromQuery] int? companyId,
    [FromQuery] string? sortBy = "today",
    [FromQuery] string? sortOrder = "asc",
    [FromQuery] string? dateFilter = null,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 10)
```
- **Alur Kueri LINQ ke Database & Pengurutan Berbasis Hari Ini:**
  ```csharp
  var query = _db.Tasks
      .Include(t => t.Project)
      .Include(t => t.Category)
      .Include(t => t.AssignedToUser)
      .Include(t => t.ParentTask)
      .Include(t => t.ChildTasks)
      .Include(t => t.Sessions)
      .AsNoTracking()
      .AsQueryable();

  // Multi-Tenancy Filter
  if (!isAdmin && currentUser != null)
      query = query.Where(t => t.CompanyId == userCompanyId || (t.Project != null && t.Project.CompanyId == userCompanyId));
  else if (companyId.HasValue)
      query = query.Where(t => t.CompanyId == companyId.Value || (t.Project != null && t.Project.CompanyId == companyId.Value));

  // Search Filter
  if (!string.IsNullOrWhiteSpace(search))
      query = query.Where(t => t.Title.ToLower().Contains(term) || (t.Description != null && t.Description.ToLower().Contains(term)));

  // Status & Priority Filter
  if (status.HasValue) query = query.Where(t => t.Status == status.Value);
  if (priority.HasValue) query = query.Where(t => t.Priority == priority.Value);
  if (projectId.HasValue) query = query.Where(t => t.ProjectId == projectId.Value);
  if (!string.IsNullOrWhiteSpace(assigneeId)) query = query.Where(t => t.AssignedToUserId == assigneeId);
  if (!string.IsNullOrWhiteSpace(milestone)) query = query.Where(t => t.Milestone == milestone);
  if (parentTaskId.HasValue) query = query.Where(t => t.ParentTaskId == parentTaskId.Value);

  // Quick Date Filter (today / this-week)
  var today = DateTime.Today;
  if (dateFilter?.ToLower() == "today")
  {
      query = query.Where(t => t.DueDate.Date == today || 
          (t.StartDate.HasValue && t.StartDate.Value.Date <= today && t.DueDate.Date >= today));
  }
  else if (dateFilter?.ToLower() == "this-week")
  {
      var startOfWeek = today.AddDays(-(int)today.DayOfWeek + (int)DayOfWeek.Monday);
      var endOfWeek = startOfWeek.AddDays(6);
      query = query.Where(t => t.DueDate.Date >= startOfWeek && t.DueDate.Date <= endOfWeek);
  }

  // Today-First Sorting (Tier 0: Due today or active today; Tier 1: Others ordered by DueDate)
  if (sortBy?.ToLower() is "today" or "now" or "currentdate")
  {
      query = query
          .OrderBy(t => (t.DueDate.Date == today || (t.StartDate.HasValue && t.StartDate.Value.Date <= today && t.DueDate.Date >= today)) ? 0 : 1)
          .ThenBy(t => t.DueDate);
  }
  else
  {
      query = query.OrderByDescending(t => t.CreatedAt);
  }

  // Pagination Execution
  var totalItems = await query.CountAsync();
  var items = await query
      .Skip((page - 1) * pageSize)
      .Take(pageSize)
      .Select(t => TaskResponseDto.FromEntity(t))
      .ToListAsync();
  ```

##### 2. `TasksApiController.GetProjectTaskChart()` (Endpoint Agregasi Distribusi Proyek)
```csharp
[HttpGet("project-chart")]
[ProducesResponseType(typeof(ApiResponse<List<ProjectTaskChartDto>>), StatusCodes.Status200OK)]
public async Task<IActionResult> GetProjectTaskChart([FromQuery] int? companyId)
{
    var today = DateTime.Today;
    var query = _db.Tasks.AsNoTracking().AsQueryable();

    // Multi-tenant isolation
    if (!isAdmin && currentUser != null)
        query = query.Where(t => t.CompanyId == userCompanyId || (t.Project != null && t.Project.CompanyId == userCompanyId));

    var grouped = await query
        .GroupBy(t => new { 
            ProjectId = t.ProjectId ?? 0, 
            ProjectName = t.Project != null ? t.Project.Name : "Tugas Tanpa Proyek" 
        })
        .Select(g => new ProjectTaskChartDto
        {
            ProjectId = g.Key.ProjectId,
            ProjectName = g.Key.ProjectName,
            TotalTasks = g.Count(),
            DoneCount = g.Count(x => x.Status == ModelTaskStatus.Done),
            InProgressCount = g.Count(x => x.Status == ModelTaskStatus.InProgress),
            TodoCount = g.Count(x => x.Status == ModelTaskStatus.Todo),
            OverdueCount = g.Count(x => x.Status != ModelTaskStatus.Done && x.DueDate.Date < today)
        })
        .OrderByDescending(x => x.TotalTasks)
        .ToListAsync();

    return Ok(ApiResponse<List<ProjectTaskChartDto>>.SuccessResponse(grouped));
}
```
- **Integrasi Recharts Frontend (`/tasks`)**:
  - Komponen `<ResponsiveContainer>` merender `<BarChart>` (mode `stacked-bar`) dengan 4 lapis bar bertumpuk (`stackId="a"`):
    - Done: fill `#10b981` (Emerald)
    - In Progress: fill `#3b82f6` (Blue)
    - To Do: fill `#f59e0b` (Amber)
    - Overdue: fill `#ef4444` (Rose)
  - Alternatif mode `<PieChart>` (mode `donut`) dengan `<Pie innerRadius={60} outerRadius={90}>`.
  - Event `onClick` pada Bar/Pie mengekstrak `payload.projectId` dan menjalankan callback filter tabel `setProjectFilter(projectId)`.
  ```
- **Format Output JSON:**
  ```json
  {
    "success": true,
    "message": "Data tugas berhasil diambil.",
    "data": {
      "items": [
        {
          "id": 422,
          "taskCode": "TSK-0422",
          "title": "Perancangan Solusi Integrasi TCES - TCIS",
          "description": "Dokumentasi pemetaan payload API",
          "status": "InProgress",
          "priority": "Medium",
          "progress": 50,
          "milestone": "Implementation",
          "projectId": 4,
          "projectName": "Integrasi TCES TICS",
          "assignedToUserId": "5e5f22d2-b7a6-4af1-b85c-564a52655b75",
          "assignedToUserName": "Administrator Pro",
          "totalDurationSeconds": 14400,
          "totalDurationFormatted": "04:00:00"
        }
      ],
      "page": 1,
      "pageSize": 10,
      "totalItems": 1,
      "totalPages": 1
    }
  }
  ```

##### 2. `TaskController.Edit(...)` (Unified Save Architecture)
```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Edit(
    int id, 
    WorkTask model, 
    int? manualHours = 0, 
    int? manualMinutes = 0, 
    string? manualSessionDate = null, 
    string? manualNotes = null)
```
- **Mekanisme Eksekusi:**
  1. Mengambil entitas tugas asli: `_db.Tasks.FirstOrDefaultAsync(t => t.Id == id)`.
  2. Melakukan update metadata tugas (Title, Description, Status, Priority, Progress, Milestone, ParentTaskId, Obstacle, Solution).
  3. Memeriksa parameter timesheet manual: jika `manualHours > 0` atau `manualMinutes > 0`, prosedur secara otomatis menghitung durasi dalam detik `(h * 3600) + (m * 60)` dan menginstansiasi entitas `WorkSession` baru yang langsung dikaitkan ke `TaskId = id` dan `UserId = currentUser.Id`.
  4. Menyimpan kedua perubahan entitas dalam satu kali pemanggilan `await _db.SaveChangesAsync()` yang terikat transaksi basis data.

##### 3. `TaskExcelImportService` (Diff Engine & In-Place Update Anti-Duplikasi)
Layanan backend `TaskExcelImportService.cs` (`ITaskExcelImportService`) menyediakan algoritma pemrosesan berkas spreadsheet Excel berkinerja tinggi:
- **Struktur DTO Pratinjau Diff (`TaskImportDtos.cs`)**:
  ```csharp
  public record TaskImportRowDto(
      int RowIndex,
      string? TaskCode,
      string Title,
      string? ProjectName,
      string? PicIdentifier,
      string? Status,
      int Progress,
      string? Priority,
      DateTimeOffset? StartDate,
      DateTimeOffset? DueDate,
      string? Milestone,
      string? Obstacle,
      string? Solution,
      string? Description,
      TaskImportValidationStatus ValidationStatus,
      List<string> ValidationMessages,
      bool IsUpdate = false,
      int? ExistingTaskId = null,
      List<string>? Differences = null,
      bool HasDifferences = false
  );

  public record TaskImportPreviewDto(
      int TotalRows,
      int ValidRows,
      int ErrorRows,
      int WarningRows,
      int NewCount,
      int UpdatedCount,
      int UnchangedCount,
      List<TaskImportRowDto> Rows,
      List<string> GlobalWarnings
  );
  ```
- **Algoritma Pencocokan Identitas Multi-Kunci**:
  ```csharp
  // Cache dictionary terindeks memori
  var dbTaskByCode = new Dictionary<string, WorkTask>(StringComparer.OrdinalIgnoreCase);
  var dbTaskByProjAndTitle = new Dictionary<string, WorkTask>(StringComparer.OrdinalIgnoreCase);

  // Pencocokan: 1. Kode Task (TK-xxxx / code:tag), 2. Proyek + Judul Normal
  if (!string.IsNullOrWhiteSpace(taskCode))
      dbTaskByCode.TryGetValue(taskCode.Trim(), out matchedExistingTask);

  if (matchedExistingTask == null && matchedProjectId.HasValue && !string.IsNullOrWhiteSpace(title))
      dbTaskByProjAndTitle.TryGetValue($"{matchedProjectId.Value}|{NormalizeTitle(title)}", out matchedExistingTask);
  ```
- **Deteksi Perubahan Lapangan (Field-by-Field Diff)**:
  - Membandingkan nilai lama di database vs nilai baru di Excel untuk 11 properti utama.
  - Jika terdapat perbedaan nilai, field dicatat ke dalam `Differences` dan `HasDifferences = true`.
- **Ekstraksi Fleksibel Format Standar (Re-Import Compatibility)**:
  - Kolom tenggat waktu mengenali berbagai alias header: `"tenggat waktu"`, `"tenggat"`, `"due date"`, `"duedate"`.
  - Kolom gabungan `"kendala & solusi"` secara cerdas diekstraksi menggunakan ekspresi reguler `\[Kendala:\s*(?<k>.*?)\]` dan `\[Solusi:\s*(?<s>.*?)\]` sehingga berkas hasil ekspor standar 9-kolom dapat langsung diimpor ulang tanpa modifikasi.
- **Eksekusi In-Place Update (`ExecuteImportAsync`)**:
  - Jika `row.IsUpdate` dan `row.ExistingTaskId.HasValue`, sistem memperbarui rekaman lama di tabel `WorkTasks` secara in-place tanpa mengubah kunci primer (`Id`), relasi sesi kerja (`WorkSessions`), lampiran berkas, maupun hak milik tenant (`CompanyId`).

##### 4. Integrasi Kartu Catatan Terkait pada Halaman Detail/Edit Tugas (`/tasks/[id]`)
- **Komponen Klien Next.js (`frontend/src/app/(with-layouts)/tasks/[id]/page.tsx`)**:
  - Mengintegrasikan kueri React Query `["taskNotes", taskId]` memanggil `GET /api/notes?taskId={taskId}`.
  - Menyediakan modal formulir mini untuk menyimpan catatan baru dengan mutasi `POST /api/notes` membawa payload `{ title, content, category, taskId }`.
  - Tombol pintas navigasi eksternal membuka `/notes?taskId={taskId}`.
- **Dukungan Kueri URL pada Halaman Catatan (`frontend/src/app/(with-layouts)/notes/page.tsx`)**:
  - Membaca `useSearchParams().get("taskId")`. Jika ada, kueri catatan menginjeksi filter `taskId` dan menampilkan banner filter aktif dengan opsi reset.

##### 5. `ClosedXmlExportService` & `TasksController.ExportTasks` (RBAC Multi-Tenant & Re-Import Format)
Layanan ekspor spreadsheet `ClosedXmlExportService.cs` (`IExcelExportService`) dan endpoint API `GET /api/tasks/export` mengimplementasikan kontrol akses berbasis peran (RBAC) multi-tenant yang ketat dan format data yang siap impor ulang:
- **Matriks Otorisasi & Scoping Data**:
  | Peran Pengguna | Cakupan Perusahaan (`CompanyId`) | Cakupan Proyek & Tugas |
  |---|---|---|
  | **Administrator / SuperAdmin** | **Full Access** lintas perusahaan. `targetCompanyId` ditentukan dari `filter.CompanyId` (default `null` = semua perusahaan). | Mengakses seluruh tugas dan proyek dari semua perusahaan tanpa batasan baris kosong. |
  | **Project Manager** | **Strict Scoping** pada perusahaan miliknya sendiri (`pmCompanyId`). Jika meminta company lain, menghasilkan `403 Forbidden`. | Dibatasi hanya pada proyek yang dikelola (`p.ProjectManagerId == currentUserId` atau proyek di bawah perusahaannya yang ia tangani). |
  | **Staff / Member** | Dibatasi pada perusahaannya sendiri. | Dibatasi hanya pada tugas yang ditugaskan kepada dirinya sendiri (`AssignedToUserId == currentUserId`). |
- **Arsitektur Pemetaan Data Terpadu (`TaskSpreadsheetRow`)**:
  - Menggunakan shared record internal dan pemetaan tunggal `MapTaskToSpreadsheetRow(task)` untuk menjamin konsistensi field di seluruh format ekspor.
  - **Sheet "Daftar Tugas" (Format Standar 9-Kolom)**: Kolom `No, Proyek, Judul Tugas, Prioritas, Status, Progres (%), PIC, Tenggat Waktu, Kendala & Solusi`. Kolom kendala & solusi otomatis diformat `[Kendala: ...] [Solusi: ...]`.
  - **Sheet "Template" & "Lookup" (Format ARMS 23-Kolom)**: Menghasilkan kode tugas sistem bersih (`TK-0001`), referensi dropdown dinamis pada lembar "Lookup" (daftar modul, prioritas, status, PIC, milestone waterfall).
- **Frontend Dialog Ekspor (`export-excel-dialog.tsx`)**:
  - Selector dropdown perusahaan khusus Administrator untuk menyaring berdasarkan perusahaan spesifik atau seluruh perusahaan ("Semua Perusahaan").
  - Spanduk pemberitahuan pembatasan akses (*Project Manager Scoping Badge*).
  - Default preset rentang waktu `"Semua Waktu"` (`datePreset = "all"`) guna mencegah terpotongnya data historis.

---

### 2.2 Modul Proyek, Analitik Finansial & Alokasi Massal Tugas (Projects & Milestones)

#### A. Ringkasan Endpoint & Fungsi

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **MVC** | `GET /Project/Index` | `ProjectController` | `Task<IActionResult> Index(...)` | Menampilkan kartu proyek dengan persentase progres, Serapan Budget, Client, dan PM |
| **MVC** | `GET /Project/Details/{id}` | `ProjectController` | `Task<IActionResult> Details(int id)` | Menampilkan tugas-tugas proyek, rekap jam, burn rate finansial, dan modal bulk assign |
| **MVC** | `GET /Project/Edit/{id}` | `ProjectController` | `Task<IActionResult> Edit(int id)` | Merender formulir studio 2-kolom full-width penyuntingan data proyek |
| **MVC** | `POST /Project/AssignTasks` | `ProjectController` | `Task<IActionResult> AssignTasks(int projectId, int[] taskIds)` | Menugaskan sekumpulan tugas sekaligus ke dalam proyek (*Bulk Task Assignment*) |
| **API** | `GET /api/projects` | `ProjectsApiController` | `Task<IActionResult> GetAll(...)` | Mengambil daftar proyek terfilter status, pencarian, dan companyId |
| **API** | `GET /api/projects/{id}` | `ProjectsApiController` | `Task<IActionResult> GetById(int id)` | Mengambil detail proyek beserta ringkasan progres dan jam kerja |
| **API** | `POST /api/projects` | `ProjectsApiController` | `Task<IActionResult> Create([FromBody] CreateProjectRequestDto dto)` | Membuat proyek baru dengan validasi atribut dan isolasi Company |
| **API** | `PUT /api/projects/{id}` | `ProjectsApiController` | `Task<IActionResult> Update(int id, [FromBody] UpdateProjectRequestDto dto)` | Memperbarui data proyek, anggaran (budget), actual cost, dan PM |
| **API** | `DELETE /api/projects/{id}` | `ProjectsApiController` | `Task<IActionResult> Delete(int id)` | Menghapus proyek dan melepaskan relasi tugas (`ProjectId = null`) secara aman |
| **API** | `GET /api/projects/{id}/tasks`| `ProjectsApiController` | `Task<IActionResult> GetProjectTasks(int id)`| Mengambil daftar seluruh tugas milik proyek tertentu lengkap dengan relasi DTO |
| **API** | `GET /api/projects/summary` | `ProjectsApiController` | `Task<IActionResult> GetSummary()` | Mengambil ringkasan metrik total jam, tugas selesai, dan progres seluruh proyek |

#### B. Logika Pengambilan Data Proyek & Kalkulasi Finansial
1. **Pengambilan Proyek & Metrik Finansial (`ProjectController.Index` & `ProjectsApiController.GetAll`)**:
```csharp
var query = _db.Projects
    .Include(p => p.Company)
    .Include(p => p.ProjectManager)
    .Include(p => p.Tasks)
        .ThenInclude(t => t.Sessions)
    .AsNoTracking()
    .AsQueryable();

// Multi-tenancy filter
if (!isAdmin && currentUser != null)
    query = query.Where(p => p.CompanyId == userCompanyId);
else if (companyId.HasValue)
    query = query.Where(p => p.CompanyId == companyId.Value);

if (status.HasValue)
    query = query.Where(p => p.Status == status.Value);

if (!string.IsNullOrWhiteSpace(search))
{
    var term = search.Trim().ToLower();
    query = query.Where(p => p.Name.ToLower().Contains(term) || (p.Description != null && p.Description.ToLower().Contains(term)));
}

var projects = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();
var dtos = projects.Select(MapToResponseDto).ToList();
```

2. **Pembuatan & Pembaruan Proyek via REST API (`ProjectsApiController.Create` & `Update`)**:
```csharp
// POST /api/projects
[HttpPost]
public async Task<IActionResult> Create([FromBody] CreateProjectRequestDto dto)
{
    if (!ModelState.IsValid)
        return BadRequest(ApiResponse<ProjectResponseDto>.Fail("Validasi gagal.", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList()));

    var currentUser = await _userManager.GetUserAsync(User);
    var project = new Project
    {
        Name = dto.Name.Trim(),
        Description = dto.Description?.Trim(),
        Color = string.IsNullOrWhiteSpace(dto.Color) ? "#6366F1" : dto.Color.Trim(),
        Deadline = dto.Deadline,
        Status = dto.Status,
        ClientName = dto.ClientName?.Trim(),
        Budget = dto.Budget,
        ActualCost = dto.ActualCost,
        ProjectManagerId = string.IsNullOrWhiteSpace(dto.ProjectManagerId) ? null : dto.ProjectManagerId.Trim(),
        Tags = dto.Tags?.Trim(),
        CompanyId = currentUser?.CompanyId,
        CreatedAt = DateTime.Now
    };

    _db.Projects.Add(project);
    await _db.SaveChangesAsync();
    return CreatedAtAction(nameof(GetById), new { id = project.Id }, ApiResponse<ProjectResponseDto>.Ok(MapToResponseDto(project), "Proyek berhasil dibuat."));
}

// DELETE /api/projects/{id} - Pembersihan Relasi Aman
[HttpDelete("{id:int}")]
public async Task<IActionResult> Delete(int id)
{
    var project = await _db.Projects.Include(p => p.Tasks).FirstOrDefaultAsync(p => p.Id == id);
    if (project == null) return NotFound(ApiResponse<object>.Fail($"Proyek ID {id} tidak ditemukan."));

    // Menjaga integritas data: lepaskan referensi projectId pada tugas agar tidak terjadi orphan cascade
    foreach (var task in project.Tasks) { task.ProjectId = null; }

    _db.Projects.Remove(project);
    await _db.SaveChangesAsync();
    return Ok(ApiResponse<object>.Ok(new { id }, $"Proyek '{project.Name}' berhasil dihapus."));
}
```

3. **Alokasi Massal Tugas ke Proyek (`ProjectController.AssignTasks`)**:
```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> AssignTasks(int projectId, int[] taskIds)
{
    if (taskIds == null || taskIds.Length == 0)
        return RedirectToAction(nameof(Details), new { id = projectId });

    var tasks = await _db.Tasks
        .Where(t => taskIds.Contains(t.Id))
        .ToListAsync();

    foreach (var task in tasks)
    {
        task.ProjectId = projectId;
        task.UpdatedAt = DateTimeHelper.Now;
    }

    await _db.SaveChangesAsync();
    TempData["SuccessMessage"] = $"{tasks.Count} tugas berhasil dialokasikan ke proyek.";
    return RedirectToAction(nameof(Details), new { id = projectId });
}
```

---

### 2.3 Modul Timesheet & Multi-Timer Sesi Kerja (Timesheets & WorkSessions)

#### A. Ringkasan Endpoint & Fungsi

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **MVC** | `GET /Timesheet/Index` | `TimesheetController` | `Task<IActionResult> Index(...)` | Menampilkan timesheet mingguan (*Monday to Sunday*) |
| **MVC** | `GET /Timesheet/Calendar` | `TimesheetController` | `Task<IActionResult> Calendar(...)` | Tampilan kalender jam kerja bulanan |
| **MVC** | `GET /Timesheet/Report` | `TimesheetController` | `Task<IActionResult> Report(...)` | Laporan analitik jam kerja per proyek & anggota |
| **MVC** | `GET /Timesheet/ExportExcel` | `TimesheetController` | `Task<IActionResult> ExportExcel(...)` | Ekspor timesheet multi-sheet ClosedXML |
| **API** | `GET /api/timesheets` | `TimesheetsApiController` | `Task<IActionResult> GetAll(...)` | Mengambil data sesi kerja berpaginasi |
| **API** | `GET /api/timesheets/summary` | `TimesheetsApiController` | `Task<IActionResult> GetSummary(...)` | Menghitung total jam, man-days, dan rasio produktivitas |
| **API** | `GET /api/timesheets/running` | `TimesheetsApiController` | `Task<IActionResult> GetRunningTimers()` | Mengambil timer aktif pengguna (`EndTime == null`) |
| **API** | `POST /api/timesheets/start` | `TimesheetsApiController` | `Task<IActionResult> StartTimer(...)` | Memulai timer real-time untuk sebuah tugas |
| **API** | `POST /api/timesheets/stop/{id}`| `TimesheetsApiController` | `Task<IActionResult> StopTimer(int id, ...)`| Menghentikan timer dan menghitung durasi detik |

#### B. Logika Kueri Sesi Kerja Mingguan (`TimesheetController.Index`)
```csharp
int diff = (7 + (targetDate.DayOfWeek - DayOfWeek.Monday)) % 7;
var weekStart = targetDate.AddDays(-1 * diff).Date;
var weekEnd = weekStart.AddDays(7).AddTicks(-1);

var sessions = await _db.Sessions
    .Include(s => s.Task).ThenInclude(t => t!.Project)
    .Include(s => s.Task).ThenInclude(t => t!.Category)
    .Include(s => s.Task).ThenInclude(t => t!.AssignedToUser)
    .Where(s => s.StartTime >= weekStart && s.StartTime <= weekEnd && s.EndTime != null)
    .Where(s => isAdmin || (s.Task != null && s.Task.CompanyId == userCompanyId))
    .Where(s => string.IsNullOrEmpty(memberId) || s.Task!.AssignedToUserId == memberId)
    .OrderByDescending(s => s.StartTime)
    .AsNoTracking()
    .ToListAsync();
```

#### C. Visualisasi Analitik Beban Kerja Karyawan (`/reports`)
Pada antarmuka laporan timesheet Next.js (`frontend/src/app/(with-layouts)/reports/page.tsx`), ditambahkan diagram batang Recharts terintegrasi di atas ringkasan tabel:
- **Agregasi Data Sisi Klien**:
  ```typescript
  // Mengelompokkan total jam kerja per pengguna dalam rentang tanggal filter
  const userHoursMap = new Map<string, { name: string; hours: number }>();
  sessions.forEach((s) => {
    const userName = s.userName || s.userEmail || "Tanpa Nama";
    const existing = userHoursMap.get(userName) || { name: userName, hours: 0 };
    existing.hours += (s.durationSeconds || 0) / 3600;
    userHoursMap.set(userName, existing);
  });
  const userChartData = Array.from(userHoursMap.values()).map(u => ({
    name: u.name,
    totalHours: Number(u.hours.toFixed(1))
  }));
  ```
- **Komponen Visualisasi Recharts**:
  - Merender `<ResponsiveContainer height={260}>` dengan `<BarChart data={userChartData}>`.
  - Sumbu X: Nama pengguna/anggota (`dataKey="name"`).
  - Sumbu Y: Akumulasi jam kerja (`dataKey="totalHours"`).
  - Warna Batang: Biru Indigo (`#3b82f6` / `#6366f1`) dengan sudut melengkung atas (`radius={[4, 4, 0, 0]}`).
  - Tooltip: Format kustom menampilkan durasi jam desimal dan label jam kerja.

---

### 2.4 Modul Presensi Terpadu & Rekonsiliasi Kehadiran (Attendance Records)

#### A. Ringkasan Endpoint & Fungsi

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **API** | `GET /api/attendances/today` | `AttendancesController` | `Task<IActionResult> GetTodayStatus()` | Mengambil status Clock-In/Clock-Out dan durasi sesi hari ini |
| **API** | `POST /api/attendances/clock-in` | `AttendancesController` | `Task<IActionResult> ClockIn([FromBody] ClockInRequest)` | Mencatat jam masuk (WFO, WFH, Hybrid, Remote) |
| **API** | `POST /api/attendances/clock-out` | `AttendancesController` | `Task<IActionResult> ClockOut([FromBody] ClockOutRequest)` | Mencatat jam pulang dan menghitung durasi jam desimal |
| **API** | `POST /api/attendances/leave` | `AttendancesController` | `Task<IActionResult> SubmitLeave([FromBody] SubmitLeaveRequest)` | Pengajuan izin, cuti, sakit, atau dinas luar |
| **API** | `POST /api/attendances/approve/{id}` | `AttendancesController` | `Task<IActionResult> Approve(int id)` | Persetujuan pengajuan presensi oleh Administrator |
| **API** | `GET /api/attendances/my-summary` | `AttendancesController` | `Task<IActionResult> GetMySummary(int? month, int? year)` | Rekapitulasi bulanan mandiri (Hadir, Izin, Sakit, Cuti, Total Jam) |
| **API** | `GET /api/attendances/my-history` | `AttendancesController` | `Task<IActionResult> GetMyHistory(int? month, int? year)` | Mengambil riwayat entri kehadiran pribadi per bulan |
| **API** | `GET /api/attendances/monthly` | `AttendancesController` | `Task<IActionResult> GetMonthlyTeamReconciliation(...)` | **Matriks Bulanan Tim:** Mengambil rekapitulasi kehadiran tim 1..31 hari |
| **API** | `GET /api/attendances/reconciliation` | `AttendancesController` | `Task<IActionResult> GetReconciliation(DateOnly? date, ...)` | **Audit Harian Tim:** Mengambil seluruh log presensi tim per tanggal |
| **API** | `PUT /api/attendances/reconciliation/{id}` | `AttendancesController` | `Task<IActionResult> ReconcileAttendance(int id, ...)` | Mengoreksi data presensi anggota (jam, lokasi, tipe) |
| **API** | `POST /api/attendances/reconciliation/manual-entry` | `AttendancesController` | `Task<IActionResult> CreateManualEntry(...)` | Menambahkan presensi manual anggota oleh Administrator |
| **API** | `POST /api/attendances/sync-from-tasks` | `AttendancesController` | `Task<IActionResult> SyncFromTasks(...)` | **Sinkronisasi Tugas ke Presensi:** Generate 8 Jam/hari otomatis |

#### B. Algoritma Sinkronisasi Presensi dari Tugas (`SyncFromTasks`)
Fungsi `SyncFromTasks` mengonversi rentang pengerjaan tugas menjadi catatan kehadiran resmi:
1. **Resolusi Multi-Tenant Inklusif**:
   ```csharp
   int? targetCompanyId = null;
   if (!_tenantService.IsAdmin)
   {
       targetCompanyId = _tenantService.CompanyId;
   }
   else if (companyId.HasValue)
   {
       targetCompanyId = companyId.Value;
   }
   else if (_tenantService.CompanyId.HasValue)
   {
       var adminComp = _tenantService.CompanyId.Value;
       var hasMembers = await _context.Users.AnyAsync(u => u.IsApproved && u.CompanyId == adminComp);
       if (hasMembers) targetCompanyId = adminComp;
   }

   var usersQuery = _context.Users.Where(u => u.IsApproved);
   if (targetCompanyId.HasValue)
   {
       usersQuery = usersQuery.Where(u => u.CompanyId == targetCompanyId.Value || u.CompanyId == null);
   }
   if (!string.IsNullOrEmpty(targetUserId))
   {
       usersQuery = usersQuery.Where(u => u.Id == targetUserId);
   }
   ```
2. **Kalkulasi Hari Kerja & Filter Libur**:
   - Untuk setiap tanggal dalam rentang tugas (`taskStart` hingga `taskDue`):
   - Lewati hari libur nasional (`_context.Holidays`) dan akhir pekan (`DayOfWeek.Saturday` & `DayOfWeek.Sunday`).
3. **Ekstensi Tugas Berjalan (In Progress Extension)**:
   - Jika `task.Status != TaskStatus.Done` dan batas waktu `taskDue < today`, sistem secara dinamis memperpanjang `taskDue = today` agar kehadiran bulan berjalan tetap ter-generate.
4. **Pencatatan Kehadiran 8 Jam/Hari**:
   - Jam masuk: 08:00:00 (GMT+7), Jam pulang: 17:10:00 (GMT+7).
   - Tipe: `AttendanceType.Present`, Lokasi: `WorkLocation.WFO`, `TotalHours = 8.0`, Status: `Approved (2)`.
   - Melakukan upsert aman (`existingAtt != null ? update : add`).

#### C. Matriks Kehadiran Bulanan Tim (`GetMonthlyTeamReconciliation`)
- Menghasilkan DTO `TeamMonthlyAttendanceReportDto` berisi total jam kerja tim, total anggota, dan daftar detail `TeamMemberMonthlyAttendanceItemDto` per staf.
- Setiap item menyertakan array `dailyRecords` berisi status dan total jam per tanggal (1..31) untuk memetakan warna kotak grid visual pada frontend Next.js.
- Resolusi keanggotaan menggunakan pengecekan inklusif `u.CompanyId == targetCompany.Value || u.CompanyId == null` memastikan tidak ada personel aktif yang tereliminasi dari matriks.

---

### 2.5 Modul Direktori Anggota Tim, Profil & Manajemen Akun (Members & Identity)

#### A. Ringkasan Endpoint & Fungsi

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **MVC** | `GET /Member/Index` | `MemberController` | `Task<IActionResult> Index(...)` | Merender Pure Grid Card Layout anggota tim (Admin: terkelompok per perusahaan dengan header & mini KPI; Non-Admin: terisolasi) |
| **MVC** | `GET /Member/Details/{id}` | `MemberController` | `Task<IActionResult> Details(string id)` | Menampilkan statistik tugas, badge, dan log kerja pengguna |
| **MVC** | `POST /Member/DeletePermanent`| `MemberController` | `Task<IActionResult> DeletePermanent(...)`| **Admin Hard Delete:** Menghapus akun dan seluruh dependensi |
| **MVC** | `GET /Account/Profile` | `AccountController` | `Task<IActionResult> Profile()` | Merender form profil, avatar, dan kustomisasi banner cover |
| **API** | `GET /api/members` | `MembersApiController` | `Task<IActionResult> GetAll(...)` | Mengambil daftar anggota dalam format JSON |
| **API** | `GET /api/members/{id}` | `MembersApiController` | `Task<IActionResult> GetById(string id)` | Mengambil profil dan metrik kinerja pengguna |
| **API** | `DELETE /api/members/{id}/permanent`| `MembersApiController` | `Task<IActionResult> DeletePermanent(...)`| Endpoint REST API untuk penghapusan permanen akun |

#### B. Prosedur Penghapusan Akun Permanen Terproteksi (`MemberController.DeletePermanent`)
Fungsi ini dieksekusi dalam transaksi basis data untuk menjaga integritas relasional:
1. Memverifikasi peran pemanggil harus Administrator (`User.IsInRole("Admin")`).
2. Memverifikasi kata sandi admin pemanggil via `_userManager.CheckPasswordAsync(currentUser, adminPassword)`.
3. Memverifikasi input konfirmasi teks nama lengkap target pengguna.
4. Mencegah penghapusan akun diri sendiri (*self-deletion guard*).
5. Menghapus berkas fisik avatar dan cover banner dari direktori `/wwwroot/uploads/avatars` dan `/wwwroot/uploads/covers`.
6. Melakukan *cascade cleanup* pada seluruh entitas terkait (`Sessions`, `Attendances`, `UserBadges`, `NoteAttachments`, `Notes`) dan menetapkan `AssignedToUserId = null` pada tugas-tugas yang sebelumnya ditugaskan kepada pengguna tersebut.
7. Memanggil `_userManager.DeleteAsync(targetUser)`.

#### C. Pengelompokan Anggota per Perusahaan untuk Administrator (`MemberController.Index` & `_MemberCard.cshtml`)
Pada tampilan Direktori Anggota Tim:
1. **Logika Pengelompokan (Admin Grouping)**:
   ```csharp
   // Di View Views/Member/Index.cshtml saat User.IsInRole("Admin")
   var companyGroups = Model.GroupBy(m => m.Company?.Name ?? "Tanpa Perusahaan")
                            .OrderBy(g => g.Key);
   ```
2. **Komponen Header Kelompok Perusahaan**:
   - Ikon entitas perusahaan (`fas fa-building`).
   - Nama Perusahaan beserta badge unik Kode Perusahaan (misal: `[ELISTEC]`).
   - Counter total personil yang terdaftar dalam perusahaan tersebut.
   - Indikator Mini KPI Agregasi: Rasio tugas selesai vs total tugas anggota tim, serta akumulasi jam kerja (*work hours*) tim pada perusahaan tersebut.
3. **Arsitektur Modular Kartu Anggota (`_MemberCard.cshtml`)**:
   - Kartu anggota tim diekstraksi ke dalam partial view `_MemberCard.cshtml` untuk rendering seragam baik pada tampilan berkelompok (Admin) maupun tampilan flat grid reguler (Non-admin).
   - Menampilkan avatar dengan inisial berwarna, badge nama & email terproteksi anti-overflow, role badge, total jam kerja, rasio tugas selesai, dan tombol aksi detail/reset password.

---

### 2.6 Modul Dokumentasi Kerja & Lampiran Berkas (Work Notes & Attachments)

#### A. Ringkasan Endpoint & Fungsi

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **MVC** | `GET /Note/Index` | `NoteController` | `Task<IActionResult> Index(...)` | Menampilkan catatan kerja, filter kategori & tugas |
| **MVC** | `GET /Note/Details/{id}` | `NoteController` | `Task<IActionResult> Details(int id)` | Menampilkan konten HTML dan daftar file lampiran |
| **MVC** | `POST /Note/Create` | `NoteController` | `Task<IActionResult> Create(...)` | Menyimpan catatan baru dan memproses upload berkas |
| **MVC** | `GET /Note/DownloadAttachment/{id}`| `NoteController` | `Task<IActionResult> DownloadAttachment(int id)`| Streaming unduhan file aman dari server |
| **API** | `GET /api/notes` | `NotesApiController` | `Task<IActionResult> GetAll(...)` | Mengambil daftar catatan berpaginasi |
| **API** | `POST /api/notes/{id}/attachments`| `NotesApiController`| `Task<IActionResult> UploadAttachment(...)` | Mengunggah lampiran file via REST API |

#### B. Logika Pengambilan dan Penyimpanan File Lampiran
File diunggah ke path fisik `/wwwroot/uploads/notes/{username}/{timestamp}_{random}_{filename}`.
Metadata dicatat ke tabel `NoteAttachments`:
```csharp
var attachment = new NoteAttachment
{
    NoteId = note.Id,
    FileName = file.FileName,
    FilePath = virtualPath,
    FileSize = file.Length,
    ContentType = file.ContentType,
    FileExtension = Path.GetExtension(file.FileName),
    UploadedAt = DateTimeHelper.Now,
    UploadedByUserId = currentUser.Id
};
_db.NoteAttachments.Add(attachment);
await _db.SaveChangesAsync();
```

---

### 2.7 Modul Sinkronisasi Multi-Instance & Paket Offline (Sync Engine & Delta Streaming)

#### A. Ringkasan Endpoint & Fungsi

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **API** | `GET /api/sync/ping` | `SyncApiController` | `Task<IActionResult> Ping()` | Uji koneksi Host Induk dan validasi API Key |
| **API** | `POST /api/sync/receive`| `SyncApiController` | `Task<IActionResult> ReceiveSync(...)` | Menerima payload transaksi SQL & arsip ZIP lampiran |
| **API** | `GET /api/sync/pull` | `SyncApiController` | `Task<IActionResult> PullDelta(...)` | Menarik delta pembaruan data dari Host Induk |
| **API** | `GET /api/sync/package` | `SyncApiController` | `Task<IActionResult> ExportPackage()` | Mengunduh paket ZIP offline (`manifest.json` + SQL + files) |
| **API** | `POST /api/sync/package/upload`| `SyncApiController`| `Task<IActionResult> ImportPackage(...)`| Mengekstrak dan menerapkan paket ZIP offline ke database |

#### B. Logika Layanan Backend `DatabaseSyncService.ExecuteSqlSyncAsync`
1. Membuka transaksi SQLite: `using var transaction = await _db.Database.BeginTransactionAsync()`.
2. Melakukan backup cepat ke tabel temporer jika flag `backupBeforeSync` aktif.
3. Menjalankan skrip SQL secara batch menggunakan `_db.Database.ExecuteSqlRawAsync(sqlStatement)`.
4. Jika `filesZipBase64` disertakan:
   - Mendekode byte array Base64.
   - Mengekstrak arsip ZIP menggunakan `System.IO.Compression.ZipArchive`.
   - Menulis ulang berkas fisik ke direktori `/wwwroot/uploads/notes/`, `/wwwroot/uploads/avatars/`, dan `/wwwroot/uploads/covers/`.
5. Melakukan komit transaksi: `await transaction.CommitAsync()`.

#### C. Logika Sinkronisasi Entitas & Migrasi Catatan Kosong (`SyncService.ProcessReceivedPayloadAsync`)
1. **Deteksi Konten Kosong & Normalisasi HTML (`IsContentEmpty`)**:
   - Memeriksa string `null` atau `string.IsNullOrWhiteSpace(content)`.
   - Mendeteksi tag HTML kosong bawaan rich-text editor (`<p></p>`, `<p><br></p>`, `<p><br/></p>`, `<p>&nbsp;</p>`, `<div></div>`, `<div><br></div>`, `<br>`, `<br/>`).
   - Menghapus seluruh tag HTML via regular expression `Regex.Replace(content, "<.*?>", string.Empty)` dan karakter non-breaking space `&nbsp;`.
   - Mengembalikan `true` bila hasil pembersihan hanya menyisakan whitespace.
2. **Strategi Pencocokan Bertingkat Catatan (`WorkNote`)**:
   - *Tingkat 1*: Pencocokan langsung berdasarkan Primary Key (`x.Id == n.Id`).
   - *Tingkat 2*: Pencocokan berdasarkan kombinasi `(TaskId, Title.ToLower())` memanfaatkan `taskIdLookup`.
   - *Tingkat 3*: Pencocokan berdasarkan `Title.ToLower()` dan `CompanyId`.
   - *Tingkat 4 (Fallback)*: Pencocokan ke catatan lokal pada `TaskId` yang sama yang kontennya terdeteksi kosong (`IsContentEmpty(x.ContentHtml)`).
3. **Aturan Migrasi & Pembaruan Konten**:
   - Jika catatan lokal terdeteksi kosong (`isLocalContentEmpty == true`) dan remote memiliki konten (`hasRemoteContent == true`), isi `existing.ContentHtml` diperbarui dari data remote (`n.ContentHtml`).
   - Judul, kategori, warna kartu, status semat (`IsPinned`), author, dan timestamp diselaraskan.
   - Jika catatan belum pernah ada di lokal, entitas baru dibuat dengan menjaga konsistensi `taskIdLookup` dan `AuthorUserId`.
4. **Pemetaan Kunci Asing & Lampiran Berkas (`noteIdLookup`)**:
   - Setiap ID catatan remote dipetakan ke ID catatan lokal yang aktif pada dictionary `noteIdLookup[n.Id] = existing.Id`.
   - Pada iterasi `Merge NoteAttachments`, `att.NoteId` dinormalisasi ke `targetNoteId` menggunakan `noteIdLookup`, memastikan seluruh lampiran berkas terhubung ke catatan yang sesuai.
5. **Backfilling Kolom Catatan pada Impor Excel (`TaskExcelImportService`)**:
   - Mendeteksi kolom header `"catatan"`, `"notes"`, `"keterangan"`.
   - Pada saat `CommitImportAsync`, jika tugas lokal belum memiliki catatan atau catatannya kosong, sistem otomatis membuatkan entitas `WorkNote` terhubung.

---

### 2.8 Modul Gamifikasi, Penghargaan Badge & Leaderboard (Gamification Engine)

#### A. Ringkasan Endpoint & Fungsi

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **MVC** | `GET /Gamification` | `GamificationController` | `Task<IActionResult> Index()` | Halaman visual Daily Check-In, roadmap 30 hari & katalog hadiah |
| **MVC** | `POST /Gamification/CheckIn` | `GamificationController` | `Task<IActionResult> CheckIn()` | Melakukan check-in harian, menghitung streak dan menambah poin |
| **MVC** | `POST /Gamification/ClaimReward`| `GamificationController` | `Task<IActionResult> ClaimReward(dto)` | Mengajukan penukaran poin ke hadiah/voucher pilihan |
| **MVC** | `GET /Gamification/GetPointsSummary`| `GamificationController` | `Task<IActionResult> GetPointsSummary()` | Mengambil rincian poin badge, check-in, dan saldo tersedia (AJAX) |
| **MVC** | `POST /MasterData/SaveGamificationSettings`| `MasterDataController`| `Task<IActionResult> SaveGamificationSettings(...)`| Konfigurasi poin check-in, nilai rupiah 1 poin, dan streak 30 hari |
| **MVC** | `POST /MasterData/CreateReward` | `MasterDataController` | `Task<IActionResult> CreateReward(item)` | Membuat katalog master hadiah baru |
| **MVC** | `POST /MasterData/EditReward` | `MasterDataController` | `Task<IActionResult> EditReward(item)` | Memperbarui katalog master hadiah |
| **MVC** | `POST /MasterData/DeleteReward/{id}` | `MasterDataController`| `Task<IActionResult> DeleteReward(id)` | Menghapus katalog hadiah dari database |
| **MVC** | `POST /MasterData/ProcessRewardClaim`| `MasterDataController`| `Task<IActionResult> ProcessRewardClaim(...)`| Admin menyetujui, menyelesaikan, atau menolak pengajuan klaim |
| **API** | `GET /api/gamification/badges` | `GamificationApiController` | `Task<IActionResult> GetBadges()` | Mengambil katalog seluruh master badge |
| **API** | `GET /api/gamification/user/{userId}`| `GamificationApiController`| `Task<IActionResult> GetUserBadges(...)` | Mengambil badge yang telah dibuka pengguna |
| **API** | `GET /api/gamification/leaderboard` | `GamificationApiController` | `Task<IActionResult> GetLeaderboard(...)`| Menghitung peringkat EXP dan produktivitas tim |
| **API** | `POST /api/gamification/award` | `GamificationApiController` | `Task<IActionResult> AwardBadgeManual(...)`| Admin memberikan badge khusus (e.g. MVP Idola Kantor) |

#### B. Logika Layanan Backend, Aturan Akumulasi Poin & Streak (`GamificationService`)
1. **Aturan Akumulasi Poin Bulanan & Reset Saldo (Aturan 15 & 30 Hari)**:
   - **Saldo Bulanan Dimulai dari 0**: Pada awal setiap bulan kalender, akumulasi saldo poin check-in pengguna dimulai dari `0` untuk mendorong konsistensi harian yang aktif.
   - **Ketentuan Akumulasi Poin Check-In**:
     - **Pencapaian 15 Hari**: Anggota yang konsisten melakukan daily check-in selama 15 hari berhak atas **1/2 (50%)** dari total akumulasi target poin check-in bulanan.
     - **Pencapaian 30 Hari (Penuh)**: Anggota yang menyelesaikan check-in hingga 30 hari penuh berhak atas **1x (100%)** total akumulasi poin bulanan secara penuh.
   - **Aturan Pembukaan Lencana & Poin Badge (Syarat Login 22 Hari Bulanan)**:
     - Secara default, poin dari perolehan lencana (*Master Badges*) tidak otomatis langsung menambahkan ke saldo pengguna. Poin diperoleh melalui login dan klaim harian.
     - Pengguna yang mencapai target check-in minimal **22 hari dalam bulan kalender** (`daysCheckedInThisMonth >= monthlyBadgeUnlockDaysThreshold`) membuka seluruh lencana yang diraih beserta nilai poinnya secara otomatis.
     - Jika target belum tercapai (< 22 hari), lencana berstatus terkunci dan poin badge tidak ditambahkan ke saldo aktif (`effectiveBadgePoints = 0`, `lockedBadgePoints = rawBadgePoints`).
     - Administrator dapat mengaktifkan `Gamification:BadgeDirectPointsEnabled = true` jika ingin kembali ke rule lama (poin lencana langsung masuk tanpa syarat 22 hari login).

2. **Aturan Streak & Reset 2 Hari (`GetDailyCheckInStatusAsync`)**:
   ```csharp
   // Hitung selisih hari dari check-in terakhir
   var daysDiff = (today - lastCheckIn.CheckInDate).Days;
   int currentStreak = 0;
   if (daysDiff == 0) {
       // Sudah check-in hari ini
       currentStreak = lastCheckIn.StreakDay;
   } else if (daysDiff == 1) {
       // Kemarin check-in, streak berlanjut
       currentStreak = lastCheckIn.StreakDay;
   } else {
       // Tidak check-in selama >= 2 hari: streak reset ke awal (0)
       currentStreak = 0;
   }
   ```
3. **Kalkulasi Saldo Poin Ketat (`GetUserPointsSummaryAsync`)**:
   $$\text{PointsAvailable} = (\text{EffectiveBadgePoints} + \text{MonthlyAccumulatedCheckInPoints} + \text{MilestoneBonus}) - \text{PointsSpentNonRejectedClaims}$$
   - Konversi Rupiah: $\text{RupiahEquivalent} = \text{PointsAvailable} \times \text{PointValueRupiah}$ (default: 1 Poin = Rp 100).
4. **Klaim Hadiah & Milestone Bulanan (`ClaimRewardAsync`)**:
   - Memverifikasi stok hadiah (`Stock > 0`).
   - Memvalidasi saldo poin yang mencukupi.
   - Jika `RewardItem.IsMonthlyMilestoneReward == true`, memvalidasi apakah pengguna memiliki riwayat `IsMonthlyMilestone == true` atau memiliki badge `CHECKIN_30`.
   - Mengurangi stok barang, mencatat snapshot kurs poin, dan menyimpan klaim berstatus `Pending`.
   - Jika Admin menolak klaim (`ClaimStatus.Rejected`), stok dikembalikan (`Stock + 1`) dan saldo poin kembali utuh ke pengguna.
5. **Evaluasi Otomatis 70+ Master Badge Gaul & Standarisasi Kisaran Poin (`10` – `100` Poin)**:
   - Mengevaluasi secara otomatis seluruh pemicu (*trigger type*): `Auto_DoneTasks`, `Auto_TotalTasks`, `Auto_TotalHours`, `Auto_TimesheetCount`, `Auto_AttendanceCount`, `Auto_NotesCount`, `Auto_JsonCount`, `Auto_SqlCount`, `Auto_LoginCount`, `Auto_LogoutCount`, `Auto_DailyCheckInCount`, dan `Auto_DailyCheckInStreak`.
   - Seluruh lencana pada `DbInitializer.cs` dan `02_init_seed.sql` memiliki nilai `Points` dalam rentang **10 hingga 100 poin** (`Math.Clamp(b.Points, 10, 100)`), serta divalidasi secara ketat pada endpoint `POST /api/gamification/admin/badges` (`CreateBadge`) dan `PUT /api/gamification/admin/badges/{id}` (`UpdateBadge`).
6. **Integrasi Widget & Kartu Metrik Dashboard Personal (`HomeController.Index`)**:
   - `HomeController` menyuntikkan `IGamificationService` untuk memuat `DailyCheckInStatusDto` dan `GamificationUserPointsDto`.
   - Grid metrik personal dashboard ditingkatkan menjadi 5 kartu (`Total Tasks`, `In Progress`, `Done`, `Today Work Hours`, dan `Daily Check-In & Streak`).
   - Kartu metrik ke-5 dan spanduk pengingat di atas metrik memicu `performDashboardCheckIn()` via AJAX `POST /Gamification/CheckIn` dengan proteksi token antiforgery dan efek visual confetti tanpa memuat ulang halaman.
7. **Standardisasi Antarmuka & Navigasi Terpadu Frontend (`gamification-nav.tsx`)**:
   - Komponen bersama `frontend/src/components/gamification/gamification-nav.tsx` menyatukan tata letak visual di ketiga sub-halaman: `/gamification` (Ringkasan & Peringkat), `/gamification/badges` (Koleksi Lencana), dan `/gamification/rewards` (Katalog Hadiah).
   - Menghadirkan *Hero Banner Glassmorphic* dengan efek glowing border, judul kontekstual, deskripsi, serta tab navigasi horizontal interaktif.
   - Mengintegrasikan 4 Kartu Metrik KPI Standar (`Saldo Poin`, `Peringkat/Level`, `Streak Hari`, `Total Badge Diraih`) yang tersinkronisasi lintas sub-halaman untuk pengalaman pengguna yang kohesif.
8. **Evaluasi Eligibilitas 2 Hari Berturut-turut Mengisi Task bagi Member (`EvaluateTaskGamificationEligibilityAsync`)**:
   - Prosedur statis `GamificationController.EvaluateTaskGamificationEligibilityAsync(AppDbContext context, string? userId, bool isAdminOrPm)` mengumpulkan himpunan tanggal kalender unik (`HashSet<DateOnly>`) dari aktivitas kerja pengguna:
     1. Pembuatan atau pembaruan progres tugas pada `_context.Tasks` (`CreatedAt`, `StartDate`, `UpdatedAt`).
     2. Pencatatan sesi kerja timesheet pada `_context.Sessions` (`StartTime`, `EndTime`).
     3. Rekaman log audit aktivitas tugas/timesheet pada `_context.AuditLogs` (`POST`/`PUT`/`PATCH` pada controller `Tasks` atau `Timesheets`).
   - Tanggal-tanggal unik diurutkan secara menaik (`activeDates.OrderBy(d => d)`) untuk menghitung rentang hari berturut-turut maksimum (`maxConsecutive` di mana `sortedDates[i].DayNumber - sortedDates[i - 1].DayNumber == 1`).
   - Bagi Member (`isStaff`), fitur dan menu gamifikasi hanya terbuka apabila `maxConsecutive >= 2` (`IsUnlocked = true`).
   - `ProfileController.GetProfile` menyertakan properti `EnableGamification` dan `ConsecutiveTaskDays` pada `UserProfileDto`, yang kemudian digunakan oleh hook `useCurrentUser` (`frontend/src/hooks/use-current-user.ts`) dan komponen `Sidebar` (`frontend/src/components/common/sidebar/index.tsx`) untuk menyembunyikan menu **Gamifikasi & Hadiah** bagi member yang belum mencapai 2 hari berturut-turut mengisi task.

---

### 2.9 Modul Integrasi Email SMTP & Template Dinamis (Email Engine)

#### A. Ringkasan Endpoint & Fungsi

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **API** | `GET /api/emailconfig` | `EmailConfigApiController` | `Task<IActionResult> GetConfig()` | Mengambil pengaturan server SMTP saat ini |
| **API** | `POST /api/emailconfig` | `EmailConfigApiController` | `Task<IActionResult> SaveConfig(...)` | Menyimpan host, port, kredensial, dan SSL/TLS |
| **API** | `POST /api/emailconfig/test` | `EmailConfigApiController` | `Task<IActionResult> TestConnection(...)` | Menguji handshake koneksi SMTP dan latensi server |
| **API** | `GET /api/emailconfig/templates`| `EmailConfigApiController` | `Task<IActionResult> GetTemplates()` | Mengambil 7 master template event email |
| **API** | `PUT /api/emailconfig/templates/{id}`| `EmailConfigApiController`| `Task<IActionResult> UpdateTemplate(...)` | Mengedit subjek dan template HTML email |
| **API** | `POST /api/emailconfig/templates/{id}/preview`| `EmailConfigApiController`| `Task<IActionResult> PreviewTemplate(...)`| Merender pratinjau langsung dengan variabel *mock* |

#### B. Prosedur Pengiriman Email (`EmailService.SendTemplatedEmailAsync`)
Mengambil template dari tabel `EmailTemplates` berdasarkan `EventCode`, lalu melakukan interpolasi variabel string (e.g. `{FullName}`, `{AppName}`, `{ActionUrl}`, `{CurrentYear}`), kemudian mengirimkan pesan MIME menggunakan pustaka `MailKit.Net.Smtp.SmtpClient`.

---

### 2.10 Modul Audit Trail & Log Keamanan Sistem (Audit Logging)

#### A. Ringkasan Endpoint & Fungsi

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **MVC** | `GET /AuditTrail/Index` | `AuditTrailController` | `Task<IActionResult> Index(...)` | Antarmuka audit trail dengan filter aksi & tanggal |
| **MVC** | `GET /AuditTrail/Details/{id}` | `AuditTrailController` | `Task<IActionResult> Details(int id)` | Mengambil rincian detail aktivitas log audit untuk popup modal |
| **API** | `GET /api/audittrail` | `AuditTrailApiController` | `Task<IActionResult> GetAll(...)` | Mengambil data log audit berpaginasi |
| **API** | `GET /api/audit-logs/crud-chart` | `AuditLogsController` | `Task<IActionResult> GetCrudChartData(days)` | Mengambil tren aktivitas CRUD harian & ringkasan untuk grafik garis |
| **API** | `GET /api/audittrail/summary` | `AuditTrailApiController` | `Task<IActionResult> GetSummary()` | Rekapitulasi aktivitas berdasarkan HTTP Method |
| **API** | `DELETE /api/audittrail/cleanup`| `AuditTrailApiController` | `Task<IActionResult> Cleanup(...)` | Pembersihan log lama (> 90 hari) oleh Admin |

#### B. Intersepsi Otomatis Melalui `AuditLogActionFilter`, Popup Modal Detail & CRUD Line Chart
1. Setiap request HTTP yang mengubah data (`POST`, `PUT`, `DELETE`, `PATCH`) secara otomatis diintersepsi oleh filter `AuditLogActionFilter.cs`:
   - Mencatat `UserId`, `UserEmail`, `ControllerName`, `ActionName`, `HttpMethod`, `Path`, `QueryString`, `IpAddress`, `StatusCode`, `DurationMs`, dan `Timestamp`.
   - Disimpan secara asinkron ke tabel `AuditLogs`.
2. **Modal Detail Aktivitas (`AuditTrailDetailsModal`)**:
   - Menampilkan modal popup interaktif berisi metadata lengkap audit: ID Log, Pelaku (User & Email), Alamat IP, Endpoint Path, HTTP Status Code, Durasi Pemrosesan (ms), Tanggal & Jam, serta blok rincian perubahan data/parameter request terformat rapi.
3. **Endpoint Tren CRUD & Visualisasi Line Chart (`GET /api/audit-logs/crud-chart`)**:
   - **Parameter Request**: `days` (integer, otomatis dibatasi pada rentang 1 s.d. 90 hari, default `7`).
   - **Logika Klasifikasi CRUD (`AuditLogsController.GetCrudChartData`)**:
     ```csharp
     // Create: Operasi penambahan data baru
     bool isCreate = action.Contains("CREATE") || action.Contains("ADD") || 
                     action.Contains("INSERT") || action.Contains("REGISTER") || method == "POST";

     // Read: Operasi pengambilan atau unduhan data
     bool isRead = action.Contains("READ") || action.Contains("GET") || 
                   action.Contains("VIEW") || action.Contains("FETCH") || 
                   action.Contains("EXPORT") || action.Contains("DOWNLOAD") || method == "GET";

     // Update: Operasi modifikasi atau persetujuan
     bool isUpdate = action.Contains("UPDATE") || action.Contains("EDIT") || 
                     action.Contains("MODIFY") || action.Contains("PATCH") || 
                     action.Contains("APPROVE") || action.Contains("REJECT") || 
                     action.Contains("RESET") || method == "PUT" || method == "PATCH";

     // Delete: Operasi penghapusan data
     bool isDelete = action.Contains("DELETE") || action.Contains("REMOVE") || 
                     action.Contains("PURGE") || action.Contains("DESTROY") || method == "DELETE";
     ```
   - **Skema Output Data JSON**:
     ```json
     {
       "success": true,
       "message": "Data chart audit CRUD berhasil diambil.",
       "data": {
         "points": [
           {
             "date": "2026-10-26",
             "createCount": 14,
             "readCount": 85,
             "updateCount": 22,
             "deleteCount": 2,
             "totalCount": 123
           }
         ],
         "summary": {
           "totalCreate": 48,
           "totalRead": 420,
           "totalUpdate": 95,
           "totalDelete": 6,
           "totalOperations": 569
         }
       }
     }
     ```
   - **Integrasi Recharts Frontend (`/audit-trail`)**:
     - Merender komponen `<ResponsiveContainer height={300}>` dengan `<LineChart data={chartPoints}>`.
     - 4 Garis Multi-Series bertipe `monotone` dengan stroke width 2px dan titik dot interaktif:
       - Create: Stroke `#10b981` (Emerald Green)
       - Read: Stroke `#0284c7` (Sky Blue)
       - Update: Stroke `#f59e0b` (Amber Orange)
       - Delete: Stroke `#ef4444` (Rose Red)
     - Dilengkapi tombol pemilih rentang waktu dinamis (7 Hari, 14 Hari, 30 Hari Terakhir) yang memicu refetch data seketika tanpa reload halaman.

---

### 2.11 Modul Developer Tools (SQL Beautifier & JSON Tools)

#### A. Ringkasan Endpoint & Fungsi

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **API** | `POST /api/sqltools/format` | `SqlToolsApiController` | `Task<IActionResult> FormatSql(...)` | Memformat query SQL dengan 15+ pilihan dialek |
| **API** | `GET /api/sqltools/history` | `SqlToolsApiController` | `Task<IActionResult> GetHistory(...)` | Mengambil riwayat query SQL yang tersimpan |
| **API** | `POST /api/jsontools/format` | `JsonToolsApiController`| `Task<IActionResult> FormatJson(...)` | Memformat dan memvalidasi sintaks JSON |
| **API** | `GET /api/jsontools/history` | `JsonToolsApiController`| `Task<IActionResult> GetHistory(...)` | Mengambil riwayat payload JSON yang tersimpan |

---

### 2.12 Modul Master Data & Pengaturan Sistem (Master Data & Settings)

#### A. Ringkasan Endpoint & Fungsi

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **MVC** | `POST /Configuration/RestoreDatabase`| `ConfigurationController`| `Task<IActionResult> RestoreDatabase(...)` | Pemulihan database dari berkas SQL Script atau SQLite `.db` |
| **MVC** | `GET /Configuration/BackupDatabase` | `ConfigurationController`| `IActionResult BackupDatabase()` | Pencadangan berkas biner SQLite `.db` utuh |
| **MVC** | `GET /Configuration/ExportSql` | `ConfigurationController`| `Task<IActionResult> ExportSql()` | Export DDL/DML skrip SQL utuh |
| **API** | `GET /api/masterdata/priorities` | `MasterDataApiController` | `Task<IActionResult> GetPriorities()` | Mengambil data dari tabel `MasterPriorities` |
| **API** | `GET /api/masterdata/statuses` | `MasterDataApiController` | `Task<IActionResult> GetStatuses()` | Mengambil data dari tabel `MasterStatuses` |
| **API** | `GET /api/masterdata/milestones` | `MasterDataApiController` | `Task<IActionResult> GetMilestones()` | Mengambil data dari tabel `MasterMilestones` |
| **API** | `GET /api/masterdata/categories` | `MasterDataApiController` | `Task<IActionResult> GetCategories()` | Mengambil data dari tabel `Categories` |
| **API** | `GET /api/master/clients` | `MasterDataController` | `Task<IActionResult> GetClients(...)` | Mengambil daftar Master Data Client (`clients`) lengkap dengan jumlah invoice |
| **API** | `GET /api/master/clients/invoice-options` | `MasterDataController` | `Task<IActionResult> GetInvoiceClientOptions()` | Mengambil opsi klien gabungan dari tabel `clients` dan tabel `companies` |
| **API** | `POST /api/master/clients` | `MasterDataController` | `Task<IActionResult> CreateClient(...)` | Menambahkan entitas Master Data Client baru (atau dari template perusahaan) |
| **API** | `PUT /api/master/clients/{id}` | `MasterDataController` | `Task<IActionResult> UpdateClient(id, ...)` | Memperbarui data Master Data Client |
| **API** | `DELETE /api/master/clients/{id}` | `MasterDataController` | `Task<IActionResult> DeleteClient(id)` | Menghapus atau menonaktifkan Master Data Client |
| **API** | `POST /api/master/clients/sync-from-companies` | `MasterDataController` | `Task<IActionResult> SyncClientsFromCompanies()` | Menyinkronkan data dari tabel `companies` ke tabel `clients` |
| **API** | `GET /api/invoices/client-options` | `InvoicesController` | `Task<IActionResult> GetInvoiceClientOptions()` | Mengambil daftar pilihan klien dari `clients` dan `companies` untuk form Invoice |
| **API** | `GET /api/configuration/settings`| `ConfigurationApiController`| `Task<IActionResult> GetSettings()` | Mengambil konfigurasi dinamis `SystemSettings` |

#### B. Logika Pemulihan Basis Data (`ConfigurationController.RestoreDatabase`)
1. Menerima berkas upload via `IFormFile restoreFile`.
2. Validasi ekstensi: `.sql` atau `.db` / `.sqlite`.
3. **Pemulihan SQL (`.sql`)**:
   - Membaca konten skrip teks.
   - Menjalankan perintah SQL secara terisolasi menggunakan `_db.Database.ExecuteSqlRawAsync(sqlContent)` dalam transaksi terproteksi.
4. **Pemulihan SQLite Biner (`.db`)**:
   - Menutup koneksi database aktif untuk melepaskan *file locks*.
   - Menyalin berkas upload menggantikan file `trackerkerja.db` target.
   - Menginisialisasi ulang konteks dan skema.

#### C. Arsitektur Antarmuka Konfigurasi Sistem 4-Tab Modular (`/Configuration`)
Antarmuka Konfigurasi Sistem (`Views/Configuration/Index.cshtml`) dirancang ergonomis dalam **4 Tab Navigasi Terpadu**:
1. **Tab 1: Sinkronisasi Host Induk & Cabang (`tab-cfg-sync`)**:
   - Mengatur parameter koneksi Host Induk (Host URL, API Secret Key, SSL verification bypass).
   - Tombol pengujian koneksi (*Test Connection / Ping*), aksi *Push Sync*, *Pull Sync*, serta riwayat log sinkronisasi.
2. **Tab 2: Database & Pemeliharaan (`tab-cfg-database`)**:
   - Monitoring kapasitas basis data SQLite (ukuran file fisik, total halaman, mode WAL).
   - Aksi pemeliharaan: *Shrink Database (VACUUM)*, pencadangan berkas biner `.db`, dan ekspor/impor skrip SQL transaksional.
3. **Tab 3: Server Email & Notifikasi (`tab-cfg-email`)**:
   - Pengaturan koneksi SMTP (Host, Port, User, Password, SSL/TLS, toggle aktif).
   - Diagnostik koneksi mandiri dengan pengukuran latensi milidetik (*latency ms*).
   - Manajemen 7 template email event berbasis WYSIWYG dengan *Live Preview Modal*.
4. **Tab 4: Umum & Swagger API (`tab-cfg-general`)**:
   - Pengaturan konfigurasi `GlobalBaseUrl`, status runtime environment, serta tautan langsung ke dokumentasi REST API Swagger.
   - *Catatan Desain*: Tab "Personalisasi Tema & Font" ditiadakan dari halaman ini karena fitur penyesuaian 40 tema dan 5 Google Fonts telah dapat diakses secara instan dari seluruh halaman melalui modal pemilih tema pada bilah navigasi atas (Navbar Topbar).

---

### 2.13 Modul Dashboard Eksekutif & Visualisasi Metrik (Dashboard Analytics)

#### A. Ringkasan Endpoint & Fungsi

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **MVC** | `GET /Home/Index` | `HomeController` | `Task<IActionResult> Index(...)` | Merender dashboard utama dengan ringkasan metrik |
| **API** | `GET /api/dashboard/stats` | `DashboardApiController` | `Task<IActionResult> GetStats(...)` | Agregasi total tugas, proyek, jam kerja, anggota |
| **API** | `GET /api/dashboard/productivity`| `DashboardApiController`| `Task<IActionResult> GetProductivityChart(...)`| Mengambil tren jam kerja harian/mingguan (Eksklusi Admin) |
| **API** | `GET /api/dashboard/distribution`| `DashboardApiController`| `Task<IActionResult> GetDistribution(...)`| Mengambil distribusi tugas per status dan beban tim (Eksklusi Admin) |
| **API** | `GET /api/dashboard/activities`| `DashboardApiController` | `Task<IActionResult> GetRecentActivities(...)`| Feed aktivitas terbaru dari sesi dan tugas |

#### B. Logika Eksklusi Administrator dari Grafik Produktivitas & Distribusi Beban Tim
Untuk menyajikan data analitik operasional yang objektif dan mencerminkan kapasitas kerja tim yang sebenarnya, backend dan frontend menerapkan aturan filter eksklusi ketat untuk peran Administrator:
1. **Penyaringan pada `DashboardController.cs`**:
   - **`GetProductivityChart`**:
     ```csharp
     // Hanya menyertakan jam kerja dari pengguna non-administrator
     var operationalUserIds = await _db.Users
         .Where(u => u.Role != "Administrator" && u.Role != "Admin")
         .Select(u => u.Id)
         .ToListAsync();

     var sessionsQuery = _db.Sessions
         .Where(s => operationalUserIds.Contains(s.UserId) && s.StartTime >= startDate && s.StartTime <= endDate);
     ```
   - **`GetDistribution`**:
     - Diagram pembagian tugas dan utilisasi anggota tim mengecualikan akun yang memiliki `Role == "Administrator"` atau `Role == "Admin"`.
2. **Penyaringan pada Komponen Frontend Next.js (`frontend/src/app/(with-layouts)/dashboard/page.tsx`)**:
   - Fungsi helper `isAdministrator(user)` digunakan untuk memvalidasi peran:
     ```typescript
     const isAdministrator = (role?: string) => {
       const r = (role || "").toLowerCase();
       return r === "administrator" || r === "admin";
     };
     ```
   - Bagian leaderboard produktivitas anggota tim dan visualisasi perbandingan beban kerja secara otomatis menyaring keluar akun Administrator dari daftar chart, sehingga fokus analisis manajerial tetap tertuju pada tim operasional teknis.

---

### 2.14 Modul Autentikasi, Token JWT & Keamanan Sesi (Auth & Session Guard)

#### A. Ringkasan Endpoint & Fungsi

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **MVC** | `POST /Account/Login` | `AccountController` | `Task<IActionResult> Login(...)` | Autentikasi Cookie peramban web |
| **MVC** | `POST /Account/Logout` | `AccountController` | `Task<IActionResult> Logout()` | Mengakhiri sesi cookie dan membersihkan auth state |
| **API** | `POST /api/auth/login` | `AuthApiController` | `Task<IActionResult> Login(...)` | Menghasilkan token JWT Bearer (HMAC-SHA256) |
| **API** | `GET /api/auth/me` | `AuthApiController` | `Task<IActionResult> GetProfile()` | Mengambil data akun dari claims token yang aktif |

---

### 2.15 Arsitektur Tata Letak Studio Bentang Penuh (Full-Width Responsive Studio Layout)

#### A. Konsep Desain & Rasional Arsitektur
Sebelum v3.8, formulir penyuntingan entitas menggunakan kartu terpusat sempit bertipe fixed container (`max-w-4xl` / `max-w-5xl` ~900px-1100px) yang menyebabkan ruang horizontal terbuang sia-sia pada monitor lebar (FHD, QHD, Ultrawide). Hal ini memicu kelelahan visual akibat scroll vertikal yang panjang pada formulir kompleks.

Arsitektur **Full-Width Responsive Studio Layout** menerapkan pola kanvas studio kerja modern:
1. **Viewport-Filling Container**: Membentang penuh memanfaatkan 100% lebar viewport yang tersedia (`w-full max-w-full px-4 sm:px-6 lg:px-8 py-6`).
2. **Asymmetric 12-Column Responsive Grid (`lg:grid-cols-12 gap-6 lg:gap-8`)**:
   - **Kanvas Kerja Utama (Main Form Canvas - `lg:col-span-8 space-y-6`)**: Mengakomodasi judul, deskripsi rich-text WYSIWYG, textarea kendala/solusi, alokasi jam kerja manual, serta manajemen subtask anak.
   - **Bilah Samping Pengawas Metadata (Sticky Metadata Inspector Sidebar - `lg:col-span-4 space-y-6 lg:sticky lg:top-20 self-start`)**: Mengelompokkan atribut status, prioritas, PIC/Assignee, deadline, proyek/kategori, milestone, dan kartu ringkasan audit (`CreatedAt`, `UpdatedAt`) dalam posisi mengambang lengket (*sticky*) yang selalu terlihat saat operator menggulir kanvas utama.
3. **Bilah Tombol Aksi Bawah Lengket (Sticky Bottom Action Bar)**: Komponen bilah aksi `sticky bottom-0 z-30 bg-card/90 backdrop-blur border-t border-border p-4 shadow-lg flex items-center justify-between` yang menjamin tombol "Simpan Perubahan", "Batal", dan tombol utilitas hapus selalu dalam jangkauan satu klik tanpa perlu menggulir ke dasar dokumen.
4. **Pola Formulir Terpisah (Decoupled Form Isolation Pattern)**: Untuk menghindari benturan tag formulir bersarang (*nested `<form>` collision*) yang dilarang dalam spesifikasi HTML5 W3C, aksi sekunder seperti Hapus Entitas atau Tambah Subtask menggunakan elemen `<form>` terpisah di luar formulir induk atau memanfaatkan atribut HTML5 `form="form-id"`.

#### B. Matriks Implementasi pada 5 Modul Entitas
| Halaman & Rute View | File Template Razor | Struktur Kanvas Kiri (8 Kolom) | Struktur Inspector Kanan (4 Kolom) |
| :--- | :--- | :--- | :--- |
| **Edit Tugas** (`/Task/Edit/{id}`) | `Views/Task/Edit.cshtml` | Judul, Deskripsi, Kendala & Solusi, Tambah Jam Manual, Daftar Sub-Task | Proyek, PIC Assignee, Kategori, Prioritas, Status, Milestone, Slider Progres (0-100%), Tanggal & Deadline |
| **Edit Catatan** (`/Note/Edit/{id}`) | `Views/Note/Edit.cshtml` | Judul Catatan, Editor Konten HTML/Rich-Text, Pengelola Berkas Lampiran Multi-File | Pilihan Warna Catatan (Color Swatches), Kategori Catatan, Sematkan (Pin Note Toggle), Asosiasi Tugas Terkait |
| **Edit Anggota** (`/Member/Edit/{id}`) | `Views/Member/Edit.cshtml` | Profil Lengkap, Email, No. Telepon, Jabatan/Divisi, Hak Akses / Penetapan Role | Status Akun (Aktif/Nonaktif), Status Approval (Disetujui/Pending), Asosiasi Perusahaan (Tenant Multi-Company), Avatar Preview |
| **Edit Proyek** (`/Project/Edit/{id}`) | `Views/Project/Edit.cshtml` | Nama Proyek, Deskripsi Lengkap, Nama Klien, Tag Proyek, Daftar Alokasi Tugas | Status Proyek, Manajer Proyek (PM), Anggaran (Budget), Biaya Aktual, Indikator Burn Rate %, Warna Aksen Proyek, Batas Akhir |
| **Profil Pengguna** (`/Account/Profile`) | `Views/Account/Profile.cshtml` | Kanvas Profil Bentang Penuh: Identitas Diri, Avatar & Cover Customizer, Pengaturan Keamanan Kata Sandi | Badge Kode Perusahaan Tenant, Statistik Pencapaian Pribadi, Riwayat Aktivitas & Performa Kerja |

---

### 2.16 Spesifikasi Teknis Pengujian Mutu Terpadu (QA Verification Engine & E2E Test Matrix Architecture)

#### A. Arsitektur Paket Artefak QA (`/QA`)
Untuk menjamin keandalan sistem berstandar korporat enterprise, repositori dilengkapi modul jaminan kualitas terpadu pada direktori `QA/`:
1. **`QA/Tracking_Test_Case_E2E_TrackerKerja.xlsx`**: Buku kerja OpenXML Spreadsheet terstruktur yang menyatukan pelacakan pengujian fungsional, non-fungsional, dan integrasi secara *end-to-end* (E2E).
2. **`QA/README.md`**: Dokumen manual SOP jaminan kualitas perangkat lunak, siklus eksekusi pengujian, klasifikasi keparahan cacat (*defect severity*), serta panduan kontribusi pengujian.

#### B. Arsitektur Struktur 4 Lembar Kerja (Worksheet) Matrix
Buku kerja excel dikonstruksi secara programatik menggunakan pustaka Python `openpyxl` dengan skema multi-sheet:

```mermaid
graph TD
    Workbook["QA/Tracking_Test_Case_E2E_TrackerKerja.xlsx"]
    Sheet1["Sheet 1: Dashboard & Metrik\n(Executive Summary, Pass/Fail KPI, Defect Summary)"]
    Sheet2["Sheet 2: Master Test Case E2E\n(65+ Test Cases across 19 Modules)"]
    Sheet3["Sheet 3: Siklus Eksekusi\n(Cycle 1 Smoke, Cycle 2 Regression, Cycle 3 UAT)"]
    Sheet4["Sheet 4: Defect Log\n(Bug Tracker, Severity, Root Cause, SLA Tracking)"]

    Workbook --> Sheet1
    Workbook --> Sheet2
    Workbook --> Sheet3
    Workbook --> Sheet4
```

1. **Sheet 1 - Dashboard & Metrik**:
   - Menghitung secara dinamis metrik kunci: Total Test Cases (65+), Passed, Failed, Blocked, Untested, serta persentase *Pass Rate*.
   - Tabel visual distribusi status modul dan pemantauan jumlah bug aktif berdasarkan tingkat keparahan (*Critical, Major, Minor, Trivial*).
2. **Sheet 2 - Master Test Case E2E (19 Modul Sistem)**:
   - Meliputi 19 modul lengkap:
     - `TC-AUTH`: Autentikasi, Registrasi Kode Perusahaan, Persetujuan Admin, Sesi 1 Jam.
     - `TC-TSK`: Manajemen Tugas, Subtask Hierarkis, Slider Progres, Kendala & Solusi, Full-Width Studio.
     - `TC-PRJ`: Proyek, Analitik Finansial, Alokasi Massal Tugas, REST API Proyek.
     - `TC-TMS`: Timesheet, Live Multi-Timer, Entri Manual, Export Excel Elistec.
     - `TC-ATT`: Presensi Kehadiran, Status Hadir/WFH/Izin/Sakit/Cuti, Rekapitulasi Presensi.
     - `TC-CAL`: Kalender Kerja Interaktif, Filter RBAC Tim/Pribadi, Deteksi Irisan Jadwal.
     - `TC-NOT`: Catatan Kerja Rich-Text, Multi-Attachment Upload, Pinned Notes, Full-Width Studio.
     - `TC-JSON`: JSON Formatter, Minifier, Syntax Validator, Preset Storage.
     - `TC-SQL`: SQL Beautifier 15+ Dialek, Kueri Validator, Snippet Organizer.
     - `TC-RPT`: Laporan Kinerja, Ekspor PDF/Excel, Ringkasan Distribusi Beban Tim.
     - `TC-MBR`: Direktori Anggota, Grouping Perusahaan Admin, Edit Member Full-Width.
     - `TC-MST`: Master Data Kategori, Prioritas, Milestone Waterfall, Hari Libur Nasional.
     - `TC-CFG`: Konfigurasi Sistem 4-Tab Modular, Vacuum SQLite, Backup Transaksional.
     - `TC-SYNC`: Sinkronisasi Multi-Instance, Streaming Delta Base64, Paket Ekspor/Impor ZIP.
     - `TC-GAM`: Gamifikasi, Aturan Streak 2-Hari, Milestone 30-Hari, Katalog Hadiah, Approval Klaim.
     - `TC-NOTIF`: Notifikasi Real-Time Lonceng, Pengingat Cut-Off Timesheet Tanggal 25.
     - `TC-AUD`: Audit Trail Mutasi, Detail Log JSON Payload, Penjejak IP & User.
     - `TC-IMP`: Impor Massal Tugas Excel (Format Standar Elistec & ARMS System).
     - `TC-API`: Validasi Kontrak RESTful Web API, Autentikasi JWT Bearer, Swagger UI.
   - Kolom Data: `Test Case ID`, `Modul`, `Judul Skenario`, `Pra-Kondisi`, `Langkah Pengujian`, `Hasil yang Diharapkan`, `Status`, `Prioritas (P1-P3)`, `Tanggal Uji`, `Tester`, `Catatan`.
3. **Sheet 3 - Siklus Eksekusi (Execution Cycles)**:
   - Pelacakan berjenjang per siklus: *Cycle 1 (Smoke Test)*, *Cycle 2 (Full Regression Test)*, dan *Cycle 3 (UAT & Go-Live Readiness)*.
4. **Sheet 4 - Defect Log (Pelacak Cacat & Bug)**:
   - Kolom Pelacak: `Defect ID`, `Test Case Ref`, `Modul Terkait`, `Deskripsi Ringkas Masalah`, `Langkah Reproduksi`, `Keparahan (Critical/Major/Minor/Trivial)`, `Prioritas`, `Status (Open/In Progress/Resolved/Closed)`, `Penetapan Developer`, `Tanggal Temuan`, `Tanggal Selesai`, `Analisis Akar Masalah (RCA)`.

#### C. Standar Desain Openpyxl Spreadsheet
- **Tipografi Korporat**: Menggunakan jenis huruf *Segoe UI* (Header: Bold 11pt, Isi: Regular 10pt).
- **Palet Warna Status**:
  - *Pass / Approved*: Hijau Emerald (`#D1FAE5` background, `#065F46` text font).
  - *Fail / Critical Defect*: Merah Ruby (`#FEE2E2` background, `#991B1B` text font).
  - *Blocked / Major Defect*: Oranye Amber (`#FEF3C7` background, `#92400E` text font).
  - *Header Kolom*: Biru Navy Eksekutif (`#1E3A8A` background, `#FFFFFF` text font).
- **Ergonomi Data**: Penerapan fitur *Freeze Panes* pada baris judul kolom dan *Auto-fit Column Width* dengan margin bantalan 3 karakter untuk kemudahan inspeksi auditor.

---

### 2.17 Modul Pengumuman Resmi & Modal Popup Terpadu (Announcement Module)

#### A. Ringkasan Endpoint & Fungsi

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **API** | `GET /api/announcements/active` | `AnnouncementsController` | `Task<IActionResult> GetActiveAnnouncements()` | Mengambil pengumuman aktif berstatus Sedang Tayang untuk modal popup |
| **API** | `GET /api/announcements` | `AnnouncementsController` | `Task<IActionResult> GetAll(...)` | Mengambil seluruh pengumuman untuk manajemen admin dengan filter kategori |
| **API** | `POST /api/announcements` | `AnnouncementsController` | `Task<IActionResult> Create([FromBody] dto)` | Admin membuat pengumuman baru (Penting vs Umum) |
| **API** | `PUT /api/announcements/{id}` | `AnnouncementsController` | `Task<IActionResult> Update(id, [FromBody] dto)`| Mengedit pengumuman yang sudah ada |
| **API** | `DELETE /api/announcements/{id}` | `AnnouncementsController` | `Task<IActionResult> Delete(id)` | Menghapus pengumuman dari basis data |
| **API** | `POST /api/announcements/{id}/mark-read` | `AnnouncementsController` | `Task<IActionResult> MarkAsRead(id)` | Menandai "Jangan Tampilkan Lagi" per pengguna di database/localStorage |

#### B. Aturan Urutan Tampilan & Anti-Overlap Sequencing Rule
Modal popup pengumuman (`AnnouncementModal`) memiliki pencegah visual overlap:
1. Menahan penayangan jika salah satu modal panduan sedang terbuka (`isUserGuideOpen || isOnboardingTourActive`).
2. Menangkap event `wtp:panduan_closed` untuk memicu penayangan pengumuman secara halus dengan delay 350ms.

---

### 2.18 Modul Kompaksi Basis Data & Defragmentasi Storage (VACUUM Engine)

#### A. Ringkasan Endpoint & Fungsi

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **API** | `POST /api/settings/maintenance/shrink` | `SettingsController` | `Task<IActionResult> ShrinkDatabase()` | Menjalankan `VACUUM ANALYZE` (PostgreSQL) atau `VACUUM` (SQLite) |
| **API** | `GET /api/settings/maintenance/stats` | `SettingsController` | `Task<IActionResult> GetMaintenanceStats()` | Menghitung inventori rekod operasional yang dapat dibersihkan |
| **API** | `POST /api/settings/maintenance/purge` | `SettingsController` | `Task<IActionResult> PurgeOperationalData(...)`| Pembersihan total / parsial rekod operasional dengan proteksi master |

#### B. Logika Kompaksi & Pengukuran Ruang Terpulihkan
1. Mendeteksi provider database aktif (`_context.Database.ProviderName`).
2. Pada **PostgreSQL**:
   - Membaca ukuran awal via query `SELECT pg_database_size(current_database());`.
   - Menjalankan perintah non-transaksional `VACUUM ANALYZE;`.
   - Membaca ukuran akhir dan menghitung selisih ruang penyimpanan yang terpulihkan (*reclaimed bytes*).
3. Pada **SQLite**:
   - Membaca panjang file biner `.db` awal via `FileInfo.Length`.
   - Menjalankan perintah SQL `VACUUM;`.
   - Membaca panjang file setelah kompaksi untuk menghitung reduksi ukuran fisik.

---

### 2.19 Panduan Docker Containerization, Git Helper & Postman Collection

#### A. Multi-Container Topologi & Orchestration
1. **Layanan Docker Compose (`docker-compose.yml`)**:
   - `postgres`: Image `postgres:16-alpine`, port 5571, volume `pgdata`.
   - `backend`: Image multi-stage build .NET 8 SDK & ASP.NET Core Runtime, port 5008, volume `backend_uploads`.
   - `frontend`: Image multi-stage build Node 20 Alpine, standalone Next.js 16 TurboPack, port 3000.
2. **Helper Scripts Operasional**:
   - `docker-run.ps1`: Script PowerShell untuk perintah `up`, `down`, `logs`, `status`, `restart`, dan `init-data`.
   - `git-push.ps1`: Script PowerShell otomatisasi staging, semantic commit, dan remote push.
3. **Postman API Artifacts**:
   - `TrackerKerja_Postman_Collection.json`: Koleksi Postman 2.1 memuat 10 grup endpoint terstruktur dengan auto-save token JWT.
   - `TrackerKerja_Postman_Environment.json`: Environment Postman dengan `base_url` port 5008.

---

### 2.20 Modul Panduan Pengguna Interaktif (Interactive User Guide & Role-Based Documentation)

#### A. Arsitektur Komponen Frontend & Routing
1. **Rute Halaman Utama**: `/guide` (`frontend/src/app/(with-layouts)/guide/page.tsx`).
2. **Komponen Pendukung**:
   - `UserGuideModal` (`frontend/src/components/common/user-guide-modal.tsx`): Modal cepat dengan tautan langsung ke halaman penuh `/guide`.
   - `Sidebar` (`frontend/src/components/common/sidebar/data.tsx`): Menu navigasi utama `Panduan Pengguna` dengan ikon `HelpCircle`.
3. **Pola State & Navigasi**:
   - **Role Audience Filter**: Menyaring panduan berdasarkan `all` (Semua Panduan), `user` (Khusus Non-Admin / Tim), dan `admin` (Khusus Administrator).
   - **Mode Baca Ganda**:
     - *Mode Dokumen Berkelanjutan (`continuous`)*: Seluruh bab dirender linier dengan *Reading Progress Bar* (0–100%) dan tombol *Kembali ke Atas*.
     - *Mode Fokus Per Bab (`chapter`)*: Merender bab terpilih dengan tombol paginasi *« Bab Sebelumnya* dan *Bab Selanjutnya »*.
   - **Pencarian Realtime**: Mengindeks judul bab, ringkasan, dan teks sub-seksi.

---

### 2.21 Modul Deteksi Integritas, Peringatan Dashboard & Pembersihan Duplikasi Tugas Redundan (Duplicate Tasks Detection & Redundancy Cleanup Engine)

#### A. Ringkasan Endpoint & Prosedur Kontroler

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **API** | `GET /api/dashboard/stats` | `DashboardController` | `Task<IActionResult> GetStats(...)` | Menghitung `duplicateTasksCount`, `duplicateGroupsCount`, dan sampel duplikat |
| **API** | `GET /api/dashboard/duplicate-tasks` | `DashboardController` | `Task<IActionResult> GetDuplicateTasks()` | Mengambil daftar lengkap seluruh kelompok tugas duplikat identik |
| **API** | `POST /api/dashboard/duplicate-tasks/cleanup` | `DashboardController` | `Task<IActionResult> CleanupDuplicateTasks([FromBody] req)` | Pembersihan 1-klik seluruh salinan duplikat dengan smart re-linking |
| **API** | `DELETE /api/dashboard/duplicate-tasks/{id}` | `DashboardController` | `Task<IActionResult> DeleteDuplicateTask(id)` | Menghapus salinan tugas tunggal secara spesifik setelah re-linking |

#### B. Logika Agregasi Kueri Deteksi Duplikasi
Deteksi duplikasi mengidentifikasi tugas-tugas yang identik tanpa ada perbedaan sedikit pun pada 4 atribut komposit:
1. `LOWER(TRIM(Title))`
2. `ProjectId`
3. `AssignedToUserId`
4. `CompanyId`

Kueri LINQ pada `DashboardController.cs`:
```csharp
var duplicateGroups = await query
    .GroupBy(t => new {
        Title = (t.Title ?? "").Trim().ToLower(),
        t.ProjectId,
        t.AssignedToUserId,
        t.CompanyId
    })
    .Where(g => g.Count() > 1)
    .Select(g => new {
        Key = g.Key,
        Count = g.Count(),
        OriginalId = g.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).Select(x => x.Id).FirstOrDefault(),
        Duplicates = g.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).Skip(1).ToList()
    })
    .ToListAsync();
```

#### C. Prosedur Smart Re-Linking Dependensi Relasional
Sebelum rekaman salinan duplikat dihapus dari tabel `Tasks`, seluruh entitas yang berelasi dialihkan secara transaksional:
```csharp
using var transaction = await _context.Database.BeginTransactionAsync();
try
{
    foreach (var dup in duplicatesToDelete)
    {
        // 1. Re-link sesi waktu kerja (Timesheet Sessions)
        var sessions = await _context.Sessions.Where(s => s.TaskId == dup.Id).ToListAsync();
        foreach (var s in sessions) { s.TaskId = originalTaskId; }

        // 2. Re-link catatan kerja (Notes)
        var notes = await _context.Notes.Where(n => n.TaskId == dup.Id).ToListAsync();
        foreach (var n in notes) { n.TaskId = originalTaskId; }

        // 3. Re-link subtask anak (Subtasks / ParentTaskId)
        var childTasks = await _context.Tasks.Where(t => t.ParentTaskId == dup.Id).ToListAsync();
        foreach (var c in childTasks) { c.ParentTaskId = originalTaskId; }

        _context.Tasks.Remove(dup);
    }
    await _context.SaveChangesAsync();
    await transaction.CommitAsync();
}
catch (Exception)
{
    await transaction.RollbackAsync();
    throw;
}
```

#### D. Validasi Pencegahan Input Ganda (Anti-Redundancy Guard)
Pada `TasksController.CreateTask` dan `SyncService`, dilakukan verifikasi pra-insert:
```csharp
bool isDuplicate = await _context.Tasks.AnyAsync(t =>
    t.CompanyId == currentCompanyId &&
    t.ProjectId == model.ProjectId &&
    t.AssignedToUserId == model.AssignedToUserId &&
    t.Title.Trim().ToLower() == model.Title.Trim().ToLower());

if (isDuplicate)
{
    return BadRequest(new { message = "Tugas dengan judul, proyek, dan PIC yang sama persis sudah ada." });
}
```

---

### 2.22 Modul Konfigurasi Gamifikasi Dinamis, Nilai Tukar Poin Rupiah & Plafon Anggaran Klaim Bulanan (Dynamic Gamification Settings & Claim Budgeting Engine)

#### A. Ringkasan Endpoint & Prosedur Kontroler

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **API** | `GET /api/gamification/config` | `GamificationController` | `Task<IActionResult> GetConfig()` | Mengambil setting kurs poin, plafon bulanan, metrik keuangan & batas klaim |
| **API** | `PUT /api/gamification/config` | `GamificationController` | `Task<IActionResult> UpdateConfig([FromBody] dto)` | Menyimpan pembaruan rasio poin, budget, dan aturan transaksi |

#### B. Skema DTO Konfigurasi (`GamificationConfigDto`)
```csharp
public class GamificationConfigDto
{
    // Rasio Nilai Poin ke Rupiah
    public decimal PointValueRupiah { get; set; } = 10m; // Acuan 10 Poin = Rp 100 (Rp 10/poin)
    public int PointsExchangeRatioBase { get; set; } = 10;
    public decimal RupiahExchangeRatioBase { get; set; } = 100m;

    // Plafon Anggaran Bulanan & Metrik Pengeluaran
    public decimal MonthlyClaimExpenseBudgetLimit { get; set; } = 5000000m;
    public decimal CurrentMonthApprovedExpenseRupiah { get; set; }
    public decimal RemainingMonthlyBudgetRupiah { get; set; }
    public decimal AllTimeApprovedExpenseRupiah { get; set; }
    public int PendingClaimsCount { get; set; }
    public int TotalPointsRedeemed { get; set; }

    // Kebijakan Batasan Transaksi & Aturan Buka Badge
    public int MinimumPointsPerClaim { get; set; } = 50;
    public int MaximumPointsPerTransaction { get; set; } = 5000;
    public int DailyCheckInPoints { get; set; } = 10;
    public int MonthlyStreakBonusPoints { get; set; } = 500;
    public bool IsClaimRewardEnabled { get; set; } = true;
    public bool RequireMonthlyLoginForBadgeUnlock { get; set; } = true;
    public int MonthlyBadgeUnlockDaysThreshold { get; set; } = 22;
    public bool BadgeDirectPointsEnabled { get; set; } = false;
}
```

#### C. Kalkulasi Metrik Keuangan Real-Time
Pada saat `GetConfig()` dipanggil, sistem menghitung agregasi transaksional secara dinamis:
```csharp
var now = DateTimeHelper.Now;
var firstDayOfMonth = new DateTime(now.Year, now.Month, 1);

var approvedThisMonth = await _context.RewardClaims
    .Where(c => (c.Status == ClaimStatus.Approved || c.Status == ClaimStatus.Delivered)
             && c.ProcessedAt >= firstDayOfMonth)
    .SumAsync(c => (decimal?)c.RupiahEquivalent) ?? 0m;

var allTimeApproved = await _context.RewardClaims
    .Where(c => c.Status == ClaimStatus.Approved || c.Status == ClaimStatus.Delivered)
    .SumAsync(c => (decimal?)c.RupiahEquivalent) ?? 0m;

var pendingClaims = await _context.RewardClaims
    .CountAsync(c => c.Status == ClaimStatus.Pending);

var totalPointsRedeemed = await _context.RewardClaims
    .Where(c => c.Status == ClaimStatus.Approved || c.Status == ClaimStatus.Delivered)
    .SumAsync(c => (int?)c.PointsSpent) ?? 0;
```

---

### 2.23 Modul Invoice & Penagihan: Registrasi Instan Perusahaan, Master Item Jasa & Dokumen Cetak PDF A4 (Invoices, Instant Client Registration & PDF Export)

#### A. Ringkasan Endpoint & Prosedur Kontroler

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **API** | `GET /api/invoices` | `InvoicesController` | `Task<IActionResult> GetAll(...)` | Mengambil seluruh invoice dengan filter status, klien, dan pencarian |
| **API** | `GET /api/invoices/{id}` | `InvoicesController` | `Task<IActionResult> GetById(id)` | Mengambil detail invoice lengkap beserta baris rincian item |
| **API** | `POST /api/invoices` | `InvoicesController` | `Task<IActionResult> Create([FromBody] dto)` | Membuat invoice baru |
| **API** | `PUT /api/invoices/{id}` | `InvoicesController` | `Task<IActionResult> Update(id, [FromBody] dto)` | Memperbarui invoice |
| **API** | `PUT /api/invoices/{id}/status` | `InvoicesController` | `Task<IActionResult> UpdateStatus(id, [FromBody] dto)` | Pembaruan status cepat (Draft, Sent, Paid, etc.) |
| **API** | `DELETE /api/invoices/{id}` | `InvoicesController` | `Task<IActionResult> Delete(id)` | Menghapus invoice |
| **API** | `GET /api/invoices/items` | `InvoicesController` | `Task<IActionResult> GetInvoiceItems(...)` | Mengambil katalog master item tagihan/jasa |
| **API** | `POST /api/invoices/items` | `InvoicesController` | `Task<IActionResult> CreateInvoiceItem([FromBody] dto)` | Menambah item jasa baru ke katalog |
| **API** | `GET /api/master/item-categories` | `MasterDataController` | `Task<IActionResult> GetItemCategories(...)` | Mengambil daftar master kategori item jasa & produk |
| **API** | `POST /api/master/item-categories` | `MasterDataController` | `Task<IActionResult> CreateItemCategory([FromBody] dto)` | Menambah master kategori item jasa baru |
| **API** | `PUT /api/master/item-categories/{id}` | `MasterDataController` | `Task<IActionResult> UpdateItemCategory(id, [FromBody] dto)` | Mengubah master kategori & sinkronisasi nama item |
| **API** | `DELETE /api/master/item-categories/{id}` | `MasterDataController` | `Task<IActionResult> DeleteItemCategory(id)` | Menghapus master kategori jika belum digunakan item |
| **API** | `POST /api/companies/quick-create` | `CompaniesController` | `Task<IActionResult> QuickCreate([FromBody] dto)` | Registrasi instan perusahaan langsung dari modal invoice |

#### B. Pembaruan Status Invoice Real-Time & Cache Refresh
Pembaruan status invoice pada UI grid diimplementasikan dengan invalidasi query React Query:
```typescript
const updateStatusMutation = useMutation({
    mutationFn: async ({ id, status }: { id: number; status: string }) => {
        const res = await api.put(`/invoices/${id}/status`, { status });
        return res.data;
    },
    onSuccess: () => {
        queryClient.invalidateQueries({ queryKey: ['invoices'] });
        toast.success("Status invoice berhasil diperbarui!");
    }
});
```

#### C. Spesifikasi Dokumen Cetak PDF A4 Standar
Komponen `InvoicePdfView` menggunakan layout print-media CSS:
- `@page { size: A4 portrait; margin: 15mm; }`
- Desain kop dokumen memuat identitas perusahaan penerbit, logo, nomor faktur, tanggal emisi, dan jatuh tempo.
- Tabel rincian item dengan kolom No, Deskripsi Jasa/Produk, Kuantitas/Satuan, Harga Satuan, dan Total.
- Ringkasan kalkulasi: Subtotal, Diskon, PPN 11%, dan Total Akhir Tagihan.
- Blok informasi rekening perbankan dan kolom tanda tangan otorisasi ganda.

---

### 2.24 Modul Kuota Penyimpanan Perusahaan & Batas Ukuran File (Company Storage Quotas & Upload File Size Limits)

#### A. Ringkasan Endpoint & Prosedur Kontroler

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **API** | `GET /api/settings/company-storage-limits` | `SettingsController` | `Task<IActionResult> GetStorageLimits()` | Mengambil kuota penyimpanan dan kapasitas upload per perusahaan |
| **API** | `PUT /api/settings/company-storage-limits` | `SettingsController` | `Task<IActionResult> UpdateStorageLimits([FromBody] dto)` | Memperbarui kuota disk dan batas ukuran per berkas |

#### B. Penegakan Batas Ukuran File
Pada `NotesApiController.UploadAttachment`:
```csharp
var maxFileSizeBytes = await _settingsService.GetMaxUploadFileSizeBytesAsync();
if (file.Length > maxFileSizeBytes)
{
    return BadRequest(new { 
        message = $"Ukuran berkas ({file.Length / (1024 * 1024)} MB) melebihi batas maksimal ({maxFileSizeBytes / (1024 * 1024)} MB)." 
    });
}

var currentStorageUsed = await _storageService.GetCompanyStorageUsageBytesAsync(companyId);
var companyQuota = await _storageService.GetCompanyStorageQuotaBytesAsync(companyId);
if (currentStorageUsed + file.Length > companyQuota)
{
    return BadRequest(new { message = "Kapasitas kuota penyimpanan perusahaan Anda telah habis." });
}
```

---

### 2.25 Modul Pembayaran Invoice & Kas Masuk (Invoice Payments & Incoming Cash API Architecture)

#### A. Ringkasan Endpoint & Prosedur Kontroler

| Tipe | Route / URL | Controller | Nama Fungsi / Prosedur | Keterangan |
| :--- | :--- | :--- | :--- | :--- |
| **API** | `GET /api/invoices/payments` | `InvoicesController` | `Task<IActionResult> GetPayments([FromQuery] ...)` | Mengambil riwayat pembayaran dengan filter paging, rentang tanggal, metode, klien, dan perusahaan |
| **API** | `POST /api/invoices/payments` | `InvoicesController` | `Task<IActionResult> CreatePayment([FromBody] CreateInvoicePaymentRequest req)` | Mencatat pembayaran baru dan memperbarui status pelunasan invoice |
| **API** | `DELETE /api/invoices/payments/{id}` | `InvoicesController` | `Task<IActionResult> DeletePayment(int id)` | Menghapus catatan pembayaran (khusus Administrator) |

#### B. Skema Kontrak Data & DTO

```csharp
public class InvoicePaymentDto
{
    public int Id { get; set; }
    public string PaymentNumber { get; set; } = string.Empty;
    public int? InvoiceId { get; set; }
    public string? InvoiceNumber { get; set; }
    public int? ClientId { get; set; }
    public string? ClientName { get; set; }
    public int? CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public DateTimeOffset PaymentDate { get; set; }
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = "BANK TRANSFER"; // CASH, BANK TRANSFER, CREDIT, OTHERS
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
}

public class CreateInvoicePaymentRequest
{
    public int? InvoiceId { get; set; }
    public int? ClientId { get; set; }
    public int? CompanyId { get; set; }
    public DateTimeOffset PaymentDate { get; set; } = DateTimeOffset.UtcNow;
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = "BANK TRANSFER";
    public string? Notes { get; set; }
}
```

#### C. Penomoran Otomatis & Sinkronisasi Status Invoice
Saat `CreatePayment` dieksekusi:
1. Nomor bukti pembayaran di-generate secara atomik dengan format `PAY-yyyyMMdd-XXXX` (misal: `PAY-20261126-0001`).
2. Jika terhubung dengan `InvoiceId`, sistem mengkalkulasi akumulasi pembayaran yang telah diterima:
   - Jika $\text{Total Bayar} \ge \text{Total Tagihan}$, status invoice berubah otomatis menjadi **Paid** (Lunas).
   - Jika $\text{Total Bayar} > 0$ dan $< \text{Total Tagihan}$, status invoice berubah menjadi **PartiallyPaid** (Sebagian).
3. Transaksi dicatat ke dalam audit trail sistem.

---

### 2.26 Sinkronisasi Paket Skala Besar 500MB, Air-Gapped Clean Data & PostgreSQL Npgsql 8+ Strict UTC Converter

#### A. Konfigurasi Streaming Proxy 500MB Next.js 16 (`next.config.ts`)
Paket sinkronisasi multi-instance yang memuat berkas lampiran zip berukuran puluhan hingga ratusan megabyte diakomodasi melalui konfigurasi streaming proxy:
```typescript
const nextConfig: NextConfig = {
    experimental: {
        proxyClientMaxBodySize: "500mb",
        proxyTimeout: 300_000, // 300 detik (5 menit)
    },
    // ...
};
```
Konfigurasi ini mencegah pemutusan koneksi socket dini (`ECONNRESET / socket hang up`) yang disebabkan oleh limitasi bawaan 10MB pada Next.js rewrite engine.

#### B. EF Core Global Value Converter untuk Npgsql 8+ Strict UTC
Driver Npgsql 8+ pada PostgreSQL menolak nilai tanggal bertipe `DateTimeOffset` yang memiliki timezone offset non-nol (non-UTC). Untuk memastikan keandalan mutlak tanpa refactoring ribuan baris model:
```csharp
protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
{
    base.ConfigureConventions(configurationBuilder);

    configurationBuilder.Properties<DateTimeOffset>()
        .HaveConversion<DateTimeOffsetToUtcConverter>();

    configurationBuilder.Properties<DateTimeOffset?>()
        .HaveConversion<NullableDateTimeOffsetToUtcConverter>();
}

public class DateTimeOffsetToUtcConverter : ValueConverter<DateTimeOffset, DateTimeOffset>
{
    public DateTimeOffsetToUtcConverter()
        : base(v => v.ToUniversalTime(), v => v) { }
}
```

#### C. Endpoint Pengosongan Data Operasional (`POST /api/sync/clear-data`)
Endpoint ini dipanggil sebelum proses impor paket baru dilakukan untuk memastikan lingkungan steril:
```http
POST /api/sync/clear-data
Authorization: Bearer <TOKEN_ADMIN>
X-Sync-Key: <SYNC_API_KEY>
```
Prosedur membersihkan entitas:
- `Tasks`, `Sessions`, `Attendances`, `Notes`, `NoteAttachments`
- `Projects`, `Invoices`, `InvoiceItems`, `InvoicePayments`, `Clients`
- `Messages`, `Documents`, `AuditLogs`, `RewardClaims`
Dengan mempertahankan:
- Akun Administrator utama (`admin@trackerkerja.local`)
- Default Company: `MaktabIT Technology` (ID: 4)
- Master Data Sistem (Prioritas, Status, Milestone, Master Badges, Reward Items)

---

## 3. SECTION KHUSUS: DATABASE SPECIFICATION & ARCHITECTURE

Bagian ini merupakan rujukan komprehensif arsitektur basis data relasional Work Tracker Pro, mencakup desain sistem, diagram relasi entitas lengkap (ERD), definisi tabel, relasi kunci asing, tipe data, serta contoh data nyata (*sample data*).

---

### 3.1 Filosofi Desain Basis Data & Storage Engine

Basis data TrackerKerja dirancang dengan standar keandalan tinggi:
1. **Engine**: SQLite 3 terkonfigurasi dengan mode **Write-Ahead Logging (WAL)**. Mode WAL memungkinkan operasi pembacaan konkuren (*concurrent read*) berjalan secara simultan tanpa terblokir oleh operasi penulisan (*write locks*).
2. **Multi-Tenancy Isolation**: Isolasi organisasi dicapai melalui penyematan kolom kunci asing `CompanyId` pada entitas `AspNetUsers`, `Projects`, `Tasks`, dan `Notes`.
3. **Auditing & Traceability**: Setiap entitas utama mencatat `CreatedAt` dan `UpdatedAt` secara otomatis. Log mutasi operasional dicatat pada tabel terpisah `AuditLogs`.
4. **Data Integrity & Cascading Rules**: Menghindari anomali *orphan records* dengan menerapkan aturan `ON DELETE CASCADE` untuk dependensi ketat (misal: Sesi Kerja yang melekat pada Tugas) dan `ON DELETE SET NULL` untuk asosiasi relasional longgar (misal: Tugas pada Proyek atau Pengguna Pembuat Catatan).

---

### 3.2 Entity Relationship Diagram (ERD Lengkap)

Diagram di bawah ini menggambarkan arsitektur relasi seluruh tabel pada basis data `trackerkerja.db`:

```mermaid
erDiagram
    Companies ||--o{ AspNetUsers : "has members"
    Companies ||--o{ Projects : "owns"
    Companies ||--o{ Tasks : "owns"
    Companies ||--o{ Notes : "owns"

    AspNetUsers ||--o{ AspNetUserRoles : "assigned"
    AspNetRoles ||--o{ AspNetUserRoles : "grouped"

    AspNetUsers ||--o{ Tasks : "is assigned to"
    AspNetUsers ||--o{ Sessions : "records time"
    AspNetUsers ||--o{ Attendances : "submits attendance"
    AspNetUsers ||--o{ Attendances : "approves attendance"
    AspNetUsers ||--o{ Notes : "authors"
    AspNetUsers ||--o{ NoteAttachments : "uploads"
    AspNetUsers ||--o{ UserBadges : "earns"

    Projects ||--o{ Tasks : "contains"
    AspNetUsers ||--o{ Projects : "manages as PM"
    Categories ||--o{ Tasks : "categorizes"
    Tasks ||--o{ Tasks : "parent of child tasks"
    Tasks ||--o{ Sessions : "tracks work sessions"
    Tasks ||--o{ Notes : "referenced by notes"
    Tasks ||--o{ JsonHistories : "associated json payload"
    Tasks ||--o{ SqlHistories : "associated sql query"

    Notes ||--o{ NoteAttachments : "contains files"
    MasterBadges ||--o{ UserBadges : "defines"
    AspNetUsers ||--o{ DailyCheckIns : "performs"
    AspNetUsers ||--o{ RewardClaims : "submits"
    RewardItems ||--o{ RewardClaims : "claimed for"

    Companies {
        INTEGER Id PK
        TEXT Name
        TEXT Code
        TEXT Description
        TEXT CreatedAt
    }

    AspNetUsers {
        TEXT Id PK
        TEXT FullName
        TEXT JobTitle
        TEXT AvatarColor
        TEXT ProfilePictureUrl
        TEXT CoverPictureUrl
        TEXT Email
        TEXT UserName
        TEXT PasswordHash
        INTEGER CompanyId FK
        INTEGER IsApproved
        TEXT CreatedAt
    }

    AspNetRoles {
        TEXT Id PK
        TEXT Name
        TEXT NormalizedName
    }

    AspNetUserRoles {
        TEXT UserId PK,FK
        TEXT RoleId PK,FK
    }

    Projects {
        INTEGER Id PK
        TEXT Name
        TEXT Description
        TEXT Color
        TEXT Deadline
        INTEGER Status
        INTEGER CompanyId FK
        TEXT ClientName
        TEXT ProjectManagerId FK
        REAL Budget
        REAL ActualCost
        TEXT Tags
        TEXT CreatedAt
    }

    Categories {
        INTEGER Id PK
        TEXT Name
        TEXT Color
        TEXT Description
    }

    Tasks {
        INTEGER Id PK
        TEXT Title
        TEXT Description
        INTEGER Status
        INTEGER Priority
        INTEGER Progress
        INTEGER ProjectId FK
        INTEGER CategoryId FK
        INTEGER CompanyId FK
        TEXT AssignedToUserId FK
        INTEGER ParentTaskId FK
        TEXT Milestone
        TEXT Obstacle
        TEXT Solution
        TEXT DueDate
        TEXT CreatedAt
        TEXT UpdatedAt
    }

    Sessions {
        INTEGER Id PK
        INTEGER TaskId FK
        TEXT UserId FK
        TEXT StartTime
        TEXT EndTime
        INTEGER Duration
        TEXT Notes
    }

    Attendances {
        INTEGER Id PK
        TEXT UserId FK
        TEXT Date
        INTEGER Type
        INTEGER WorkLocation
        TEXT ClockIn
        TEXT ClockOut
        REAL TotalHours
        TEXT LeaveReason
        TEXT Notes
        INTEGER Status
        TEXT ApprovedByUserId FK
        TEXT CreatedAt
    }

    Notes {
        INTEGER Id PK
        TEXT Title
        TEXT ContentHtml
        TEXT Category
        TEXT Color
        INTEGER IsPinned
        TEXT AuthorUserId FK
        INTEGER TaskId FK
        INTEGER CompanyId FK
        TEXT CreatedAt
        TEXT UpdatedAt
    }

    NoteAttachments {
        INTEGER Id PK
        INTEGER NoteId FK
        TEXT FileName
        TEXT FilePath
        INTEGER FileSize
        TEXT ContentType
        TEXT FileExtension
        TEXT UploadedByUserId FK
        TEXT UploadedAt
    }

    MasterBadges {
        INTEGER Id PK
        TEXT Code
        TEXT Name
        TEXT Description
        TEXT Category
        TEXT Icon
        TEXT Color
        INTEGER Points
        INTEGER Rarity
        INTEGER TriggerType
        INTEGER TriggerThreshold
        INTEGER IsActive
    }

    UserBadges {
        INTEGER Id PK
        TEXT UserId FK
        INTEGER BadgeId FK
        TEXT UnlockedAt
        INTEGER IsFeatured
        TEXT AwardedBy
    }

    MasterPriorities {
        INTEGER Id PK
        TEXT Name
        TEXT Color
        TEXT Icon
        INTEGER OrderIndex
        INTEGER IsDefault
    }

    MasterStatuses {
        INTEGER Id PK
        TEXT Name
        TEXT Color
        INTEGER IsDoneState
        INTEGER OrderIndex
        INTEGER IsDefault
    }

    MasterMilestones {
        INTEGER Id PK
        TEXT Name
        TEXT Phase
        TEXT Color
        INTEGER OrderIndex
        INTEGER IsDefault
    }

    SystemSettings {
        TEXT Key PK
        TEXT Value
        TEXT Description
        TEXT UpdatedAt
    }

    EmailTemplates {
        INTEGER Id PK
        TEXT EventCode
        TEXT EventName
        TEXT Category
        TEXT Subject
        TEXT BodyHtml
        TEXT AvailableVariables
        INTEGER IsActive
    }

    AuditLogs {
        INTEGER Id PK
        TEXT UserId
        TEXT UserEmail
        TEXT ControllerName
        TEXT ActionName
        TEXT HttpMethod
        TEXT Path
        INTEGER StatusCode
        INTEGER DurationMs
        TEXT Timestamp
    }

    ImportLogs {
        INTEGER Id PK
        TEXT FileName
        INTEGER TotalRows
        INTEGER SuccessRows
        INTEGER FailedRows
        TEXT ImportedAt
        TEXT ImportedBy
    }

    JsonHistories {
        INTEGER Id PK
        TEXT Name
        TEXT Content
        INTEGER TaskId FK
        TEXT CreatedAt
    }

    SqlHistories {
        INTEGER Id PK
        TEXT Name
        TEXT Content
        TEXT Dialect
        INTEGER TaskId FK
        TEXT CreatedAt
    }

    DailyCheckIns {
        INTEGER Id PK
        TEXT UserId FK
        TEXT CheckInDate
        TEXT CheckInTime
        INTEGER PointsEarned
        INTEGER StreakDay
        INTEGER IsMonthlyMilestone
        TEXT Notes
    }

    RewardItems {
        INTEGER Id PK
        TEXT Name
        TEXT Description
        INTEGER PointCost
        INTEGER Stock
        TEXT Category
        TEXT Icon
        TEXT Color
        INTEGER IsActive
        INTEGER IsMonthlyMilestoneReward
        INTEGER OrderIndex
    }

    RewardClaims {
        INTEGER Id PK
        TEXT UserId FK
        INTEGER RewardItemId FK
        INTEGER PointsSpent
        REAL PointValueSnapshot
        REAL RupiahEquivalent
        INTEGER Status
        TEXT UserNotes
        TEXT AdminNotes
        TEXT ClaimedAt
        TEXT ProcessedAt
        TEXT ProcessedByUserId FK
    }
```

---

### 3.3 Relasi Antar Tabel & Foreign Key Constraints

Tabel di bawah ini mendokumentasikan pemetaan kunci asing (*Foreign Keys*) beserta aksi saat baris referensi dihapus (`ON DELETE`):

| Tabel Sumber | Kolom FK | Tabel Target | Kolom Target | On Delete Action | Penjelasan Relasional |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `AspNetUsers` | `CompanyId` | `Companies` | `Id` | `SET NULL` | Pengguna menjadi mandiri jika perusahaan dihapus |
| `Projects` | `CompanyId` | `Companies` | `Id` | `SET NULL` | Proyek dilepas dari afiliasi perusahaan |
| `Projects` | `ProjectManagerId` | `AspNetUsers` | `Id` | `SET NULL` | Penanggung jawab PM dilepas jika akun dihapus |
| `Tasks` | `CompanyId` | `Companies` | `Id` | `SET NULL` | Tugas dilepas dari afiliasi perusahaan |
| `Tasks` | `ProjectId` | `Projects` | `Id` | `NO ACTION` | Proyek tidak dapat dihapus jika masih ada tugas aktif |
| `Tasks` | `CategoryId`| `Categories`| `Id` | `NO ACTION` | Kategori dipertahankan jika terkait dengan tugas |
| `Tasks` | `AssignedToUserId`| `AspNetUsers`| `Id`| `NO ACTION` | Penugasan dilepas manual sebelum hapus user |
| `Tasks` | `ParentTaskId`| `Tasks` | `Id` | `SET NULL` | Subtugas menjadi tugas utama jika induk dihapus |
| `Sessions` | `TaskId` | `Tasks` | `Id` | `CASCADE` | Seluruh sesi kerja otomatis terhapus saat tugas dihapus |
| `Sessions` | `UserId` | `AspNetUsers`| `Id`| `SET NULL` | Catatan waktu kerja dipertahankan untuk audit timesheet |
| `Attendances`| `UserId` | `AspNetUsers`| `Id`| `CASCADE` | Catatan presensi terhapus bersamaan dengan akun |
| `Attendances`| `ApprovedByUserId`| `AspNetUsers`| `Id`| `SET NULL` | Jejak persetujuan diset null jika admin dihapus |
| `Notes` | `TaskId` | `Tasks` | `Id` | `SET NULL` | Catatan menjadi *standalone note* jika tugas dihapus |
| `Notes` | `AuthorUserId`| `AspNetUsers`| `Id`| `SET NULL` | Penulis diset null jika akun dihapus |
| `Notes` | `CompanyId` | `Companies` | `Id` | `SET NULL` | Catatan dilepas dari afiliasi perusahaan |
| `NoteAttachments`| `NoteId` | `Notes` | `Id` | `CASCADE` | Lampiran terhapus bersamaan saat catatan dihapus |
| `NoteAttachments`| `UploadedByUserId`| `AspNetUsers`| `Id`| `SET NULL`| Jejak pengunggah diset null jika user dihapus |
| `UserBadges` | `UserId` | `AspNetUsers`| `Id`| `CASCADE` | Badge pengguna otomatis dibersihkan saat user dihapus |
| `UserBadges` | `BadgeId` | `MasterBadges`| `Id`| `CASCADE` | Relasi user badge terhapus jika master badge dihapus |
| `DailyCheckIns` | `UserId` | `AspNetUsers`| `Id` | `CASCADE` | Catatan daily check-in terhapus bersamaan dengan user |
| `RewardClaims` | `UserId` | `AspNetUsers`| `Id` | `CASCADE` | Pengajuan klaim hadiah terhapus saat user dihapus |
| `RewardClaims` | `RewardItemId` | `RewardItems`| `Id` | `CASCADE` | Klaim terhapus jika item katalog dihapus |
| `RewardClaims` | `ProcessedByUserId`| `AspNetUsers`| `Id`| `SET NULL`| Jejak admin pemroses diset null jika akun admin dihapus |
| `AspNetUserRoles`| `UserId` | `AspNetUsers`| `Id`| `CASCADE` | Hubungan peran akun terhapus saat user dihapus |
| `AspNetUserRoles`| `RoleId` | `AspNetRoles`| `Id`| `CASCADE` | Hubungan peran akun terhapus saat role dihapus |
| `JsonHistories` | `TaskId` | `Tasks` | `Id` | `NO ACTION`| Riwayat JSON terkait tugas |
| `SqlHistories` | `TaskId` | `Tasks` | `Id` | `SET NULL` | Riwayat query SQL dilepas dari tugas |

---

### 3.4 Katalog Skema Tabel, Tipe Data & Atribut Kolom

Berikut adalah spesifikasi teknis lengkap dari seluruh 25 tabel pada skema basis data:

#### 1. Tabel `Companies`
Menyimpan data tenant perusahaan atau unit kerja.
- `Id` (INTEGER, PK, AutoIncrement, Not Null)
- `Name` (TEXT, Not Null, Max: 150)
- `Code` (TEXT, Nullable, Max: 50)
- `Description` (TEXT, Nullable, Max: 500)
- `CreatedAt` (TEXT / ISO-8601, Not Null)

#### 2. Tabel `AspNetUsers`
Menyimpan kredensial otentikasi akun, peran, dan profil pengguna sistem.
- `Id` (TEXT / GUID, PK, Not Null)
- `FullName` (TEXT, Not Null, Max: 150)
- `JobTitle` (TEXT, Not Null, Max: 100)
- `AvatarColor` (TEXT, Not Null, Max: 7, Default: `#6366F1`)
- `ProfilePictureUrl` (TEXT, Nullable, Max: 300)
- `CoverPictureUrl` (TEXT, Nullable, Max: 300)
- `CompanyId` (INTEGER, FK -> `Companies.Id`, Nullable)
- `IsApproved` (INTEGER / Boolean, Not Null, Default: 1)
- `ApprovedAt` (TEXT, Nullable)
- `ApprovedByUserId` (TEXT, Nullable)
- `RejectionReason` (TEXT, Nullable)
- `CreatedAt` (TEXT, Not Null)
- `UserName` (TEXT, Nullable, Max: 256)
- `NormalizedUserName` (TEXT, Nullable, Max: 256)
- `Email` (TEXT, Nullable, Max: 256)
- `NormalizedEmail` (TEXT, Nullable, Max: 256)
- `EmailConfirmed` (INTEGER, Not Null, Default: 0)
- `PasswordHash` (TEXT, Nullable)
- `SecurityStamp` (TEXT, Nullable)
- `ConcurrencyStamp` (TEXT, Nullable)
- `PhoneNumber` (TEXT, Nullable)
- `PhoneNumberConfirmed` (INTEGER, Not Null, Default: 0)
- `TwoFactorEnabled` (INTEGER, Not Null, Default: 0)
- `LockoutEnd` (TEXT, Nullable)
- `LockoutEnabled` (INTEGER, Not Null, Default: 1)
- `AccessFailedCount` (INTEGER, Not Null, Default: 0)

#### 3. Tabel `AspNetRoles` & `AspNetUserRoles`
- `AspNetRoles`: `Id` (TEXT, PK), `Name` (TEXT), `NormalizedName` (TEXT), `ConcurrencyStamp` (TEXT).
- `AspNetUserRoles`: `UserId` (TEXT, PK/FK), `RoleId` (TEXT, PK/FK).

#### 4. Tabel `Projects`
Menyimpan entitas proyek tempat pengelompokan tugas.
- `Id` (INTEGER, PK, AutoIncrement)
- `Name` (TEXT, Not Null, Max: 200)
- `Description` (TEXT, Nullable, Max: 1000)
- `Color` (TEXT, Not Null, Max: 7, Default: `#6366F1`)
- `Deadline` (TEXT / DateTime, Nullable)
- `Status` (INTEGER, Not Null, Enum: 0=Active, 1=Completed, 2=Archived)
- `CompanyId` (INTEGER, FK -> `Companies.Id`, Nullable)
- `ClientName` (TEXT, Nullable, Max: 200)
- `ProjectManagerId` (TEXT, FK -> `AspNetUsers.Id`, Nullable)
- `Budget` (REAL / Decimal, Not Null, Default: 0)
- `ActualCost` (REAL / Decimal, Not Null, Default: 0)
- `Tags` (TEXT, Nullable, Max: 500)
- `CreatedAt` (TEXT, Not Null)

#### 5. Tabel `Categories`
Menyimpan tag/divisi kategori tugas (Backend, Frontend, API, Database, dll.).
- `Id` (INTEGER, PK, AutoIncrement)
- `Name` (TEXT, Not Null, Max: 100)
- `Color` (TEXT, Not Null, Max: 7)
- `Description` (TEXT, Nullable, Max: 500)

#### 6. Tabel `Tasks`
Menyimpan seluruh data operasional tugas pekerjaan dan sub-tugas.
- `Id` (INTEGER, PK, AutoIncrement)
- `Title` (TEXT, Not Null, Max: 300)
- `Description` (TEXT, Nullable, Max: 2000)
- `Status` (INTEGER, Not Null, Enum: 0=Todo, 1=InProgress, 2=Done, 3=Overdue)
- `Priority` (INTEGER, Not Null, Enum: 0=Low, 1=Medium, 2=High, 3=Critical)
- `Progress` (INTEGER, Not Null, Range: 0-100)
- `ProjectId` (INTEGER, FK -> `Projects.Id`, Nullable)
- `CategoryId` (INTEGER, FK -> `Categories.Id`, Nullable)
- `CompanyId` (INTEGER, FK -> `Companies.Id`, Nullable)
- `AssignedToUserId` (TEXT, FK -> `AspNetUsers.Id`, Nullable)
- `ParentTaskId` (INTEGER, FK -> `Tasks.Id`, Self-referencing, Nullable)
- `Milestone` (TEXT, Nullable, Max: 100, Default: `Implementation`)
- `Obstacle` (TEXT, Nullable, Max: 4000)
- `Solution` (TEXT, Nullable, Max: 4000)
- `StartDate` (TEXT, Nullable)
- `DueDate` (TEXT, Nullable)
- `Tags` (TEXT, Nullable, JSON string array)
- `CreatedAt` (TEXT, Not Null)
- `UpdatedAt` (TEXT, Not Null)

#### 7. Tabel `Sessions`
Menyimpan sesi catatan jam kerja (timesheet) baik via live timer maupun manual.
- `Id` (INTEGER, PK, AutoIncrement)
- `TaskId` (INTEGER, FK -> `Tasks.Id`, Not Null)
- `UserId` (TEXT, FK -> `AspNetUsers.Id`, Nullable)
- `StartTime` (TEXT, Not Null)
- `EndTime` (TEXT, Nullable - `null` menandakan timer sedang aktif berjalan)
- `Duration` (INTEGER / Int64, Not Null, Satuan: Detik)
- `Notes` (TEXT, Nullable, Max: 1000)

#### 8. Tabel `Attendances`
Menyimpan absensi harian dan status permohonan izin/cuti.
- `Id` (INTEGER, PK, AutoIncrement)
- `UserId` (TEXT, FK -> `AspNetUsers.Id`, Not Null)
- `Date` (TEXT / Date, Not Null)
- `Type` (INTEGER, Enum: 1=Present, 2=Leave, 3=Sick, 4=Permission, 5=BusinessTrip, 6=Holiday)
- `WorkLocation` (INTEGER, Enum: 1=WFO, 2=WFH, 3=Dinas, 4=Remote)
- `ClockIn` (TEXT, Nullable)
- `ClockOut` (TEXT, Nullable)
- `TotalHours` (REAL / Double, Not Null, Default: 0.0)
- `LeaveReason` (TEXT, Nullable, Max: 200)
- `Notes` (TEXT, Nullable, Max: 1000)
- `Status` (INTEGER, Enum: 1=Approved, 2=Pending, 3=Rejected)
- `ApprovedByUserId` (TEXT, FK -> `AspNetUsers.Id`, Nullable)
- `CreatedAt` (TEXT, Not Null)
- `UpdatedAt` (TEXT, Not Null)

#### 9. Tabel `Notes`
Menyimpan catatan kerja kaya format HTML (WYSIWYG dev notes).
- `Id` (INTEGER, PK, AutoIncrement)
- `Title` (TEXT, Not Null, Max: 200)
- `ContentHtml` (TEXT, Not Null)
- `Category` (TEXT, Not Null, Max: 50, Default: `General`)
- `Color` (TEXT, Not Null, Max: 7, Default: `#6366F1`)
- `IsPinned` (INTEGER / Boolean, Not Null, Default: 0)
- `AuthorUserId` (TEXT, FK -> `AspNetUsers.Id`, Nullable)
- `TaskId` (INTEGER, FK -> `Tasks.Id`, Nullable)
- `CompanyId` (INTEGER, FK -> `Companies.Id`, Nullable)
- `CreatedAt` (TEXT, Not Null)
- `UpdatedAt` (TEXT, Not Null)

#### 10. Tabel `NoteAttachments`
Menyimpan metadata berkas fisik yang dilampirkan ke dalam catatan kerja.
- `Id` (INTEGER, PK, AutoIncrement)
- `NoteId` (INTEGER, FK -> `Notes.Id`, Not Null)
- `FileName` (TEXT, Not Null, Max: 255)
- `FilePath` (TEXT, Not Null, Max: 500)
- `FileSize` (INTEGER / Int64, Not Null, Satuan: Bytes)
- `ContentType` (TEXT, Nullable, Max: 100)
- `FileExtension` (TEXT, Nullable, Max: 20)
- `UploadedByUserId` (TEXT, FK -> `AspNetUsers.Id`, Nullable)
- `UploadedAt` (TEXT, Not Null)

#### 11. Tabel `MasterBadges` & `UserBadges`
- `MasterBadges`: `Id` (INTEGER, PK), `Code` (TEXT, Max: 50), `Name` (TEXT, Max: 100), `Description` (TEXT, Max: 255), `Category` (TEXT, Max: 50), `Icon` (TEXT, Max: 100), `Color` (TEXT, Max: 50), `Points` (INTEGER), `Rarity` (INTEGER: 1=Common, 2=Rare, 3=Epic, 4=Legendary), `TriggerType` (INTEGER), `TriggerThreshold` (INTEGER), `IsActive` (INTEGER), `OrderIndex` (INTEGER), `CreatedAt` (TEXT).
- `UserBadges`: `Id` (INTEGER, PK), `UserId` (TEXT, FK), `BadgeId` (INTEGER, FK), `UnlockedAt` (TEXT), `IsFeatured` (INTEGER), `AwardedBy` (TEXT, Nullable).

#### 12. Tabel Master Referensi (`MasterPriorities`, `MasterStatuses`, `MasterMilestones`)
- `MasterPriorities`: `Id` (INTEGER, PK), `Name` (TEXT), `Color` (TEXT), `Icon` (TEXT), `OrderIndex` (INTEGER), `Description` (TEXT), `IsDefault` (INTEGER).
- `MasterStatuses`: `Id` (INTEGER, PK), `Name` (TEXT), `Color` (TEXT), `IsDoneState` (INTEGER), `OrderIndex` (INTEGER), `Description` (TEXT), `IsDefault` (INTEGER).
- `MasterMilestones`: `Id` (INTEGER, PK), `Name` (TEXT), `Phase` (TEXT), `Color` (TEXT), `Icon` (TEXT), `OrderIndex` (INTEGER), `Description` (TEXT), `IsDefault` (INTEGER).

#### 13. Tabel `SystemSettings`
Menyimpan pasangan Key-Value konfigurasi global aplikasi.
- `Key` (TEXT, PK, Max: 100)
- `Value` (TEXT, Not Null)
- `Description` (TEXT, Nullable, Max: 250)
- `UpdatedAt` (TEXT, Not Null)

#### 14. Tabel `EmailTemplates`
Menyimpan template email event dinamis berbasis HTML.
- `Id` (INTEGER, PK, AutoIncrement)
- `EventCode` (TEXT, Not Null, Max: 100)
- `EventName` (TEXT, Not Null, Max: 200)
- `Category` (TEXT, Nullable, Max: 50)
- `Subject` (TEXT, Not Null, Max: 300)
- `BodyHtml` (TEXT, Not Null)
- `AvailableVariables` (TEXT, Nullable, Max: 1000)
- `IsActive` (INTEGER, Not Null, Default: 1)
- `CreatedAt` (TEXT, Not Null)
- `UpdatedAt` (TEXT, Not Null)
- `UpdatedByUserId` (TEXT, Nullable)

#### 15. Tabel Logging & Tooling (`AuditLogs`, `ImportLogs`, `JsonHistories`, `SqlHistories`)
- `AuditLogs`: `Id` (INTEGER, PK), `UserId` (TEXT), `UserEmail` (TEXT), `UserName` (TEXT), `ControllerName` (TEXT), `ActionName` (TEXT), `HttpMethod` (TEXT), `Path` (TEXT), `QueryString` (TEXT), `IpAddress` (TEXT), `StatusCode` (INTEGER), `DurationMs` (INTEGER), `Timestamp` (TEXT), `Details` (TEXT).
- `ImportLogs`: `Id` (INTEGER, PK), `FileName` (TEXT), `TotalRows` (INTEGER), `SuccessRows` (INTEGER), `FailedRows` (INTEGER), `Errors` (TEXT), `ImportedAt` (TEXT), `ImportedBy` (TEXT).
- `JsonHistories`: `Id` (INTEGER, PK), `Name` (TEXT), `Content` (TEXT), `TaskId` (INTEGER, FK), `CreatedAt` (TEXT).
- `SqlHistories`: `Id` (INTEGER, PK), `Name` (TEXT), `Content` (TEXT), `Dialect` (TEXT), `TaskId` (INTEGER, FK), `CreatedAt` (TEXT).

#### 16. Tabel Gamifikasi Hadiah & Daily Check-In (`DailyCheckIns`, `RewardItems`, `RewardClaims`)
- `DailyCheckIns`:
  - `Id` (INTEGER, PK, AutoIncrement)
  - `UserId` (TEXT, FK -> `AspNetUsers.Id`, Not Null)
  - `CheckInDate` (TEXT / DateOnly `yyyy-MM-dd`, Not Null)
  - `CheckInTime` (TEXT / DateTime, Not Null)
  - `PointsEarned` (INTEGER, Not Null, Default: 10)
  - `StreakDay` (INTEGER, Not Null, Default: 1)
  - `IsMonthlyMilestone` (INTEGER / Boolean, Not Null, Default: 0)
  - `Notes` (TEXT, Nullable, Max: 255)
- `RewardItems`:
  - `Id` (INTEGER, PK, AutoIncrement)
  - `Name` (TEXT, Not Null, Max: 150)
  - `Description` (TEXT, Nullable, Max: 500)
  - `PointCost` (INTEGER, Not Null, Default: 100)
  - `Stock` (INTEGER, Not Null, Default: 0)
  - `Category` (TEXT, Not Null, Max: 50, Default: `Voucher`)
  - `Icon` (TEXT, Not Null, Max: 50, Default: `fas fa-gift`)
  - `Color` (TEXT, Not Null, Max: 30, Default: `#6366f1`)
  - `IsActive` (INTEGER / Boolean, Not Null, Default: 1)
  - `IsMonthlyMilestoneReward` (INTEGER / Boolean, Not Null, Default: 0)
  - `OrderIndex` (INTEGER, Not Null, Default: 0)
- `RewardClaims`:
  - `Id` (INTEGER, PK, AutoIncrement)
  - `UserId` (TEXT, FK -> `AspNetUsers.Id`, Not Null)
  - `RewardItemId` (INTEGER, FK -> `RewardItems.Id`, Not Null)
  - `PointsSpent` (INTEGER, Not Null)
  - `PointValueSnapshot` (REAL / Decimal, Not Null, Snapshot kurs per poin, e.g. Rp 100)
  - `RupiahEquivalent` (REAL / Decimal, Not Null, e.g. Rp 25.000)
  - `Status` (INTEGER / Enum: 0=Pending, 1=Approved, 2=Rejected, 3=Delivered)
  - `UserNotes` (TEXT, Nullable, Max: 500)
  - `AdminNotes` (TEXT, Nullable, Max: 500)
  - `ClaimedAt` (TEXT / DateTime, Not Null)
  - `ProcessedAt` (TEXT / DateTime, Nullable)
  - `ProcessedByUserId` (TEXT, FK -> `AspNetUsers.Id`, Nullable)
- `Clients` (`clients`):
  - `Id` (`id`, INTEGER / SERIAL, PK, AutoIncrement)
  - `Name` (`name`, VARCHAR(200), Not Null)
  - `Code` (`code`, VARCHAR(50), Nullable)
  - `Email` (`email`, VARCHAR(200), Nullable)
  - `Phone` (`phone`, VARCHAR(50), Nullable)
  - `ContactPerson` (`contact_person`, VARCHAR(150), Nullable)
  - `Address` (`address`, TEXT, Nullable)
  - `TaxId` (`tax_id`, VARCHAR(100), Nullable)
  - `Notes` (`notes`, TEXT, Nullable)
  - `IsActive` (`is_active`, BOOLEAN, Not Null, Default: `true`)
  - `CompanyId` (`company_id`, INTEGER, FK -> `companies.id`, Nullable)
  - `SourceCompanyId` (`source_company_id`, INTEGER, FK -> `companies.id`, Nullable)
  - `CreatedAt` (`created_at`, TIMESTAMPTZ, Not Null)
  - `UpdatedAt` (`updated_at`, TIMESTAMPTZ, Not Null)
- `Invoices` (`invoices` - Pembaruan Relasi Klien):
  - `ClientId` (`client_id`, INTEGER, FK -> `clients.id` ON DELETE SET NULL, Nullable) — menghubungkan invoice ke entitas Master Data Client yang dipilih dari tabel `clients` atau hasil sinkronisasi tabel `companies`.
- `InvoicePayments` (`invoice_payments`):
  - `Id` (`id`, INTEGER / SERIAL, PK, AutoIncrement)
  - `PaymentNumber` (`payment_number`, VARCHAR(50), Not Null) — nomor bukti transaksi pembayaran unik (`PAY-yyyyMMdd-XXXX`)
  - `InvoiceId` (`invoice_id`, INTEGER, FK -> `invoices.id` ON DELETE SET NULL, Nullable)
  - `ClientId` (`client_id`, INTEGER, FK -> `clients.id` ON DELETE SET NULL, Nullable)
  - `CompanyId` (`company_id`, INTEGER, FK -> `companies.id` ON DELETE SET NULL, Nullable)
  - `PaymentDate` (`payment_date`, TIMESTAMPTZ, Not Null)
  - `Amount` (`amount`, NUMERIC(18,2), Not Null)
  - `PaymentMethod` (`payment_method`, VARCHAR(50), Not Null, e.g. `CASH`, `BANK TRANSFER`, `CREDIT`, `OTHERS`)
  - `Notes` (`notes`, VARCHAR(1500), Nullable)
  - `CreatedAt` (`created_at`, TIMESTAMPTZ, Not Null)
  - `CreatedBy` (`created_by`, VARCHAR(150), Nullable)

---

### 3.5 Contoh Data Representatif (Sample Data Nyata per Tabel)

Berikut disajikan baris data riil (*actual record sample*) yang bersumber langsung dari basis data aktif `trackerkerja.db`:

#### Sample 1: `Companies`
```json
{
  "Id": 1,
  "Name": "PT Elistec Teknologi",
  "Code": "ELISTEC",
  "Description": "Tim Inti Pengembangan Sistem TrackerKerja",
  "CreatedAt": "2026-09-17 20:46:20.2801567"
}
```

#### Sample 2: `AspNetUsers`
```json
{
  "Id": "5e5f22d2-b7a6-4af1-b85c-564a52655b75",
  "FullName": "Administrator Pro",
  "JobTitle": "Lead System Architect",
  "AvatarColor": "#6366F1",
  "CreatedAt": "2026-09-01 14:36:30.0715648",
  "UserName": "admin@trackerkerja.com",
  "NormalizedUserName": "ADMIN@TRACKERKERJA.COM",
  "Email": "admin@trackerkerja.com",
  "NormalizedEmail": "ADMIN@TRACKERKERJA.COM",
  "EmailConfirmed": 1,
  "CompanyId": 1,
  "IsApproved": 1,
  "ProfilePictureUrl": null,
  "CoverPictureUrl": null
}
```

#### Sample 3: `Projects`
```json
{
  "Id": 4,
  "Name": "Integrasi TCES TICS",
  "Description": "Modul integrasi pertukaran polis dan klaim eksternal",
  "Color": "#ef4444",
  "Deadline": "2026-10-31 00:00:00",
  "Status": 0,
  "CreatedAt": "2026-09-02 08:15:30.9323217",
  "CompanyId": 1
}
```

#### Sample 4: `Tasks`
```json
{
  "Id": 422,
  "Title": "perancangan solusi integrasi TCES - TCIS",
  "Description": "Penyusunan arsitektur transmisi data polis kendaraan",
  "Status": 1,
  "Priority": 1,
  "Progress": 50,
  "ProjectId": 4,
  "CategoryId": 1,
  "CompanyId": 1,
  "AssignedToUserId": "5e5f22d2-b7a6-4af1-b85c-564a52655b75",
  "ParentTaskId": null,
  "Milestone": "Implementation",
  "Obstacle": null,
  "Solution": null,
  "CreatedAt": "2026-09-21 23:33:45.7460292",
  "UpdatedAt": "2026-09-21 23:33:45.7486463"
}
```

#### Sample 5: `Sessions`
```json
{
  "Id": 30,
  "TaskId": 422,
  "UserId": "5e5f22d2-b7a6-4af1-b85c-564a52655b75",
  "StartTime": "2026-09-10 08:00:00",
  "EndTime": "2026-09-10 12:00:00",
  "Duration": 14400,
  "Notes": "Penyusunan kamus data field JSON mapping"
}
```

#### Sample 6: `Attendances`
```json
{
  "Id": 1,
  "UserId": "5e5f22d2-b7a6-4af1-b85c-564a52655b75",
  "Date": "2026-09-07 00:00:00",
  "Type": 1,
  "WorkLocation": 1,
  "ClockIn": "2026-09-07 08:15:00",
  "ClockOut": "2026-09-07 17:20:00",
  "TotalHours": 9.08,
  "LeaveReason": null,
  "Notes": "Hadir tepat waktu di kantor pusat",
  "Status": 1,
  "ApprovedByUserId": null,
  "CreatedAt": "2026-09-07 00:00:00",
  "UpdatedAt": "2026-09-07 00:00:00"
}
```

#### Sample 7: `Notes` & `NoteAttachments`
```json
{
  "Note": {
    "Id": 7,
    "Title": "Terdapat penambahan baru untuk payload TCES terkait TRIDE dan TDRIVE",
    "ContentHtml": "<p>Terdapat penambahan baru untuk payload TCES terkait TRIDE dan TDRIVE untuk informasi mapping detail kendaraan</p>",
    "Category": "General",
    "Color": "#ef4444",
    "IsPinned": 0,
    "AuthorUserId": "5e5f22d2-b7a6-4af1-b85c-564a52655b75",
    "TaskId": 422,
    "CompanyId": 1,
    "CreatedAt": "2026-09-07 02:21:54.5644835"
  },
  "Attachment": {
    "Id": 1,
    "NoteId": 7,
    "FileName": "Dokumentasi Diskusi IT ERP Tugu & Manage Service TCES - 20260907.pdf",
    "FilePath": "/uploads/notes/admin/20260908_080307_Dokumentasi_TCES.pdf",
    "FileSize": 326125,
    "ContentType": "application/pdf",
    "FileExtension": ".pdf",
    "UploadedAt": "2026-09-08 08:03:07.3317998"
  }
}
```

#### Sample 8: `MasterBadges` & `UserBadges`
```json
{
  "MasterBadge": {
    "Id": 1,
    "Code": "TASK_FIRST",
    "Name": "Awalan Nih Bos! 🐾",
    "Description": "Pecah telur! Berhasil nyelesaiin task perdana kamu tanpa drama.",
    "Category": "Tasks",
    "Icon": "fa-solid fa-paw",
    "Color": "#10B981",
    "Points": 50,
    "Rarity": 1,
    "TriggerType": 1,
    "TriggerThreshold": 1,
    "IsActive": 1
  },
  "UserBadge": {
    "Id": 1,
    "UserId": "5e5f22d2-b7a6-4af1-b85c-564a52655b75",
    "BadgeId": 1,
    "UnlockedAt": "2026-09-04 04:08:22.5741729",
    "IsFeatured": 0,
    "AwardedBy": null
  }
}
```

#### Sample 9: `SystemSettings`
```json
{
  "Key": "GlobalBaseUrl",
  "Value": "https://tracker.saidilmuna.space",
  "Description": "Global Base URL untuk integrasi REST API, Swagger, dan Webhook",
  "UpdatedAt": "2026-09-02 13:13:41.2101107"
}
```

#### Sample 10: `EmailTemplates`
```json
{
  "Id": 1,
  "EventCode": "USER_REGISTERED",
  "EventName": "Pendaftaran Akun Baru (Menunggu Approval)",
  "Category": "Account",
  "Subject": "[{AppName}] Pendaftaran Akun Berhasil — Menunggu Persetujuan Administrator",
  "BodyHtml": "<div style=\"font-family:'Inter',sans-serif;max-width:600px;margin:0 auto;padding:24px;\"><h2>Pendaftaran Berhasil!</h2><p>Halo <strong>{FullName}</strong>, akun Anda sedang menunggu persetujuan Administrator.</p></div>",
  "AvailableVariables": "{FullName}, {Email}, {JobTitle}, {CompanyName}, {AppName}, {AppUrl}, {ActionUrl}, {CurrentYear}",
  "IsActive": 1
}
```

#### Sample 11: `AuditLogs`
```json
{
  "Id": 58,
  "UserId": "5e5f22d2-b7a6-4af1-b85c-564a52655b75",
  "UserEmail": "admin@trackerkerja.com",
  "UserName": "admin@trackerkerja.com",
  "ControllerName": "Configuration",
  "ActionName": "ResetDatabase",
  "HttpMethod": "POST",
  "Path": "/Configuration/ResetDatabase",
  "QueryString": null,
  "IpAddress": "104.28.28.44",
  "StatusCode": 200,
  "DurationMs": 76,
  "Timestamp": "2026-09-01 14:52:47.3586156"
}
```

#### Sample 12: `DailyCheckIns`
```json
{
  "Id": 1,
  "UserId": "5e5f22d2-b7a6-4af1-b85c-564a52655b75",
  "CheckInDate": "2026-09-28",
  "CheckInTime": "2026-09-28 08:30:15",
  "PointsEarned": 10,
  "StreakDay": 5,
  "IsMonthlyMilestone": 0,
  "Notes": "Daily check-in via web"
}
```

#### Sample 13: `RewardItems`
```json
{
  "Id": 1,
  "Name": "Kopi Kekinian Kenangan / Fore",
  "Description": "Voucher kopi favorit buat naikin mood ngoding atau kerja kamu hari ini.",
  "PointCost": 250,
  "Stock": 50,
  "Category": "Voucher",
  "Icon": "fas fa-coffee",
  "Color": "#d97706",
  "IsActive": 1,
  "IsMonthlyMilestoneReward": 0,
  "OrderIndex": 1
}
```

#### Sample 14: `RewardClaims`
```json
{
  "Id": 1,
  "UserId": "5e5f22d2-b7a6-4af1-b85c-564a52655b75",
  "RewardItemId": 1,
  "PointsSpent": 250,
  "PointValueSnapshot": 100.0,
  "RupiahEquivalent": 25000.0,
  "Status": 0,
  "UserNotes": "Mohon dikirim ke email kantor ya min, thanks!",
  "AdminNotes": null,
  "ClaimedAt": "2026-09-28 11:20:00",
  "ProcessedAt": null,
  "ProcessedByUserId": null
}
```

---

### 3.6 Strategi Indeks, Integritas Data & Konkurensi WAL

Untuk menjamin latensi kueri yang rendah di bawah beban operasi data yang masif:
1. **Indeks Komposit Kunci Presensi**:
   ```csharp
   modelBuilder.Entity<AttendanceRecord>(b =>
   {
       b.HasIndex(a => new { a.UserId, a.Date });
   });
   ```
   Indeks komposit ini menjamin pencarian presensi hari ini (`UserId == uid && Date == today`) dieksekusi secara instan $O(\log n)$ tanpa *full table scan*.
2. **Indeks Kunci Asing Otomatis**:
   Seluruh relasi FK (`ProjectId`, `CategoryId`, `CompanyId`, `AssignedToUserId`, `ParentTaskId`, `TaskId`, `NoteId`, `BadgeId`) diindeks oleh SQLite guna mempercepat operasi `JOIN`, `.Include()`, dan validasi integritas *cascade*.
3. **Konkurensi WAL Mode**:
   Koneksi SQLite diaktifkan dengan pragmas:
   ```sql
   PRAGMA journal_mode = WAL;
   PRAGMA synchronous = NORMAL;
   PRAGMA foreign_keys = ON;
   PRAGMA busy_timeout = 5000;
   ```
   Konfigurasi ini memastikan waktu tunggu transaksi hingga 5.000 ms sebelum melemparkan *database is locked*, mengeliminasi *deadlock* pada penulisan konkuren.

---

## 4. STANDAR KEAMANAN AKSES DATA & TRANSAKSI

### 4.1 Transaksi Atomik Multi-Tabel (`IDbContextTransaction`)
Untuk alur kerja kompleks yang melibatkan mutasi lebih dari satu tabel (contoh: Sinkronisasi Multi-Instance, Penyatuan Form Edit Tugas dan Sesi Baru, serta Penghapusan Akun Permanen), eksekusi dibungkus dalam blok transaksi atomik eksplisit:
```csharp
using var transaction = await _db.Database.BeginTransactionAsync();
try
{
    // 1. Eksekusi mutasi entitas utama
    // 2. Eksekusi entitas turunan
    await _db.SaveChangesAsync();
    await transaction.CommitAsync();
}
catch (Exception)
{
    await transaction.RollbackAsync();
    throw;
}
```

### 4.2 Proteksi SQL Injection & Parameterized LINQ
1. Seluruh kueri dinamis yang dibentuk melalui Entity Framework Core secara otomatis dikonversi menjadi *parameterized query* di level mesin SQLite (`@p0`, `@p1`).
2. Pada fitur eksekusi skrip sinkronisasi atau pemulihan database, parser melakukan sanitasi perintah berbahaya dan memvalidasi tipe sintaks sebelum diteruskan ke `ExecuteSqlRawAsync`.

### 4.3 Isolasi Multi-Tenancy Berbasis `CompanyId` & Registrasi Kode Perusahaan

Sistem menerapkan arsitektur isolasi multi-tenant yang ketat dengan privasi *Zero-Knowledge* pada registrasi:

1. **Registrasi Akun Berbasis Kode Perusahaan (Zero-Knowledge Corporate Registration)**:
   - Pada halaman publik `/Account/Register`, sistem **tidak menyediakan dropdown atau daftar nama perusahaan yang sudah terdaftar** untuk mencegah kebocoran informasi nama klien/organisasi ke pihak eksternal (*tenant enumeration prevention*).
   - Pengguna memilih salah satu dari dua opsi registrasi:
     - **Masukkan Kode Perusahaan (`CompanyOption = "existing"`)**:
       Pengguna wajib menginput kode perusahaan yang sah (`ExistingCompanyCode`, otomatis dikonversi ke uppercase). Sistem memverifikasi keberadaan kode:
       ```csharp
       var codeClean = model.ExistingCompanyCode.Trim().ToUpper();
       var existingCompany = await _db.Companies.FirstOrDefaultAsync(c => c.Code != null && c.Code.ToUpper() == codeClean);
       if (existingCompany == null)
       {
           ModelState.AddModelError("ExistingCompanyCode", "Kode perusahaan tidak ditemukan.");
           return View(model);
       }
       targetCompanyId = existingCompany.Id;
       ```
     - **Daftarkan Perusahaan Baru (`CompanyOption = "new"`)**:
       Pengguna mendaftarkan unit/perusahaan baru dengan menginput Nama Perusahaan (`NewCompanyName`) dan Kode Perusahaan Unik (`NewCompanyCode`, minimal 3 karakter alfanumerik uppercase). Sistem memvalidasi keunikan kode agar tidak terjadi tumpang tindih tenant:
       ```csharp
       var codeClean = model.NewCompanyCode.Trim().ToUpper();
       var duplicate = await _db.Companies.AnyAsync(c => c.Code != null && c.Code.ToUpper() == codeClean);
       if (duplicate)
       {
           ModelState.AddModelError("NewCompanyCode", "Kode perusahaan ini sudah terdaftar.");
           return View(model);
       }
       var newCompany = new Company { Name = model.NewCompanyName.Trim(), Code = codeClean, CreatedAt = DateTimeHelper.Now };
       _db.Companies.Add(newCompany);
       await _db.SaveChangesAsync();
       targetCompanyId = newCompany.Id;
       ```

2. **Isolasi Query Data (Strict Data Scoping)**:
   Setiap request yang dieksekusi oleh pengguna non-Admin secara ketat dibatasi oleh filter klausa LINQ:
   ```csharp
   if (!User.IsInRole("Admin"))
   {
       query = query.Where(x => x.CompanyId == currentUser.CompanyId);
   }
   else if (companyId.HasValue)
   {
       query = query.Where(x => x.CompanyId == companyId.Value);
   }
   ```
   Hal ini mencegah celah kebocoran data antar perusahaan (*cross-tenant data leakage*) baik pada antarmuka web Razor maupun endpoint RESTful API.

3. **Otorisasi Penuh Administrator & Indikator Topbar**:
   - Administrator sistem memiliki hak akses global lintas tenant, dengan pemilih filter `companyId` pada modul Proyek, Tugas, dan Anggota Tim.
   - Bilah navigasi atas (Navbar Topbar) menampilkan badge identitas perusahaan aktif: `[KODE] Nama Perusahaan` untuk member reguler, atau `[ADMIN] Semua Tim / Perusahaan` untuk Administrator.

### 4.4 Keamanan File Upload & MIME Whitelisting
Pada modul `NoteController` dan `NotesApiController`:
- Ekstensi file divalidasi terhadap daftar putih (*whitelisted extensions*): `.pdf`, `.doc`, `.docx`, `.xls`, `.xlsx`, `.csv`, `.jpg`, `.jpeg`, `.png`, `.webp`, `.zip`, `.txt`.
- Nama file fisik disanitasi dan diganti dengan pola aman ber-hash: `{timestamp}_{hash}_{sanitizedOriginalName}` untuk mencegah *path traversal attacks* (`../../`).
- Berkas disimpan di luar root eksekusi skrip server dan disajikan sebagai berkas statis terproteksi atau melalui controller unduhan aman.

### 4.5 Arsitektur & Spesifikasi Teknis Modul Pengumuman (Announcement Module)
Modul pengumuman dirancang dengan pemisahan peran yang tegas (*Admin CRUD vs User-Facing Popup Modal*) dan koordinasi siklus antrean event (*Event-Driven Anti-Overlap Sequencing*):

1. **Skema Tabel Basis Data (`Announcements`)**:
   ```sql
   CREATE TABLE IF NOT EXISTS Announcements (
       Id INTEGER PRIMARY KEY AUTOINCREMENT,
       Title TEXT NOT NULL,
       Content TEXT NOT NULL,
       AnnouncementDate TEXT NOT NULL,
       EndDate TEXT NOT NULL,
       Status TEXT NOT NULL DEFAULT 'Pengumuman Umum',
       IsActive INTEGER NOT NULL DEFAULT 1,
       CreatedByUserId TEXT NULL,
       CreatedAt TEXT NOT NULL,
       UpdatedAt TEXT NOT NULL,
       FOREIGN KEY (CreatedByUserId) REFERENCES AspNetUsers(Id) ON DELETE SET NULL
   );
   CREATE INDEX IF NOT EXISTS IX_Announcements_Dates_Active 
   ON Announcements (IsActive, AnnouncementDate, EndDate);
   ```

2. **Daftar Endpoint Kontroler (`AnnouncementController`)**:
   - `GET /Announcement` — Halaman index manajemen pengumuman Admin (`[Authorize(Roles = "Admin")]`).
   - `GET /Announcement/Create` & `POST /Announcement/Create` — Form penambahan pengumuman baru dengan validasi tanggal (`EndDate >= AnnouncementDate`) dan audit logging.
   - `GET /Announcement/Edit/{id}` & `POST /Announcement/Edit/{id}` — Form pembaruan data pengumuman.
   - `POST /Announcement/Delete/{id}` — Penghapusan pengumuman dengan konfirmasi SweetAlert.
   - `POST /Announcement/ToggleActive/{id}` — Toggle AJAX untuk status aktif/nonaktif pengumuman secara instan.
   - `GET /Announcement/GetActiveAnnouncements` — Endpoint publik terotentikasi (`[AllowAnonymous]`) mengembalikan JSON pengumuman aktif dalam rentang `AnnouncementDate <= today <= EndDate` dengan prioritas *"Informasi Penting"* teratas.

3. **Mekanisme Anti-Overlap Sequencing dengan Panduan**:
   - Skrip `_AnnouncementModal.cshtml` dan `onboarding-tour.js` beroperasi secara terkoordinasi:
     - Jika panduan aktif (`#onboardingWelcomeModal.classList.contains('active')`, `OnboardingTour.isActive`, atau modal panduan pengguna `userGuideModal` tidak hidden), pengumuman **TIDAK DITAMPILKAN**.
     - Begitu fungsi `closeWelcomeModal()`, `endTour()`, atau `closeUserGuideModal()` dieksekusi, sistem memicu event global `window.dispatchEvent(new CustomEvent('wtp:panduan_closed'))` disertai pengawasan mutasi DOM (`MutationObserver`).
     - Handler event menangkap penutupan tersebut dan memunculkan modal pengumuman secara tertib dengan transisi fade-in 350ms.
   - Preferensi penutupan *"Jangan tampilkan lagi"* disimpan di `localStorage.setItem('wtp_announcement_dismissed_' + id, 'true')` per item ID pengumuman.

---

## 5. KESIMPULAN

Dokumen TSD ini menjadi acuan teknis definitif bagi arsitektur sistem, pengembangan antarmuka, pembuatan integrasi API eksternal, serta pemeliharaan skema basis data **Work Tracker Pro (TrackerKerja) v3.7**. Seluruh tim teknis wajib mematuhi standar penamaan prosedur, struktur relasional tabel, dan konvensi otorisasi yang telah dijabarkan di atas.


---

## Lampiran A: Pembaruan Teknis v4.6 (10 Desember 2026)

### A.1 Preferensi Notifikasi (Notification Preferences)
- **Entitas**: `UserNotificationPreference` (`Id`, `UserId`, `Key`, `IsEnabled`, `UpdatedAt`) → tabel `user_notification_preferences`, indeks unik `(user_id, key)`, FK `user_id → asp_net_users(id)` `ON DELETE CASCADE`. Tabel dibuat lazy (`CREATE TABLE IF NOT EXISTS`, PostgreSQL & SQLite) oleh `NotificationPreferenceHelper.EnsureSchemaAsync`.
- **Kunci preferensi**: `task-assignment`, `deadline-reminder`, `announcement-modal`, `security-alerts`. Tidak ada baris = aktif (default).
- **Endpoint** (`ProfileController`, `[Authorize]`):

| Method | Route | Deskripsi |
| :--- | :--- | :--- |
| `GET` | `/api/profile/notification-preferences` | Mengembalikan `{ success, data: { key: bool } }` untuk 4 kunci. |
| `PUT` | `/api/profile/notification-preferences` | Body `{ "preferences": { "task-assignment": false } }`; kunci tidak dikenal → `400`; upsert per kunci. |

- **Pemetaan kategori → kunci** (`NotificationPreferenceHelper.KeyForCategory`): `Task`/`Project` → `task-assignment`; `Deadline`/`Reminder` → `deadline-reminder`; `Announcement` → `announcement-modal`; `Security` → `security-alerts`; kategori lain tidak dapat dinonaktifkan.
- **Enforcement**:
  - `NotificationService.SendNotificationAsync`: bila preferensi nonaktif, tidak menyimpan dan tidak mengirim SignalR; mengembalikan `NotificationDto` dengan `Id = 0`.
  - `NotificationService.BroadcastCompanyAsync`: penerima yang menonaktifkan kategori terkait dikeluarkan; push SignalR dikirim hanya ke pengguna yang aktif (`Clients.Users(...)`).
  - `AnnouncementsController.GetActiveAnnouncements` (`GET /api/announcements/active`): mengembalikan daftar kosong bila `announcement-modal` nonaktif.
  - `AuthController.Login`: mengirim notifikasi kategori `Security` (login berhasil & percobaan gagal) melalui `INotificationService` opsional; kegagalan pengiriman tidak menggagalkan login.
  - `DeadlineReminderService : BackgroundService` (terdaftar di `Program.cs`): interval 30 menit, memindai tugas `DueDate` ∈ (sekarang, +24 jam], status ≠ Done, memiliki PIC & `CompanyId`; deduplikasi berdasarkan `ActionUrl = /tasks?deadline={id}` dalam 48 jam.
- **Catatan sinkronisasi**: tabel `user_notification_preferences` belum termasuk dalam ekspor/sinkronisasi (preferensi tidak ikut terbawa saat restore).

### A.2 Perbandingan Jumlah Data Pra-Sinkronisasi
- **Endpoint**: `POST /api/sync/compare` (`[Authorize]`, hanya Administrator). Body `SyncCompareRequest { HostUrl, ApiKey, AllowUntrustedSsl }`.
- **Implementasi**: `ISyncService.CompareWithHostAsync` → `PingRemoteHostAsync` (host, `GET /api/sync/ping`) + `GetLocalPingInfoAsync` (lokal) → `SyncCompareResult.Create(local, host)`.
- **Respons** `SyncCompareResult`: `Local`, `Host` (`SyncPingResponse`), `Rows[]` (`SyncCountRowDto`: `Key`, `Label`, `Local`, `Host`, `Difference`, `Status`), `HasDifferences`, `LocalTotal`, `HostTotal`, `PushRisks[]` (host > lokal), `PullRisks[]` (lokal > host), `ComparedAt`.
- **Frontend**: `configuration/page.tsx` — tombol Push/Pull memanggil `startSyncWithCompare(direction)`, dialog perbandingan tampil, dan `pushMutation`/`pullMutation` hanya dijalankan setelah konfirmasi pengguna. Bila compare gagal, sinkronisasi tidak dijalankan.
- **Batasan**: perbandingan jumlah baris (bukan isi); konfirmasi bersifat UI (endpoint `push`/`pull` tidak menolak panggilan langsung).

### A.3 Durasi Tugas Sesuai Jam Kerja & Jadwal Presensi
- Pengaturan sistem: kunci `WorkScheduleHelper.AlignWithWorkingHoursKey` (checkbox *Sesuaikan dengan waktu kerja*), di-seed oleh `SettingsController` bila belum ada.
- `CreateTaskRequest` memuat `DurationMinutes` & `ManualSessionDurationMinutes` (opsional); `AddTaskDurationRequest` untuk menambah durasi pada tugas yang ada. Penempatan waktu memakai `WorkScheduleHelper.GetUserWorkScheduleAsync`.
- `AttendancesController`: `GET /api/attendances/work-schedule` (jadwal pengguna; default 08:00–17:00 dengan opsi `RandomizeEnabled` & `RandomizeRangeMinutes`); `GetTodayStatus` membangun clock-in/out otomatis melalui `WorkScheduleHelper.BuildAttendanceTimes`. Pengguna dapat mengubah jadwal di `/attendance`.

### A.4 Impor Excel & Rekonsiliasi (`TaskExcelImportService`)
- DTO baru/diperluas (`TaskImportDtos.cs`): `ImportDiscrepancyItemDto`; `TaskImportRowDto` (`IsDuplicateInFile`, `DuplicateOfRowIndex`, `SheetName`, `ExcelRowNumber`); `TaskImportPreviewDto` (`DuplicateInFileCount`, `SkippedEmptyRowsCount`, `ProcessedSheets`, `IgnoredSheets`); `TaskImportResultDto` (`TotalCreated`, `TotalDuplicatesInFile`, `TotalSkipped`, `Discrepancies`).
- Pencocokan tugas existing: kunci `(proyek, judul ternormalisasi, PIC)`; tugas berjudul sama di proyek berbeda tidak lagi saling menimpa; bila PIC tidak ditentukan, pencocokan terbatas pada proyek yang sama.

### A.5 Dashboard Project Manager
- `DashboardController.IsProjectManagerAsync` (flag tenant, klaim role JWT, role DB `r-pm`, `JobTitle`, `Projects.ProjectManagerId`).
- `GetProductivityChart`: `canViewTeam = isAdmin || isProjectManager`; `byTeam` memuat seluruh anggota yang memiliki tugas meski hanya sebagian yang memiliki sesi kerja.

### A.6 Profil, Riwayat Karir & Skill
- `PUT /api/profile/details`: `UserCareerItemRequest.Position` opsional; `Careers`/`Skills` nullable (nilai `null` mempertahankan data lama).
- `ProfileController.EnsureProfileSchemaAsync`: DDL dipecah per statement (`ADD COLUMN IF NOT EXISTS`), sinkronisasi sequence PostgreSQL (`setval`) untuk `user_careers` & `user_skills`, serta retry `SaveChangesAsync` setelah resync sequence.

### A.7 Ekspor/Impor & Lain-lain
- Ekspor ZIP/SQL mencakup seluruh tabel (tambahan `invoice_payments`, `master_item_categories`) kecuali audit trail.
- Impor paket ZIP dijalankan sebagai background process (`POST /api/sync/import-package?background=true`) dengan status pada `GET /api/sync/import-status` & `POST /api/sync/import-status/dismiss`; UI menampilkan toast progres persisten (`floating-sync-import-bar`).
- Endpoint duplikasi tugas: `GET /api/tasks/duplicates`, `POST /api/tasks/duplicates/cleanup`; UI menambahkan tombol *Cek Duplikasi*.
- Kanban memakai token warna tema (`card-surface-area`, `card-border`, `text-primary`) menggantikan kelas tidak valid.
- **Pengujian**: 374 unit test backend lulus; `tsc --noEmit` frontend tanpa error.

---

## Lampiran B: Pembaruan Teknis v4.7 (14 Desember 2026)

### B.1 Kolaborasi & Sharing Proyek Lintas Perusahaan (`ProjectsController`)
- **DTO Baru (`ProjectDtos.cs`)**:
  - `ShareTargetUserDto(Id, FullName, Email, JobTitle, IsApproved, IsActive, CanLogin)`
  - `ShareTargetCompanyDto(Id, Name, Code, ContactEmail, RelationshipRole, Users)`
  - `ProjectShareRequest` diperluas dengan parameter opsional `List<string>? TargetUserIds = null`.
- **Endpoint Baru & Diperbarui**:
  - `GET /api/projects/share-targets?excludeCompanyId={id}` (`[Authorize]`): mengambil seluruh perusahaan terdaftar (`_context.Companies.IgnoreQueryFilters()`) beserta daftar user per perusahaan dengan flag `CanLogin = IsApproved && IsActive && !string.IsNullOrEmpty(PasswordHash)`.
  - `PUT /api/projects/{id}/share`: menghapus blokir chicken-and-egg `isClientOrConnected` sehingga Admin/PM pemilik proyek dapat membagikan proyek ke perusahaan client terdaftar mana pun; mendukung notifikasi langsung ke `TargetUserIds` (atau seluruh user aktif perusahaan client); menambahkan sinkronisasi sequence PostgreSQL (`SyncProjectSharedCompaniesSequenceAsync`) pada `project_shared_companies` dengan auto-retry saat `DbUpdateException`.
  - `GET /api/projects`, `GET /api/projects/summary`, `GET /api/projects/{id}`, dan `GET /api/projects/{id}/tasks`: menyeragamkan resolusi `CompanyId` via `ResolveCurrentUserCompanyIdAsync()` serta menggunakan `.IgnoreQueryFilters()` dengan validasi eksplisit `CompanyRelationshipHelper.IsProjectSharedWithCompany(project, userCompanyId.Value)` agar user perusahaan client yang login dapat membaca detail proyek & seluruh tugas terkait secara konsisten (`403 Forbidden` untuk perusahaan non-shared).
- **Frontend**: `projects/[id]/page.tsx` dan `projects/page.tsx` menggunakan `/projects/share-targets`, memperbaiki pengecekan `isOwnerCompany` agar user client tetap *read-only* ketika `project.isSharedToCurrentUser == true`, serta menampilkan daftar user client yang dapat login dengan checkbox pemilihan target notifikasi.

### B.2 Perbaikan Pusat Notifikasi & Riwayat Aktivitas (`NotificationsController`, `NotificationService`)
- Menghapus `EnsureSamplingNotificationsAsync` pada `GET /api/notifications` dan `GET /api/notifications/unread-count` yang sebelumnya memunculkan ulang 2 notifikasi *unread* setiap kali daftar kosong.
- Menambahkan `IsCurrentUserAdmin()` & `ResolveCompanyIdAsync(userId)` untuk menyelesaikan `CompanyId` valid (tanpa fallback hardcoded ID `1`), serta `.IgnoreQueryFilters()` terkontrol pada `GetNotifications`, `GetUnreadCount`, `MarkAsRead`, `MarkAllAsRead`, dan `DeleteNotification`.
- Menambahkan `SyncSequenceAsync()` (`setval` pada `user_notifications`) dengan auto-retry di `NotificationService.SendNotificationAsync` dan `BroadcastCompanyAsync`.
- Frontend `notifications/page.tsx`: pembaruan cache optimistik (`setQueryData`) + `invalidateQueries`, `onError` toast, dan perbaikan prop modal `<Dialog isOpen={isBroadcastModalOpen} ...>`.

### B.3 Auto-Split Download Paket Sinkronisasi > 200 MB (`SyncExportSplitStore`, `SyncController`)
- `SyncExportSplitStore.cs`: menyimpan paket ekspor sementara dengan ambang `SplitThresholdBytes = 200 MB` dan ukuran partisi `PartSizeBytes = 100 MB`.
- Endpoint: `POST /api/sync/export/prepare` (mengembalikan metadata single-file atau daftar `parts[]` dengan `token`) dan `GET /api/sync/export/part/{token}/{partNumber}` (streaming byte range tiap part 100 MB).
- `POST /api/sync/compare` (`SyncPingResponse` / `SyncCompareResult`): menambahkan baris hitungan `InvoiceItems`, `InvoicePayments`, dan `MasterInvoiceItems`.

### B.4 Server-Side CLI Import Runner (`CliImportRunner.cs`, `Program.cs`)
- Mendukung 2 mode eksekusi CLI tanpa HTTP timeout (beserta wrapper `import-cli.ps1` & `import-cli.sh`):
  1. **Import Langsung dari Server Induk (`--host` / `--remote`)**: mewajibkan verifikasi `Password Admin` terhadap akun Administrator aktif di `AppDbContext` (`VerifyAdminPasswordAsync`), lalu menerima 5 parameter: `--token` (Sync API Key / JWT), `--admin-password`, `--host` (URL server induk), `--ssl <true|false>` (mengatur skema HTTPS/HTTP & `AllowUntrustedSsl`), dan `--clean <true|false>` (`CleanBeforeSync`, dieksekusi hanya setelah paket dari host induk berhasil ditarik). Mendukung mode non-interaktif maupun prompt interaktif terminal.
  2. **Import dari File Lokal**: `dotnet TrackerKerja.WebApi.dll import <path.zip|.sql> [--clean true|false]`.

### B.5 Penyelarasan Ekspor Excel, Progress Bar Impor Excel & Master Data
- `ClosedXmlExportService.cs`: `BuildStandardWorkbook` disesuaikan ke struktur multi-sheet 26 kolom `Task Tracker v2.xlsx`; `BuildArmsWorkbook` disesuaikan dengan template resmi `task_tracker_company_export`; frontend `export-excel-dialog.tsx` memperbaiki regex parsing `Content-Disposition` UTF-8.
- `import-excel-dialog.tsx`: menambahkan progress bar *real-time* untuk tahap upload/analisis dan eksekusi penyimpanan.
- **Master Data Rincian Item Invoice**: penambahan `MasterInvoiceItemsManager` pada `/configuration` & `/invoices/items` dengan dukungan lintas perusahaan untuk Administrator.
- **Master Data Hari Libur**: perbaikan submit modal, filter lintas perusahaan, sinkronisasi sequence PostgreSQL `holidays`, dan refresh grid otomatis.
- **Developer Tools**: JSON & SQL Beautifier dapat menyimpan hasil format sebagai `WorkNote` dengan sinkronisasi sequence PostgreSQL `work_notes`.
- **Integrasi Seed & Deployment**: `database/init/sync_data.sql`, `database/init/sync_data.json`, `01_init_schema.sql` (sinkronisasi sequence), dan 161 berkas upload bawaan.
- **Pengujian Tambahan**: `NotificationsAdminFixTests` (5/5 lulus dengan `NotificationPreferenceTests`), `ProjectClientSharingTests` (1/1 lulus), `MasterHolidaysTests`, `TaskExcelImportServiceTests`; `tsc --noEmit` frontend **0 error**.

---

## Lampiran C: Pembaruan Teknis v4.8 (17 Desember 2026)

### C.1 Pembersihan Data Parsial per Perusahaan Ber-Task (`SettingsController`, `DataMaintenanceDtos`)
- **DTO (`DataMaintenanceDtos.cs`)**:
  - `CompanyPurgeOptionDto(CompanyId, CompanyName, CompanyCode, CompanyAlias, ConfirmationKeyword, TasksCount, SubtasksCount, ProjectsCount, SessionsCount, NotesCount, AttendancesCount, NonAdminUsersCount)`.
  - `DataMaintenanceStatsDto` diperluas dengan parameter opsional `List<CompanyPurgeOptionDto>? CompaniesWithTasks = null`.
  - `DataPurgeRequest` diperluas dengan `int? TargetCompanyId = null, bool PurgeCompanyAll = false` serta properti `IsCompanyPartialPurge`.
- **Resolusi Alias & Validasi (`SettingsController.cs`)**:
  - `BuildCompanyAlias` & `BuildUniqueCompanyAliases`: menormalisasi `Company.Code` (atau fallback `Company.Name`) ke huruf kapital alfanumerik terpisah `-` dan menjamin keunikan alias apabila terdapat duplikasi kode.
  - `ResolveCompanyTaskIds`: menghimpun ID tugas milik perusahaan (`t.CompanyId == companyId` atau `t.CompanyId == null && companyProjectIds.Contains(t.ProjectId)`) beserta seluruh hierarki subtugasnya tanpa pernah mengklaim tugas perusahaan lain.
  - `GET /api/settings/maintenance/stats`: hanya memasukkan perusahaan dengan `companyTaskIds.Count > 0` ke dalam `companiesWithTasks`, lengkap dengan `ConfirmationKeyword = $"RESET-PARTIAL-{alias}"`.
  - `POST /api/settings/maintenance/purge` (`ExecuteCompanyPartialPurgeAsync`): memvalidasi kecocokan `RESET-PARTIAL-<COMPANY ALIAS>` dan keberadaan task (> 0), lalu menjalankan pemutusan FK terisolasi (termasuk penangkapan `companyNoteIds` & `companyHistoryIds` sebelum `TaskId` di-null-kan, serta pembersihan `UserMessage` dengan `DeleteBehavior.Restrict`) dan penghapusan berurutan di dalam transaksi khusus pada perusahaan target saja.
- **Pengujian**: `DataMaintenanceTests` (**10/10 lulus**).

### C.2 Kelengkapan 6 Kolom Ekspor Tugas Excel (`ClosedXmlExportService`, `TaskExcelImportService`, `ReportService`)
- Memastikan keenam kolom (`start_date`, `jenis_task`, `module_name`, `complete_date`/`completed_date`, `kendala`, dan `solusi`) selalu terisi konsisten pada `BuildStandardWorkbook` (`Task Tracker v2.xlsx`), `BuildArmsWorkbook` (`ARMS`), dan ekspor laporan (`ReportService`), dengan fallback terukur (`StartDate ?? CreatedAt`, kategori/tipe tugas, nama modul atau proyek, `CompletedAt ?? UpdatedAt` saat status selesai, serta catatan kendala/solusi) dan preservasi penuh saat re-import (`TaskExportTests` & `TaskExcelImportServiceTests` **28/28 lulus**).

### C.3 Auto-Batching Sinkronisasi & Chunked File Streaming (`SyncBatchPlanner`, `SyncService`, `SyncController`)
- `SyncBatchPlanner.cs`: mempartisi `SyncPayload` berukuran besar berdasarkan **Data Tier** (Master/Users/Projects -> Tasks/Sessions/Notes/Attendances per bulan `yyyy-MM` -> Financial/Enterprise) dan batas byte JSON aman per batch, ditambah endpoint `POST /api/sync/receive-file-chunk` untuk pengiriman berkas biner per `20 MB` serta *auto-fallback* ke mode multi-batch saat respons host menolak ukuran JSON (`SyncBatchPlannerTests` **15/15 lulus**).

### C.4 Remote Host CLI Import dengan Verifikasi Password Admin (`CliImportRunner`)
- `CliImportRunner.cs` mendukung penarikan paket langsung dari host induk dengan 5 parameter (`--token`, `--admin-password`, `--host`, `--ssl`, `--clean`), memverifikasi `--admin-password` terhadap hash password akun Administrator di DB lokal (`VerifyAdminPasswordAsync`) sebelum mengeksekusi penarikan/pengosongan data (`CliImportRunnerTests` **11/11 lulus**).

### C.5 Pembaruan Modul User Guide In-App (`guide/page.tsx`, `user-guide-modal.tsx`)
- Komponen `frontend/src/app/(with-layouts)/guide/page.tsx` diperluas menjadi **19 Bab** terstruktur dan `frontend/src/components/common/user-guide-modal.tsx` diperbarui ke standar **v4.8** dengan cakupan seluruh fitur enterprise terbaru (`tsc --noEmit` **0 error**).


---

## Lampiran D: Pembaruan Teknis v4.9 (19 Desember 2026)

### D.1 Entitas & Skema Basis Data
Berkas: `EnterpriseModules.cs`, `Company.cs`, `AppDbContext.cs`, `DbInitializer.cs`, `database/init/01_init_schema.sql`.

| Tabel | Entitas | Kolom Utama |
| :--- | :--- | :--- |
| `task_dependencies` | `TaskDependency` | `company_id`, `project_id`, `predecessor_task_id`, `successor_task_id`, `dependency_type`, `lag_days`, `notes`, `created_by_user_id`; unik `(predecessor_task_id, successor_task_id)` |
| `deliverable_sign_offs` | `DeliverableSignOff` | `document_number`, `title`, `sign_off_type`, `milestone_name`, `deliverable_items_json`, `status` (enum `SignOffStatus`: Draft=0, PendingClientApproval=1, RevisionRequested=2, Approved=3, Rejected=4), `company_id`, `project_id`, `client_company_id`, `client_name`, `client_representative_*`, `submitted_*`, `reviewed_*`, `decision_notes`, `digital_signature_hash`, `revision_count` |
| `deliverable_sign_off_histories` | `DeliverableSignOffHistory` | `sign_off_id` (cascade), `actor_user_id`, `actor_name`, `action`, `notes`, `created_at` |
| `companies` (kolom baru) | `Company` | `enable_workload`, `enable_sign_off` (boolean, default `true`) |

- Tabel dan kolom dibuat idempoten (`CREATE TABLE IF NOT EXISTS`, `ADD COLUMN IF NOT EXISTS`) oleh `DbInitializer`, `WorkloadPlannerController.EnsureSchemaAsync`, dan `SignOffsController.EnsureSchemaAsync`.
- `AppDbContext` menambahkan `DbSet`, relasi FK, serta *query filter* multi-tenant (termasuk visibilitas `ClientCompanyId` dan proyek yang dibagikan).

### D.2 `WorkloadPlannerController` (`/api/workload-planner`)
| Method | Route | Deskripsi |
| :--- | :--- | :--- |
| `GET` | `/gantt` | Timeline, proyek, tugas, `dependencies`, `isBlocked`, `hasScheduleConflict`, ringkasan. Filter `projectId`, `assigneeId`, `status`, `search`. |
| `POST` | `/dependencies` | Membuat relasi; validasi diri sendiri, duplikat, dan siklus (BFS `WouldCreateCycle`). |
| `PUT` / `DELETE` | `/dependencies/{id}` | Ubah tipe/lag/catatan; hapus relasi. |
| `PUT` | `/tasks/{taskId}/schedule` | Ubah `StartDate`, `DueDate`, `Progress` (0–100), `AssignedToUserId`. Menolak tanggal selesai sebelum tanggal mulai. |
| `GET` | `/capacity` | Kapasitas 40 jam/minggu, filter `skill`, `projectId`, `weekStart`; utilisasi `Available`/`Optimal`/`Overloaded`; `unassignedTasks`. |
| `GET` | `/export-excel` | Workbook 3 sheet. |
| `GET` / `POST` | `/import-template` · `/import-excel` | Template dan impor ketergantungan; hasil dicatat di `ImportLogs`. |

Pembatasan modul: non-admin pada perusahaan dengan `EnableWorkload = false` menerima `403`.

### D.3 `SignOffsController` (`/api/sign-offs`)
| Method | Route | Deskripsi |
| :--- | :--- | :--- |
| `GET` | `/` · `/{id}` | Daftar (filter `projectId`, `status`, `signOffType`, `search`) beserta KPI dan flag `canEdit`/`canSubmit`/`canDecide`/`canDelete`. |
| `POST` | `/` | Buat dokumen; nomor otomatis `BAST-`/`UAT-YYYYMM-XXXX`; opsi `SubmitImmediately`. |
| `PUT` | `/{id}` | Ubah dokumen (ditolak bila `Approved`). |
| `POST` | `/{id}/submit` | Ajukan / ajukan ulang (menaikkan `RevisionCount` bila status `RevisionRequested`). |
| `POST` | `/{id}/decision` | `Approve` / `RequestRevision` / `Reject`; hanya status `PendingClientApproval`; catatan wajib untuk revisi/tolak; `Approve` menghasilkan SHA-256 dari `DocumentNumber|CompanyId|ClientName|reviewerId|reviewedAt|TRACKERKERJA-BAST-SEAL`. |
| `DELETE` | `/{id}` | Hapus (PM/Admin, atau pembuat untuk draf). |
| `GET` / `POST` | `/export-excel` · `/import-template` · `/import-excel` | Ekspor, template, dan impor dokumen draf. |

Perusahaan klien dengan `EnableSignOff = false` tetap dapat melihat dan memutuskan dokumen yang ditujukan kepadanya; pembuatan, ubah, dan hapus dokumen tetap membutuhkan modul aktif.

### D.4 Audit Trail, Sinkronisasi, dan Matriks Modul
- `AuditLogActionFilter`: `/api/workload-planner` → `Gantt & Beban Kerja Tim`; `/api/sign-offs` → `UAT & BAST Digital`; terdaftar pada `AuditLogsController.GetAvailableModules()`.
- Sinkronisasi: `SyncDtos`, `SyncCompareDtos`, `SyncService`, `SqlDumpImportParser`, dan `SyncBatchPlanner` memuat ketiga tabel baru dan flag `EnableWorkload`/`EnableSignOff` (ping, compare, payload, truncate/clean, merge dengan resolusi FK, SQL dump, parsing, partisi batch, sinkronisasi sequence PostgreSQL).
- Matriks modul: `CompanyDto`, `CompanyModuleMatrixDto`, `UpdateCompanyModulesRequest`, `CompanyModuleItemRequest`, `CompaniesController` (`GET /api/companies/module-matrix`, bulk update), serta pemaparan flag pada `AuthController`, `ProfileController`, dan hook `useCurrentUser`.
- Catatan implementasi: pada ekspresi `Select` yang diterjemahkan EF Core, seluruh argumen `CompanyModuleMatrixDto` diberikan eksplisit (C# melarang argumen opsional pada expression tree).

### D.5 Frontend
- Halaman baru: `app/(with-layouts)/workload-planner/page.tsx`, `app/(with-layouts)/sign-offs/page.tsx`.
- Diperbarui: `sidebar/data.tsx` & `sidebar/index.tsx`, `audit-trail/page.tsx`, `company-module-matrix-manager.tsx`, `use-current-user.ts`.
- User Manual in-app: `guide/page.tsx` (20 bab) dan `user-guide-modal.tsx` diperbarui ke v4.9.

### D.6 Pengujian & Verifikasi
- `WorkloadAndSignOffModulesTests` (6 test): dependensi & deteksi siklus, kapasitas & filter skill, impor/ekspor Excel dan guard modul, siklus persetujuan klien dengan revisi dan segel SHA-256, impor/ekspor sign-off dan guard modul, matriks modul + audit + parser SQL dump.
- Hasil terakhir: rangkaian `WorkloadAndSignOffModulesTests`, `NewEnterpriseModulesTests`, dan `SyncServiceTests` lulus **61/61**; `dotnet build -c Release` 0 error; `tsc --noEmit` dan `next build` frontend berhasil (56 rute).
- Build Docker (`docker compose build`) tidak dapat dijalankan pada lingkungan verifikasi ini karena daemon Docker tidak tersedia; build setara dilakukan langsung dengan `npm run build`.

---

## Lampiran E: Pembaruan Teknis v4.10 (23 Desember 2026)

### E.1 Resumable Checkpoint Sync (`SyncCheckpointStore`, `SyncService`, `SyncController`)
- **`SyncCheckpointStore.cs`**: menyimpan state checkpoint secara atomik ke `<uploads>/.sync-checkpoints/<hash>.json` (tanpa migrasi DB). Folder `.sync-checkpoints` dikecualikan dari `SyncBatchPlanner.PlanFileUploadBatches`.
- **Kunci Deterministik Stabil**: `BuildDataSliceKey` memakai `data|{DomainLabel}|{PeriodLabel}` (kebal terhadap penambahan setting `Sync_ApiKey` saat batch 1 sukses); `BuildFileSliceKey` & `BuildFileChunkKey` melindungi resume berkas dan *chunk* 15 MB.
- **DTO & Endpoint**:
  - `SyncPushRequest` menambahkan `ResumeFromCheckpoint = true` & `ResetCheckpoint = false`.
  - `GET /api/sync/checkpoints?direction=&target=` — daftar checkpoint aktif.
  - `DELETE /api/sync/checkpoints?direction=&target=` — reset checkpoint.
- **Alur ZIP Import**: `ImportPackageZipAsync` melewatkan berkas yang sudah diekstrak dengan ukuran identik dan `MergeDatabaseDataInBatchesAsync` melewatkan batch data yang sudah selesai pada checkpoint.
- **Pengujian**: `SyncResumeCheckpointTests` (**5/5 lulus**).

### E.2 Invoice `Sent` Notification & Read-Only Client View (`InvoicesController`, `EnterpriseDtos`)
- **`EnterpriseDtos.cs`**: `InvoiceDto` menambahkan field opsional `IsReceivedFromOtherCompany = false` dan `RecipientCompanyId = null`.
- **`InvoicesController.cs`**:
  - Injeksi opsional `INotificationService?`.
  - `ResolveClientCompanyIdAsync(Invoice)`: memetakan perusahaan penerima melalui `Client.SourceCompanyId`, atau fallback kecocokan `ClientEmail` / `ClientName` terhadap `Companies` (menghindari perusahaan pengirim sendiri).
  - `NotifyClientCompanyInvoiceSentAsync(Invoice)`: dipicu saat status berubah ke `InvoiceStatus.Sent` (baik di `PATCH /api/invoices/{id}/status` maupun `PUT /api/invoices/{id}`; tidak duplikat saat `Sent -> Sent`), mengirim notifikasi kategori `"Invoice"` dengan `ActionUrl = "/invoices?viewInvoiceId={id}"` ke semua user `IsActive && IsApproved` pada perusahaan client.
  - `GetInvoices` & `GetInvoiceById`: memakai `.IgnoreQueryFilters()` terkontrol agar user perusahaan client penerima dapat membaca invoice berstatus selain `Draft`/`Cancelled` (`GetInvoiceById` mengizinkan user non-PM perusahaan client dalam mode baca); aksi tulis tetap dibatasi ke perusahaan pengirim + PM ke atas.
- **Frontend (`invoices/page.tsx`)**: membaca `?viewInvoiceId=` untuk auto-open modal pratinjau read-only, menampilkan badge/banner penerima, dan menyembunyikan kontrol ubah status/edit/pembayaran/hapus saat `isReceivedFromOtherCompany === true`.
- **Pengujian**: `InvoiceClientSharingTests` (**2/2 lulus**), `tsc --noEmit` (**0 error**).
