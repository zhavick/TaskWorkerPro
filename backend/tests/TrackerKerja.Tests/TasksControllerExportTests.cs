using System.IO;
using System.Security.Claims;
using ClosedXML.Excel;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Domain.Enums;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;
using TrackerKerja.WebApi.Controllers;
using Xunit;

namespace TrackerKerja.Tests;

public class TasksControllerExportTests
{
    private class FakeTenantService : ICurrentTenantService
    {
        public FakeTenantService(int? companyId, string? userId = "user-123", bool isAdmin = true, bool isPm = false)
        {
            CompanyId = companyId;
            UserId = userId;
            IsAdmin = isAdmin;
            IsProjectManager = isPm;
        }

        public int? CompanyId { get; }
        public string? CompanyCode => "TEST";
        public string? UserId { get; }
        public bool IsAdmin { get; }
        public bool IsProjectManager { get; }
    }

    private class FakeExportService : IExcelExportService
    {
        private readonly byte[] _bytes;
        public FakeExportService(byte[] bytes) => _bytes = bytes;

        public Task<byte[]> GenerateTimesheetExcelAsync(TimesheetExportFilter filter, int? companyId)
            => Task.FromResult(_bytes);

        public Task<byte[]> GenerateTasksExcelAsync(
            TaskExportFilterDto filter,
            int? companyId,
            string currentUserId,
            bool isAdmin,
            bool isProjectManager = false,
            CancellationToken cancellationToken = default)
            => Task.FromResult(_bytes);
    }

    private static AppDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var tenantService = new FakeTenantService(null, "admin-1", true);
        var context = new AppDbContext(options, tenantService);

        // Seed Companies
        context.Companies.AddRange(
            new Company { Id = 1, Name = "MaktabIT", Code = "MKT" },
            new Company { Id = 2, Name = "Elistec", Code = "ELS" }
        );

        // Seed Users
        context.Users.AddRange(
            new AppUser { Id = "admin-1", FullName = "Admin MaktabIT", Email = "admin@maktabit.local", CompanyId = 1, JobTitle = "Administrator" },
            new AppUser { Id = "pm-1", FullName = "PM MaktabIT", Email = "pm1@maktabit.local", CompanyId = 1, JobTitle = "Project Manager" },
            new AppUser { Id = "pm-2", FullName = "PM Elistec", Email = "pm2@elistec.local", CompanyId = 2, JobTitle = "Project Manager" },
            new AppUser { Id = "dev-1", FullName = "Dev MaktabIT", Email = "dev1@maktabit.local", CompanyId = 1, JobTitle = "Developer" },
            new AppUser { Id = "dev-2", FullName = "Dev Elistec", Email = "dev2@elistec.local", CompanyId = 2, JobTitle = "Developer" }
        );

        // Seed Projects
        context.Projects.AddRange(
            new Project { Id = 101, Name = "MaktabIT Core Platform", CompanyId = 1, ProjectManagerId = "pm-1" },
            new Project { Id = 102, Name = "MaktabIT Internal Tools", CompanyId = 1, ProjectManagerId = "other-pm" },
            new Project { Id = 201, Name = "Elistec Portal", CompanyId = 2, ProjectManagerId = "pm-2" }
        );

        // Seed Tasks
        context.Tasks.AddRange(
            new WorkTask
            {
                Id = 1,
                Title = "Tugas Core 1 MaktabIT",
                CompanyId = 1,
                ProjectId = 101,
                AssignedToUserId = "dev-1",
                Status = Domain.Enums.TaskStatus.InProgress,
                Priority = TaskPriority.High,
                Progress = 50,
                Milestone = "Backend",
                Obstacle = "Koneksi gateway",
                Solution = "Retry policy",
                StartDate = DateTimeOffset.UtcNow.AddDays(-3),
                DueDate = DateTimeOffset.UtcNow.AddDays(5)
            },
            new WorkTask
            {
                Id = 2,
                Title = "Tugas Internal MaktabIT",
                CompanyId = 1,
                ProjectId = 102,
                AssignedToUserId = "dev-1",
                Status = Domain.Enums.TaskStatus.Done,
                Priority = TaskPriority.Medium,
                Progress = 100,
                Milestone = "Ops",
                StartDate = DateTimeOffset.UtcNow.AddDays(-10),
                DueDate = DateTimeOffset.UtcNow.AddDays(-1)
            },
            new WorkTask
            {
                Id = 3,
                Title = "Tugas Portal Elistec",
                CompanyId = 2,
                ProjectId = 201,
                AssignedToUserId = "dev-2",
                Status = Domain.Enums.TaskStatus.Todo,
                Priority = TaskPriority.Critical,
                Progress = 0,
                Milestone = "Frontend",
                StartDate = DateTimeOffset.UtcNow,
                DueDate = DateTimeOffset.UtcNow.AddDays(7)
            }
        );

        context.SaveChanges();
        return context;
    }

    [Fact]
    public async Task ExportTasks_ReturnsFileResult_WithCorrectContentType()
    {
        var fakeExportService = new FakeExportService(new byte[] { 0x50, 0x4B, 0x03, 0x04 });
        var fakeTenantService = new FakeTenantService(1);

        var controller = new TasksController(
            null!, // context
            fakeTenantService,
            null!, // taskImportService
            fakeExportService);

        var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "user-123"),
            new Claim(ClaimTypes.Role, "Administrator")
        }, "mock"));

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user }
        };

        var filter = new TaskExportFilterDto { Format = "arms" };
        var result = await controller.ExportTasks(filter, CancellationToken.None);

        var fileResult = Assert.IsType<FileContentResult>(result);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileResult.ContentType);
        Assert.Contains("task_tracker_company_export_Start", fileResult.FileDownloadName);
        Assert.Contains(".xlsx", fileResult.FileDownloadName);
    }

    [Fact]
    public async Task ClosedXmlExportService_Admin_CanExportAllCompaniesAndProjects_WithoutEmptyRows()
    {
        using var context = CreateInMemoryDbContext();
        var exportService = new ClosedXmlExportService(context);

        // Admin has full access across all companies (companyId = null, scope = "all")
        var filter = new TaskExportFilterDto { Format = "standard", Scope = "all" };
        var excelBytes = await exportService.GenerateTasksExcelAsync(
            filter,
            companyId: null,
            currentUserId: "admin-1",
            isAdmin: true,
            isProjectManager: false
        );

        excelBytes.Should().NotBeNullOrEmpty();

        using var ms = new MemoryStream(excelBytes);
        using var wb = new XLWorkbook(ms);

        // Matches Task Tracker v2.xlsx: Lookup (hidden), RealTime_Dashboard, plus per-PIC sheets
        wb.Worksheets.FirstOrDefault(w => w.Name == "Lookup").Should().NotBeNull();
        wb.Worksheet("Lookup").Visibility.Should().Be(XLWorksheetVisibility.Hidden);
        wb.Worksheets.FirstOrDefault(w => w.Name == "RealTime_Dashboard").Should().NotBeNull();

        var personSheets = wb.Worksheets.Where(w => w.Name != "Lookup" && w.Name != "RealTime_Dashboard").ToList();
        personSheets.Should().HaveCount(2, "2 distinct PICs: Dev MaktabIT and Dev Elistec");

        // Collect all exported task titles across PIC sheets (Col 4 = title, Row 2+)
        var titles = personSheets
            .SelectMany(ws => ws.RowsUsed().Skip(1).Select(r => r.Cell(4).GetString()))
            .ToList();
        titles.Should().HaveCount(3);
        titles.Should().Contain(new[] { "Tugas Core 1 MaktabIT", "Tugas Internal MaktabIT", "Tugas Portal Elistec" });

        // Verify 26 Task Tracker v2 headers on row 1
        var sampleSheet = personSheets[0];
        sampleSheet.Cell(1, 1).GetString().Should().Be("No.");
        sampleSheet.Cell(1, 2).GetString().Should().Be("project_name");
        sampleSheet.Cell(1, 4).GetString().Should().Be("title");
        sampleSheet.Cell(1, 5).GetString().Should().Be("status");
        sampleSheet.Cell(1, 10).GetString().Should().Be("progress");
        sampleSheet.Cell(1, 25).GetString().Should().Be("kode_task");
        sampleSheet.Cell(1, 26).GetString().Should().Be("Milestone");
    }

    [Fact]
    public async Task ClosedXmlExportService_Admin_WithCompanyFilter_FiltersToSpecificCompany()
    {
        using var context = CreateInMemoryDbContext();
        var exportService = new ClosedXmlExportService(context);

        // Admin specifies companyId = 2 (Elistec)
        var filter = new TaskExportFilterDto { Format = "standard", Scope = "all", CompanyId = 2 };
        var excelBytes = await exportService.GenerateTasksExcelAsync(
            filter,
            companyId: 2,
            currentUserId: "admin-1",
            isAdmin: true,
            isProjectManager: false
        );

        using var ms = new MemoryStream(excelBytes);
        using var wb = new XLWorkbook(ms);
        var personSheets = wb.Worksheets.Where(w => w.Name != "Lookup" && w.Name != "RealTime_Dashboard").ToList();
        personSheets.Should().HaveCount(1);
        var ws = personSheets[0];

        // Should only have 1 task (Elistec) at row 2
        var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
        lastRow.Should().Be(2, "Row 1 header + 1 task data row for Elistec (row 2)");
        ws.Cell(2, 4).GetString().Should().Be("Tugas Portal Elistec");
    }

    [Fact]
    public async Task ClosedXmlExportService_ProjectManager_CanOnlyExportOwnCompanyAndOwnProjects()
    {
        using var context = CreateInMemoryDbContext();
        var exportService = new ClosedXmlExportService(context);

        // PM-1 belongs to MaktabIT (Company 1) and only manages Project 101
        var filter = new TaskExportFilterDto { Format = "standard", Scope = "all" };
        var excelBytes = await exportService.GenerateTasksExcelAsync(
            filter,
            companyId: 1,
            currentUserId: "pm-1",
            isAdmin: false,
            isProjectManager: true
        );

        using var ms = new MemoryStream(excelBytes);
        using var wb = new XLWorkbook(ms);
        var personSheets = wb.Worksheets.Where(w => w.Name != "Lookup" && w.Name != "RealTime_Dashboard").ToList();
        personSheets.Should().HaveCount(1);
        var ws = personSheets[0];

        // Should only include Task 1 (Project 101). Task 2 (Project 102) and Task 3 (Company 2) excluded!
        var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
        lastRow.Should().Be(2, "Row 1 header + 1 task row managed by pm-1 (row 2)");
        ws.Cell(2, 4).GetString().Should().Be("Tugas Core 1 MaktabIT");
    }

    [Fact]
    public async Task TasksController_ProjectManager_AttemptingOtherCompany_Returns403Forbidden()
    {
        using var context = CreateInMemoryDbContext();
        var fakeExportService = new FakeExportService(new byte[] { 0x01 });
        var fakeTenantService = new FakeTenantService(1, "pm-1", isAdmin: false, isPm: true);

        var controller = new TasksController(
            context,
            fakeTenantService,
            null!,
            fakeExportService);

        var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "pm-1"),
            new Claim(ClaimTypes.Role, "Project Manager")
        }, "mock"));

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user }
        };

        // PM from Company 1 attempts to export Company 2
        var filter = new TaskExportFilterDto { CompanyId = 2 };
        var result = await controller.ExportTasks(filter, CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(result);
        objectResult.StatusCode.Should().Be(403);
    }

    [Fact]
    public async Task ClosedXmlExportService_ArmsFormat_GeneratesFullTemplateAndLookup_CompatibleWithImport()
    {
        using var context = CreateInMemoryDbContext();
        var exportService = new ClosedXmlExportService(context);

        var filter = new TaskExportFilterDto { Format = "arms", Scope = "all" };
        var excelBytes = await exportService.GenerateTasksExcelAsync(
            filter,
            companyId: null,
            currentUserId: "admin-1",
            isAdmin: true,
            isProjectManager: false
        );

        using var ms = new MemoryStream(excelBytes);
        using var wb = new XLWorkbook(ms);

        var wsTemplate = wb.Worksheet("Template");
        wsTemplate.Should().NotBeNull();

        var wsLookup = wb.Worksheet("Lookup");
        wsLookup.Should().NotBeNull();
        wsLookup.Visibility.Should().Be(XLWorksheetVisibility.Hidden);
        wsTemplate.SheetView.SplitRow.Should().Be(1);

        // 3 tasks across companies
        var lastRow = wsTemplate.LastRowUsed()?.RowNumber() ?? 0;
        lastRow.Should().Be(4, "1 header row + 3 task rows in ARMS format");

        // Verify ARMS column 1 (project_name), 3 (title), 4 (status), 21 (kendala), 22 (solusi), 23 (task_code)
        var armsProjects = new[] { wsTemplate.Cell(2, 1).GetString(), wsTemplate.Cell(3, 1).GetString(), wsTemplate.Cell(4, 1).GetString() };
        armsProjects.Should().Contain(new[] { "MaktabIT Core Platform", "MaktabIT Internal Tools", "Elistec Portal" });

        var armsTitles = new[] { wsTemplate.Cell(2, 3).GetString(), wsTemplate.Cell(3, 3).GetString(), wsTemplate.Cell(4, 3).GetString() };
        armsTitles.Should().Contain(new[] { "Tugas Core 1 MaktabIT", "Tugas Internal MaktabIT", "Tugas Portal Elistec" });

        // task_code must remain empty unless explicitly tagged via code:... (matching official ARMS export format)
        wsTemplate.Cell(2, 23).IsEmpty().Should().BeTrue();
        wsTemplate.Cell(3, 23).IsEmpty().Should().BeTrue();
        wsTemplate.Cell(4, 23).IsEmpty().Should().BeTrue();
    }

    [Fact]
    public async Task ClosedXmlExportService_TimesheetFallbackFromTasks_WhenSessionsEmpty_ProducesPopulatedRows()
    {
        using var context = CreateInMemoryDbContext();
        var exportService = new ClosedXmlExportService(context);

        var filter = new TimesheetExportFilter(null, null, null, null);
        var excelBytes = await exportService.GenerateTimesheetExcelAsync(filter, companyId: null);

        excelBytes.Should().NotBeNullOrEmpty();

        using var ms = new MemoryStream(excelBytes);
        using var wb = new XLWorkbook(ms);

        var wsDaily = wb.Worksheet("Rincian Sesi Harian");
        wsDaily.Should().NotBeNull();
        // 3 tasks synthesized + 1 total row -> last row = 7
        var lastRow = wsDaily.LastRowUsed()?.RowNumber() ?? 0;
        lastRow.Should().BeGreaterThanOrEqualTo(6);
    }

    [Theory]
    [InlineData("timesheet")]
    [InlineData("tasks")]
    [InlineData("members")]
    public async Task ReportService_ExportExcelAsync_AllTypes_ProducesValidWorkbooksAcrossCompanies(string type)
    {
        using var context = CreateInMemoryDbContext();
        var reportService = new ReportService(context);

        var filter = new ReportFilter(null, null, null, null, null);
        var bytes = await reportService.ExportExcelAsync(type, filter, companyId: null, currentUserId: "admin-1", isAdmin: true);

        bytes.Should().NotBeNullOrEmpty();

        using var ms = new MemoryStream(bytes);
        using var wb = new XLWorkbook(ms);
        wb.Worksheets.Count.Should().Be(1);
        wb.Worksheets.First().LastRowUsed()!.RowNumber().Should().BeGreaterThan(4);
    }
}
