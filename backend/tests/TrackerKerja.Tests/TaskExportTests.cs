using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Domain.Enums;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;
using Xunit;

namespace TrackerKerja.Tests;

public class TaskExportTests
{
    private AppDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new AppDbContext(options);

        // Seed initial company, users, project, category, tasks
        var company = new Company { Id = 1, Name = "Test Company", Code = "TEST" };
        context.Companies.Add(company);

        var user1 = new AppUser { Id = "user-1", FullName = "Budi Santoso", Email = "budi@test.com", CompanyId = 1 };
        var user2 = new AppUser { Id = "user-2", FullName = "Dewi Lestari", Email = "dewi@test.com", CompanyId = 1 };
        context.Users.AddRange(user1, user2);

        var project = new Project { Id = 10, Name = "Portal E-Commerce", CompanyId = 1, Color = "#4F46E5" };
        context.Projects.Add(project);

        var category = new Category { Id = 20, Name = "Backend API" };
        context.Categories.Add(category);

        var task1 = new WorkTask
        {
            Id = 101,
            Title = "API Checkout Payment",
            Description = "Integrasi payment gateway QRIS",
            ProjectId = 10,
            CategoryId = 20,
            AssignedToUserId = "user-1",
            Priority = TaskPriority.High,
            Status = Domain.Enums.TaskStatus.Done,
            Progress = 100,
            Milestone = "Implementation",
            Obstacle = "Latency webhook",
            Solution = "Tambah async queue",
            CompanyId = 1,
            StartDate = DateTimeOffset.UtcNow.AddDays(-5),
            DueDate = DateTimeOffset.UtcNow.AddDays(-1),
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-5),
            UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1)
        };

        var task2 = new WorkTask
        {
            Id = 102,
            Title = "UI Dashboard Admin",
            Description = "Desain halaman analitik",
            ProjectId = 10,
            AssignedToUserId = "user-2",
            Priority = TaskPriority.Medium,
            Status = Domain.Enums.TaskStatus.InProgress,
            Progress = 60,
            Milestone = "System Design",
            CompanyId = 1,
            StartDate = DateTimeOffset.UtcNow.AddDays(-2),
            DueDate = DateTimeOffset.UtcNow.AddDays(3),
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-2),
            UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1)
        };

        context.Tasks.AddRange(task1, task2);
        context.SaveChanges();

        return context;
    }

    [Fact]
    public async Task GenerateTasksExcelAsync_StandardFormat_ProducesValidWorkbookWith9Columns()
    {
        using var context = CreateInMemoryContext();
        var service = new ClosedXmlExportService(context);

        var filter = new TaskExportFilterDto { Format = "standard", Scope = "all" };
        var bytes = await service.GenerateTasksExcelAsync(filter, 1, "user-admin", isAdmin: true);

        Assert.NotNull(bytes);
        Assert.NotEmpty(bytes);

        using var ms = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(ms);

        // Matches Task Tracker v2.xlsx: Hidden Lookup + RealTime_Dashboard + per-PIC sheets (Budi, Dewi)
        var wsLookup = workbook.Worksheets.FirstOrDefault(w => w.Name == "Lookup");
        var wsDash = workbook.Worksheets.FirstOrDefault(w => w.Name == "RealTime_Dashboard");
        var wsBudi = workbook.Worksheets.FirstOrDefault(w => w.Name == "Budi");
        var wsDewi = workbook.Worksheets.FirstOrDefault(w => w.Name == "Dewi");

        Assert.NotNull(wsLookup);
        Assert.Equal(XLWorksheetVisibility.Hidden, wsLookup!.Visibility);
        Assert.NotNull(wsDash);
        Assert.NotNull(wsBudi);
        Assert.NotNull(wsDewi);

        // Exact 26 headers on Row 1 matching Task Tracker v2.xlsx
        string[] expectedHeaders =
        {
            "No.", "project_name", "requirement_code", "title", "status",
            "priority", "jenis_task", "module_name", "bug_type", "progress",
            "start_date", "due_date", "completed_date", "developer_emails", "ba_emails",
            "infra_emails", "master_data_emails", "tester_emails", "technical_writer_emails",
            "quality_assurance_emails", "system_analyst_emails", "kendala", "solusi",
            "evidence", "kode_task", "Milestone"
        };
        for (int c = 1; c <= 26; c++)
        {
            Assert.Equal(expectedHeaders[c - 1], wsBudi!.Cell(1, c).GetString());
        }

        // Verify data rows on each PIC sheet
        Assert.Equal("API Checkout Payment", wsBudi!.Cell(2, 4).GetString());
        Assert.Equal("DONE", wsBudi.Cell(2, 5).GetString());
        Assert.Equal("0%", wsBudi.Cell(2, 10).Style.NumberFormat.Format);
        Assert.Equal(1.0, wsBudi.Cell(2, 10).GetDouble());
        Assert.Equal("TK-0101", wsBudi.Cell(2, 25).GetString());
        Assert.Equal("Implementation", wsBudi.Cell(2, 26).GetString());

        Assert.Equal("UI Dashboard Admin", wsDewi!.Cell(2, 4).GetString());
        Assert.Equal("IN_PROGRESS", wsDewi.Cell(2, 5).GetString());
        Assert.Equal(0.6, wsDewi.Cell(2, 10).GetDouble());
    }

    [Fact]
    public async Task GenerateTasksExcelAsync_ArmsFormat_ProducesTemplateAndLookupSheets_MatchingArmsSpecification()
    {
        using var context = CreateInMemoryContext();
        var service = new ClosedXmlExportService(context);

        var filter = new TaskExportFilterDto { Format = "arms", Scope = "all" };
        var bytes = await service.GenerateTasksExcelAsync(filter, 1, "user-admin", isAdmin: true);

        Assert.NotNull(bytes);
        Assert.NotEmpty(bytes);

        using var ms = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(ms);

        Assert.Equal(2, workbook.Worksheets.Count);
        var wsTemplate = workbook.Worksheets.FirstOrDefault(w => w.Name == "Template");
        var wsLookup = workbook.Worksheets.FirstOrDefault(w => w.Name == "Lookup");

        Assert.NotNull(wsTemplate);
        Assert.NotNull(wsLookup);

        // 23 columns on Template sheet header
        Assert.Equal("project_name", wsTemplate.Cell(1, 1).GetString());
        Assert.Equal("requirement_code", wsTemplate.Cell(1, 2).GetString());
        Assert.Equal("title", wsTemplate.Cell(1, 3).GetString());
        Assert.Equal("status", wsTemplate.Cell(1, 4).GetString());
        Assert.Equal("priority", wsTemplate.Cell(1, 5).GetString());
        Assert.Equal("jenis_task", wsTemplate.Cell(1, 6).GetString());
        Assert.Equal("module_name", wsTemplate.Cell(1, 7).GetString());
        Assert.Equal("progress", wsTemplate.Cell(1, 9).GetString());
        Assert.Equal("developer_emails", wsTemplate.Cell(1, 13).GetString());
        Assert.Equal("task_code", wsTemplate.Cell(1, 23).GetString());

        // Check task data row 2
        Assert.Equal("Portal E-Commerce", wsTemplate.Cell(2, 1).GetString());
        Assert.Equal("API Checkout Payment", wsTemplate.Cell(2, 3).GetString());
        Assert.Equal("DONE", wsTemplate.Cell(2, 4).GetString());
        Assert.Equal("HIGH", wsTemplate.Cell(2, 5).GetString());

        // Lookup sheet header
        Assert.Equal("project_name", wsLookup.Cell(1, 1).GetString());
        Assert.Equal("requirement_code", wsLookup.Cell(1, 2).GetString());
    }

    [Fact]
    public async Task GenerateTasksExcelAsync_NonAdmin_EnforcesMineScopeOnly()
    {
        using var context = CreateInMemoryContext();
        var service = new ClosedXmlExportService(context);

        // Non-admin user-1 attempts to request scope="all"
        var filter = new TaskExportFilterDto { Format = "standard", Scope = "all" };
        var bytes = await service.GenerateTasksExcelAsync(filter, 1, "user-1", isAdmin: false);

        using var ms = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(ms);
        var wsBudi = workbook.Worksheets.FirstOrDefault(w => w.Name == "Budi");
        var wsDewi = workbook.Worksheets.FirstOrDefault(w => w.Name == "Dewi");

        // Should only contain user-1's sheet & task (Dewi excluded)
        Assert.NotNull(wsBudi);
        Assert.Null(wsDewi);
        Assert.Equal("API Checkout Payment", wsBudi!.Cell(2, 4).GetString());
        Assert.True(string.IsNullOrEmpty(wsBudi.Cell(3, 4).GetString()));
    }

    [Fact]
    public async Task GenerateTasksExcelAsync_ArmsFormat_MatchesReferenceTemplateStructureAndMapping()
    {
        using var context = CreateInMemoryContext();

        // Add users with DBA and Network roles to verify word-boundary role mapping
        context.Users.AddRange(
            new AppUser { Id = "user-ba", FullName = "Syafix", Email = "syafix@elistec.com", JobTitle = "Business Analyst", CompanyId = 1 },
            new AppUser { Id = "user-dba", FullName = "Rina", Email = "rina@elistec.com", JobTitle = "Database Administrator", CompanyId = 1 },
            new AppUser { Id = "user-net", FullName = "Tono", Email = "tono@elistec.com", JobTitle = "Network Engineer", CompanyId = 1 }
        );
        context.Projects.Add(new Project { Id = 11, Name = "Managed Services", CompanyId = 1 });
        context.Tasks.AddRange(
            new WorkTask
            {
                Id = 201,
                Title = "Monthly Meeting Progress (BA)",
                ProjectId = 11,
                AssignedToUserId = "user-ba",
                Priority = TaskPriority.Critical,
                Status = Domain.Enums.TaskStatus.Done,
                Progress = 100,
                Milestone = null,
                CategoryId = null,
                Obstacle = "Pembahasan monthly progress",
                Solution = null,
                CompanyId = 1,
                StartDate = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero),
                DueDate = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero),
                CreatedAt = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero),
                UpdatedAt = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)
            },
            new WorkTask
            {
                Id = 202,
                Title = "Optimasi Index Database",
                ProjectId = 11,
                AssignedToUserId = "user-dba",
                Priority = TaskPriority.High,
                Status = Domain.Enums.TaskStatus.InProgress,
                Progress = 50,
                Tags = "REQ-9901,code:ARMS-202",
                CompanyId = 1,
                StartDate = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero),
                DueDate = new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.Zero),
                CreatedAt = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero),
                UpdatedAt = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)
            },
            new WorkTask
            {
                Id = 203,
                Title = "Setup Firewall Staging",
                ProjectId = 11,
                AssignedToUserId = "user-net",
                Priority = TaskPriority.Medium,
                Status = Domain.Enums.TaskStatus.Todo,
                Progress = 0,
                CompanyId = 1,
                StartDate = new DateTimeOffset(2026, 12, 11, 0, 0, 0, TimeSpan.Zero),
                DueDate = new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero),
                CreatedAt = new DateTimeOffset(2026, 12, 11, 0, 0, 0, TimeSpan.Zero),
                UpdatedAt = new DateTimeOffset(2026, 12, 11, 0, 0, 0, TimeSpan.Zero)
            }
        );
        await context.SaveChangesAsync();

        var service = new ClosedXmlExportService(context);
        var bytes = await service.GenerateTasksExcelAsync(
            new TaskExportFilterDto { Format = "arms", Scope = "all", ProjectId = 11 },
            1, "user-admin", isAdmin: true);

        using var ms = new MemoryStream(bytes);
        using var wb = new XLWorkbook(ms);

        Assert.Equal(2, wb.Worksheets.Count);
        var wsTemplate = wb.Worksheet("Template");
        var wsLookup = wb.Worksheet("Lookup");

        // Sheet visibility & freeze pane match reference file
        Assert.Equal(XLWorksheetVisibility.Visible, wsTemplate.Visibility);
        Assert.Equal(XLWorksheetVisibility.Hidden, wsLookup.Visibility);
        Assert.Equal(1, wsTemplate.SheetView.SplitRow);

        // Exact 23 headers
        string[] expectedHeaders =
        {
            "project_name", "requirement_code", "title", "status", "priority",
            "jenis_task", "module_name", "bug_type", "progress", "start_date",
            "due_date", "completed_date", "developer_emails", "ba_emails",
            "infra_emails", "master_data_emails", "tester_emails", "technical_writer_emails",
            "quality_assurance_emails", "system_analyst_emails", "kendala", "solusi", "task_code"
        };
        for (int c = 1; c <= 23; c++)
        {
            Assert.Equal(expectedHeaders[c - 1], wsTemplate.Cell(1, c).GetString());
            Assert.True(wsTemplate.Cell(1, c).Style.Font.Bold);
        }

        // Row 2: Monthly Meeting Progress (BA) — all 6 required export columns populated cleanly
        Assert.Equal("Managed Services", wsTemplate.Cell(2, 1).GetString());
        Assert.Equal("", wsTemplate.Cell(2, 2).GetString());
        Assert.Equal("DONE", wsTemplate.Cell(2, 4).GetString());
        Assert.Equal("CRITICAL", wsTemplate.Cell(2, 5).GetString());
        Assert.Equal("MAINTENANCE", wsTemplate.Cell(2, 6).GetString());
        Assert.Equal("Managed Services", wsTemplate.Cell(2, 7).GetString());
        Assert.Equal(100, wsTemplate.Cell(2, 9).GetValue<int>());
        Assert.Equal("2026-12-10", wsTemplate.Cell(2, 10).GetString());
        Assert.Equal("2026-12-10", wsTemplate.Cell(2, 11).GetString());
        Assert.Equal("2026-12-10", wsTemplate.Cell(2, 12).GetString());
        Assert.Equal("", wsTemplate.Cell(2, 13).GetString());
        Assert.Equal("syafix@elistec.com", wsTemplate.Cell(2, 14).GetString());
        Assert.Equal("Pembahasan monthly progress", wsTemplate.Cell(2, 21).GetString());
        Assert.False(string.IsNullOrWhiteSpace(wsTemplate.Cell(2, 22).GetString()));
        Assert.True(wsTemplate.Cell(2, 23).IsEmpty());

        // Row 3: DBA task — explicit requirement_code & task_code, routed to master_data_emails (NOT ba_emails)
        Assert.Equal("REQ-9901", wsTemplate.Cell(3, 2).GetString());
        Assert.Equal("", wsTemplate.Cell(3, 14).GetString());
        Assert.Equal("rina@elistec.com", wsTemplate.Cell(3, 16).GetString());
        Assert.Equal("ARMS-202", wsTemplate.Cell(3, 23).GetString());

        // Row 4: Network task — routed to infra_emails (NOT technical_writer_emails)
        Assert.Equal("tono@elistec.com", wsTemplate.Cell(4, 15).GetString());
        Assert.Equal("", wsTemplate.Cell(4, 18).GetString());
        Assert.True(wsTemplate.Cell(4, 23).IsEmpty());
    }

    [Fact]
    public async Task GenerateTasksExcelAsync_PopulatesAllSixRequiredColumns_WhenTasksHaveSparseFieldsOrMilestoneJenisTask()
    {
        using var context = CreateInMemoryContext();

        context.Tasks.AddRange(
            // Case A: Imported task with StartDate = null, Milestone = "NEW_APPLICATION", Obstacle = null, Solution = null
            new WorkTask
            {
                Id = 301,
                Title = "Pengembangan Modul Klaim Digital",
                Description = "Pengembangan Modul Klaim Digital",
                ProjectId = 10,
                AssignedToUserId = "user-1",
                Priority = TaskPriority.High,
                Status = Domain.Enums.TaskStatus.Done,
                Progress = 100,
                Milestone = "NEW_APPLICATION",
                Obstacle = null,
                Solution = null,
                Tags = "code:TASK-301,import:excel",
                CompanyId = 1,
                StartDate = null,
                DueDate = new DateTimeOffset(2026, 9, 15, 0, 0, 0, TimeSpan.Zero),
                CreatedAt = new DateTimeOffset(2026, 12, 10, 7, 0, 0, TimeSpan.Zero),
                UpdatedAt = new DateTimeOffset(2026, 12, 11, 7, 0, 0, TimeSpan.Zero)
            },
            // Case B: InProgress task with structured tags from Excel import (jenis, module, done) and Description different from Title
            new WorkTask
            {
                Id = 302,
                Title = "Sinkronisasi Data Polis ke SAP",
                Description = "Menyusun worker sinkronisasi otomatis ke SAP BELLNR",
                ProjectId = 10,
                AssignedToUserId = "user-2",
                Priority = TaskPriority.Medium,
                Status = Domain.Enums.TaskStatus.InProgress,
                Progress = 75,
                Milestone = null,
                Obstacle = null,
                Solution = null,
                Tags = "jenis:MIGRATION,module:TCES Settlement,done:2026-12-18",
                CompanyId = 1,
                StartDate = new DateTimeOffset(2026, 12, 12, 0, 0, 0, TimeSpan.Zero),
                DueDate = new DateTimeOffset(2026, 12, 18, 0, 0, 0, TimeSpan.Zero),
                CreatedAt = new DateTimeOffset(2026, 12, 12, 0, 0, 0, TimeSpan.Zero),
                UpdatedAt = new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero)
            }
        );
        await context.SaveChangesAsync();

        var service = new ClosedXmlExportService(context);

        // 1. Verify Standard (Task Tracker v2 26-column) export
        var stdBytes = await service.GenerateTasksExcelAsync(
            new TaskExportFilterDto { Format = "standard", Scope = "all" },
            1, "user-admin", isAdmin: true);

        using (var stdMs = new MemoryStream(stdBytes))
        using (var stdWb = new XLWorkbook(stdMs))
        {
            var wsBudi = stdWb.Worksheet("Budi");
            // Row 2 is 2026-09-15 (Task 301 sorted chronologically before task1)
            Assert.Equal("Pengembangan Modul Klaim Digital", wsBudi.Cell(2, 4).GetString());
            Assert.Equal("NEW_APPLICATION", wsBudi.Cell(2, 7).GetString()); // jenis_task from Milestone!
            Assert.Equal("Portal E-Commerce", wsBudi.Cell(2, 8).GetString()); // module_name falls back to Project, NOT "NEW_APPLICATION"!
            Assert.Equal(new DateTime(2026, 9, 15), wsBudi.Cell(2, 11).GetDateTime().Date); // start_date filled & <= due_date
            Assert.Equal(new DateTime(2026, 9, 15), wsBudi.Cell(2, 13).GetDateTime().Date); // completed_date filled
            Assert.False(string.IsNullOrWhiteSpace(wsBudi.Cell(2, 22).GetString())); // kendala filled
            Assert.False(string.IsNullOrWhiteSpace(wsBudi.Cell(2, 23).GetString())); // solusi filled

            var wsDewi = stdWb.Worksheet("Dewi");
            // Find row for Task 302
            var row302 = wsDewi.RowsUsed().First(r => r.Cell(4).GetString() == "Sinkronisasi Data Polis ke SAP");
            Assert.Equal("MIGRATION", row302.Cell(7).GetString()); // jenis_task
            Assert.Equal("TCES Settlement", row302.Cell(8).GetString()); // module_name
            Assert.Equal(new DateTime(2026, 12, 12), row302.Cell(11).GetDateTime().Date); // start_date
            Assert.Equal(new DateTime(2026, 12, 18), row302.Cell(13).GetDateTime().Date); // completed_date
            Assert.False(string.IsNullOrWhiteSpace(row302.Cell(22).GetString())); // kendala
            Assert.Equal("Menyusun worker sinkronisasi otomatis ke SAP BELLNR", row302.Cell(23).GetString()); // solusi from Description
        }

        // 2. Verify ARMS (23-column) export has zero blanks across all 6 columns for every row
        var armsBytes = await service.GenerateTasksExcelAsync(
            new TaskExportFilterDto { Format = "arms", Scope = "all" },
            1, "user-admin", isAdmin: true);

        using (var armsMs = new MemoryStream(armsBytes))
        using (var armsWb = new XLWorkbook(armsMs))
        {
            var wsTemplate = armsWb.Worksheet("Template");
            for (int r = 2; r <= 5; r++)
            {
                Assert.False(string.IsNullOrWhiteSpace(wsTemplate.Cell(r, 6).GetString()));  // jenis_task
                Assert.False(string.IsNullOrWhiteSpace(wsTemplate.Cell(r, 7).GetString()));  // module_name
                Assert.False(string.IsNullOrWhiteSpace(wsTemplate.Cell(r, 10).GetString())); // start_date
                Assert.False(string.IsNullOrWhiteSpace(wsTemplate.Cell(r, 12).GetString())); // completed_date
                Assert.False(string.IsNullOrWhiteSpace(wsTemplate.Cell(r, 21).GetString())); // kendala
                Assert.False(string.IsNullOrWhiteSpace(wsTemplate.Cell(r, 22).GetString())); // solusi
            }
        }
    }
}
