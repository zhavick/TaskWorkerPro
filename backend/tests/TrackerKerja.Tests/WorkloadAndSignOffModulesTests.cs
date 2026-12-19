using ClosedXML.Excel;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Domain.Enums;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;
using TrackerKerja.WebApi.Controllers;
using Xunit;
using DomainTaskStatus = TrackerKerja.Domain.Enums.TaskStatus;

namespace TrackerKerja.Tests;

public class WorkloadAndSignOffModulesTests : IDisposable
{
    private readonly DbContextOptions<AppDbContext> _options;
    private readonly AppDbContext _context;
    private readonly FakeTenantService _adminTenant;
    private readonly FakeTenantService _vendorPmTenant;
    private readonly FakeTenantService _vendorStaffTenant;
    private readonly FakeTenantService _clientRepTenant;

    public WorkloadAndSignOffModulesTests()
    {
        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _adminTenant = new FakeTenantService(1, "WCH", "usr-admin", isAdmin: true, isProjectManager: false);
        _vendorPmTenant = new FakeTenantService(1, "WCH", "usr-pm", isAdmin: false, isProjectManager: true);
        _vendorStaffTenant = new FakeTenantService(1, "WCH", "usr-staff", isAdmin: false, isProjectManager: false);
        _clientRepTenant = new FakeTenantService(2, "TUGU", "usr-client-rep", isAdmin: false, isProjectManager: false);

        _context = new AppDbContext(_options, _adminTenant);

        // Seed Vendor Company (1) & Client Company (2)
        var vendorCompany = new Company
        {
            Id = 1,
            Name = "Wahana Central Holding",
            Code = "WCH",
            EnableWorkload = true,
            EnableSignOff = true
        };
        var clientCompany = new Company
        {
            Id = 2,
            Name = "PT Tugu Pratama Indonesia",
            Code = "TUGU",
            CreatedByCompanyId = 1,
            EnableWorkload = true,
            EnableSignOff = true
        };
        _context.Companies.AddRange(vendorCompany, clientCompany);

        // Seed Users & Skills
        var adminUser = new AppUser
        {
            Id = "usr-admin",
            FullName = "Super Admin",
            Email = "admin@wch.local",
            JobTitle = "Administrator",
            CompanyId = 1,
            IsApproved = true,
            IsActive = true
        };
        var pmUser = new AppUser
        {
            Id = "usr-pm",
            FullName = "Rina Project Manager",
            Email = "pm@wch.local",
            JobTitle = "Project Manager",
            CompanyId = 1,
            IsApproved = true,
            IsActive = true
        };
        var staffUser = new AppUser
        {
            Id = "usr-staff",
            FullName = "Budi Backend Dev",
            Email = "budi@wch.local",
            JobTitle = "Backend Engineer",
            CompanyId = 1,
            IsApproved = true,
            IsActive = true
        };
        var clientUser = new AppUser
        {
            Id = "usr-client-rep",
            FullName = "Sari Direktur IT Klien",
            Email = "sari@tugu.co.id",
            JobTitle = "VP IT Governance",
            CompanyId = 2,
            IsApproved = true,
            IsActive = true
        };
        _context.Users.AddRange(adminUser, pmUser, staffUser, clientUser);

        _context.UserSkills.AddRange(
            new UserSkill { UserId = "usr-staff", Name = ".NET Core", Percentage = 90 },
            new UserSkill { UserId = "usr-pm", Name = "Agile Scrum", Percentage = 85 }
        );

        // Seed Project linked to ClientCompanyId = 2
        var project = new Project
        {
            Id = 101,
            Name = "Implementasi ERP Fase 2",
            CompanyId = 1,
            ClientCompanyId = 2,
            ClientName = "PT Tugu Pratama Indonesia",
            ProjectManagerId = "usr-pm",
            Status = ProjectStatus.Active
        };
        _context.Projects.Add(project);

        // Seed Tasks
        var baseStart = new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.Zero); // Monday
        _context.Tasks.AddRange(
            new WorkTask
            {
                Id = 1001,
                Title = "Desain Skema Database",
                CompanyId = 1,
                ProjectId = 101,
                CreatedByUserId = "usr-pm",
                AssignedToUserId = "usr-staff",
                Status = DomainTaskStatus.InProgress,
                Priority = TaskPriority.High,
                Progress = 50,
                StartDate = baseStart,
                DueDate = baseStart.AddDays(3)
            },
            new WorkTask
            {
                Id = 1002,
                Title = "Implementasi REST API",
                CompanyId = 1,
                ProjectId = 101,
                CreatedByUserId = "usr-pm",
                AssignedToUserId = "usr-staff",
                Status = DomainTaskStatus.Todo,
                Priority = TaskPriority.High,
                Progress = 0,
                StartDate = baseStart.AddDays(1), // overlaps predecessor -> schedule conflict!
                DueDate = baseStart.AddDays(4)
            },
            new WorkTask
            {
                Id = 1003,
                Title = "Integrasi UI Frontend",
                CompanyId = 1,
                ProjectId = 101,
                CreatedByUserId = "usr-pm",
                AssignedToUserId = null, // Unassigned task for Workload Planner
                Status = DomainTaskStatus.Todo,
                Priority = TaskPriority.Medium,
                Progress = 0,
                StartDate = baseStart.AddDays(4),
                DueDate = baseStart.AddDays(6)
            }
        );

        _context.SaveChanges();
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    // =========================================================================
    // 1. GANTT CHART, TASK DEPENDENCY & WORKLOAD PLANNER TESTS
    // =========================================================================

    [Fact]
    public async Task WorkloadPlanner_CreateDependencies_ShouldDetectCircularDependency_AndComputeGanttConflict()
    {
        using var pmCtx = new AppDbContext(_options, _vendorPmTenant);
        var controller = new WorkloadPlannerController(pmCtx, _vendorPmTenant);

        // 1. Create A (1001) -> B (1002)
        var res1 = await controller.CreateDependency(new CreateTaskDependencyRequest(
            PredecessorTaskId: 1001,
            SuccessorTaskId: 1002,
            DependencyType: "FinishToStart",
            LagDays: 0,
            Notes: "API menunggu skema DB selesai"
        )) as OkObjectResult;
        res1.Should().NotBeNull();
        res1!.StatusCode.Should().Be(200);

        // 2. Create B (1002) -> C (1003)
        var res2 = await controller.CreateDependency(new CreateTaskDependencyRequest(
            PredecessorTaskId: 1002,
            SuccessorTaskId: 1003,
            DependencyType: "FinishToStart",
            LagDays: 1,
            Notes: "UI menunggu REST API"
        )) as OkObjectResult;
        res2.Should().NotBeNull();

        // 3. Attempt transitive cycle C (1003) -> A (1001) -> MUST fail with 400 BadRequest
        var cycleRes = await controller.CreateDependency(new CreateTaskDependencyRequest(
            PredecessorTaskId: 1003,
            SuccessorTaskId: 1001,
            DependencyType: "FinishToStart"
        )) as BadRequestObjectResult;
        cycleRes.Should().NotBeNull();
        cycleRes!.StatusCode.Should().Be(400);

        // 4. Verify Gantt endpoint reports blocked tasks & schedule conflict
        var ganttRes = await controller.GetGanttData(projectId: 101) as OkObjectResult;
        ganttRes.Should().NotBeNull();
        var ganttJson = JsonSerializer.Serialize(ganttRes!.Value);
        ganttJson.Should().Contain("\"totalDependencies\":2");
        ganttJson.Should().Contain("\"isBlocked\":true");
        ganttJson.Should().Contain("\"hasScheduleConflict\":true");
    }

    [Fact]
    public async Task WorkloadPlanner_GetTeamCapacity_SkillFilter_And_AllocateUnassignedTask_ShouldSucceed()
    {
        using var pmCtx = new AppDbContext(_options, _vendorPmTenant);
        var controller = new WorkloadPlannerController(pmCtx, _vendorPmTenant);

        var weekStart = new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.Zero);
        var capRes = await controller.GetTeamCapacity(skill: ".NET", weekStart: weekStart) as OkObjectResult;
        capRes.Should().NotBeNull();

        var capJson = JsonSerializer.Serialize(capRes!.Value);
        capJson.Should().Contain("Budi Backend Dev");
        capJson.Should().NotContain("Rina Project Manager"); // filtered out by skill ".NET"
        capJson.Should().Contain("\"unassignedTasksCount\":1");

        // Allocate unassigned task #1003 to usr-pm via Gantt schedule update
        var allocRes = await controller.UpdateTaskScheduleAndAssignee(1003, new UpdateGanttTaskScheduleRequest(
            AssignedToUserId: "usr-pm",
            Progress: 25
        )) as OkObjectResult;
        allocRes.Should().NotBeNull();

        var updatedTask = await pmCtx.Tasks.FindAsync(1003);
        updatedTask!.AssignedToUserId.Should().Be("usr-pm");
        updatedTask.Progress.Should().Be(25);
    }

    [Fact]
    public async Task WorkloadPlanner_ExcelExportAndImport_And_ModuleMatrixGuard_ShouldWork()
    {
        using var pmCtx = new AppDbContext(_options, _vendorPmTenant);
        var controller = new WorkloadPlannerController(pmCtx, _vendorPmTenant);

        // Build an Excel workbook in memory to import 1001 -> 1003 dependency
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Task_Dependencies");
        ws.Cell(1, 1).Value = "PredecessorTaskId";
        ws.Cell(1, 2).Value = "PredecessorTitle";
        ws.Cell(1, 3).Value = "SuccessorTaskId";
        ws.Cell(1, 4).Value = "SuccessorTitle";
        ws.Cell(1, 5).Value = "DependencyType";
        ws.Cell(1, 6).Value = "LagDays";
        ws.Cell(1, 7).Value = "Notes";

        ws.Cell(2, 1).Value = 1001;
        ws.Cell(2, 2).Value = "Desain Skema Database";
        ws.Cell(2, 3).Value = 1003;
        ws.Cell(2, 4).Value = "Integrasi UI Frontend";
        ws.Cell(2, 5).Value = "StartToStart";
        ws.Cell(2, 6).Value = 2;
        ws.Cell(2, 7).Value = "Impor via unit test";

        using var uploadStream = new MemoryStream();
        wb.SaveAs(uploadStream);
        var bytes = uploadStream.ToArray();
        using var formStream = new MemoryStream(bytes);
        var formFile = new FormFile(formStream, 0, bytes.Length, "file", "import_deps.xlsx")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
        };

        var importRes = await controller.ImportExcel(formFile) as OkObjectResult;
        importRes.Should().NotBeNull();

        var importedDep = await pmCtx.TaskDependencies.FirstOrDefaultAsync(d => d.PredecessorTaskId == 1001 && d.SuccessorTaskId == 1003);
        importedDep.Should().NotBeNull();
        importedDep!.DependencyType.Should().Be("StartToStart");
        importedDep.LagDays.Should().Be(2);

        var importLog = await pmCtx.ImportLogs.FirstOrDefaultAsync(l => l.FileName == "import_deps.xlsx");
        importLog.Should().NotBeNull();
        importLog!.SuccessRows.Should().Be(1);

        // Export Excel should produce valid 3-sheet workbook
        var exportFile = await controller.ExportExcel(101) as FileContentResult;
        exportFile.Should().NotBeNull();
        exportFile!.FileContents.Should().NotBeEmpty();
        using var exportedWb = new XLWorkbook(new MemoryStream(exportFile.FileContents));
        exportedWb.Worksheets.Count.Should().Be(3);

        // Disable EnableWorkload on Company 1 -> non-admin gets 403 Forbidden
        var comp1 = await _context.Companies.FindAsync(1);
        comp1!.EnableWorkload = false;
        await _context.SaveChangesAsync();

        var forbiddenRes = await controller.GetGanttData() as ObjectResult;
        forbiddenRes.Should().NotBeNull();
        forbiddenRes!.StatusCode.Should().Be(403);

        // Admin still allowed even when company module flag is disabled
        var adminController = new WorkloadPlannerController(_context, _adminTenant);
        var adminOk = await adminController.GetGanttData() as OkObjectResult;
        adminOk.Should().NotBeNull();
        adminOk!.StatusCode.Should().Be(200);
    }

    // =========================================================================
    // 2. SIGN-OFF DELIVERABLE / UAT & BAST DIGITAL TESTS
    // =========================================================================

    [Fact]
    public async Task SignOffs_FullClientAcceptanceLifecycle_RevisionAndDigitalSealApproval_ShouldSucceed()
    {
        using var vendorPmCtx = new AppDbContext(_options, _vendorPmTenant);
        var vendorController = new SignOffsController(vendorPmCtx, _vendorPmTenant);

        // 1. Vendor PM creates UAT & BAST draft
        var createRes = await vendorController.CreateSignOff(new CreateSignOffRequest(
            Title: "BAST Modul Core ERP Fase 2",
            SignOffType: "UAT & BAST",
            ProjectId: 101,
            ClientCompanyId: 2,
            ClientName: "PT Tugu Pratama Indonesia",
            MilestoneName: "Go-Live Fase 2",
            Description: "Serah terima seluruh fitur modul akuntansi & pelaporan.",
            DeliverableItemsJson: "[{\"item\":\"Modul Jurnal Umum\",\"passed\":true},{\"item\":\"Laporan Neraca\",\"passed\":true}]",
            ClientRepresentativeName: "Sari Direktur IT Klien",
            ClientRepresentativeTitle: "VP IT Governance",
            SubmitImmediately: false
        )) as OkObjectResult;
        createRes.Should().NotBeNull();

        var signOff = await _context.DeliverableSignOffs.IgnoreQueryFilters().FirstAsync();
        signOff.DocumentNumber.Should().StartWith("BAST-");
        signOff.Status.Should().Be(SignOffStatus.Draft);

        // 2. Vendor PM submits for client approval
        var submitRes = await vendorController.SubmitForApproval(signOff.Id) as OkObjectResult;
        submitRes.Should().NotBeNull();

        // 3. Vendor PM (creator company) CANNOT approve when ClientCompanyId = 2 is designated
        var unauthorizedApprove = await vendorController.ProcessClientDecision(signOff.Id, new SignOffDecisionRequest(
            Decision: "Approve",
            Notes: "Self approve attempt"
        )) as ObjectResult;
        unauthorizedApprove.Should().NotBeNull();
        unauthorizedApprove!.StatusCode.Should().Be(403);

        // 4. Client Company Representative (CompanyId = 2) requests revision first
        using var clientCtx = new AppDbContext(_options, _clientRepTenant);
        var clientController = new SignOffsController(clientCtx, _clientRepTenant);

        var revRes = await clientController.ProcessClientDecision(signOff.Id, new SignOffDecisionRequest(
            Decision: "RequestRevision",
            Notes: "Mohon lampirkan hasil uji performa 500 user konkuren."
        )) as OkObjectResult;
        revRes.Should().NotBeNull();

        // 5. Vendor PM resubmits (fresh request scope) -> RevisionCount increments to 1
        using var vendorResubmitCtx = new AppDbContext(_options, _vendorPmTenant);
        var vendorResubmitController = new SignOffsController(vendorResubmitCtx, _vendorPmTenant);
        var resubmitRes = await vendorResubmitController.SubmitForApproval(signOff.Id) as OkObjectResult;
        resubmitRes.Should().NotBeNull();

        // 6. Client Representative approves (fresh request scope) -> Status = Approved & 64-char SHA-256 DigitalSignatureHash generated!
        using var clientApproveCtx = new AppDbContext(_options, _clientRepTenant);
        var clientApproveController = new SignOffsController(clientApproveCtx, _clientRepTenant);
        var approveRes = await clientApproveController.ProcessClientDecision(signOff.Id, new SignOffDecisionRequest(
            Decision: "Approve",
            Notes: "Seluruh skenario UAT & uji beban telah memenuhi standar produksi.",
            ClientRepresentativeName: "Sari Direktur IT Klien",
            ClientRepresentativeTitle: "VP IT Governance"
        )) as OkObjectResult;
        approveRes.Should().NotBeNull();

        var finalEntity = await _context.DeliverableSignOffs
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Include(s => s.Histories)
            .FirstAsync(s => s.Id == signOff.Id);

        finalEntity.Status.Should().Be(SignOffStatus.Approved);
        finalEntity.RevisionCount.Should().Be(1);
        finalEntity.DigitalSignatureHash.Should().NotBeNullOrWhiteSpace();
        finalEntity.DigitalSignatureHash!.Length.Should().Be(64);
        finalEntity.ReviewedByUserId.Should().Be("usr-client-rep");
        finalEntity.Histories.Select(h => h.Action).Should().Contain(new[]
        {
            "Created", "Submitted", "RevisionRequested", "Resubmitted", "Approved"
        });

        // 7. Approved & digitally sealed BAST cannot be edited anymore
        using var vendorAfterCtx = new AppDbContext(_options, _vendorPmTenant);
        var vendorAfterController = new SignOffsController(vendorAfterCtx, _vendorPmTenant);
        var editAfterApprove = await vendorAfterController.UpdateSignOff(signOff.Id, new UpdateSignOffRequest(
            Title: "Judul Diubah Setelah Disetujui"
        )) as BadRequestObjectResult;
        editAfterApprove.Should().NotBeNull();
        editAfterApprove!.StatusCode.Should().Be(400);
    }

    [Fact]
    public async Task SignOffs_ExcelImportExport_And_EnableSignOffGuard_ShouldWork()
    {
        using var pmCtx = new AppDbContext(_options, _vendorPmTenant);
        var controller = new SignOffsController(pmCtx, _vendorPmTenant);

        // Download template and import back
        var tplResult = await controller.DownloadImportTemplate() as FileContentResult;
        tplResult.Should().NotBeNull();
        tplResult!.FileContents.Should().NotBeEmpty();

        using var uploadStream = new MemoryStream(tplResult.FileContents);
        var formFile = new FormFile(uploadStream, 0, tplResult.FileContents.Length, "file", "import_uat_bast.xlsx")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
        };

        var importRes = await controller.ImportExcel(formFile) as OkObjectResult;
        importRes.Should().NotBeNull();

        var importedSignOff = await pmCtx.DeliverableSignOffs.FirstOrDefaultAsync(s => s.Title.Contains("Serah Terima UAT Modul Pembayaran"));
        importedSignOff.Should().NotBeNull();
        importedSignOff!.DeliverableItemsJson.Should().Contain("Login & Otorisasi Role");

        var exportRes = await controller.ExportExcel() as FileContentResult;
        exportRes.Should().NotBeNull();
        exportRes!.FileContents.Should().NotBeEmpty();

        // Disable EnableSignOff on Company 1 -> non-admin vendor user blocked from creating new sign-offs
        var comp1 = await _context.Companies.FindAsync(1);
        comp1!.EnableSignOff = false;
        await _context.SaveChangesAsync();

        var forbiddenCreate = await controller.CreateSignOff(new CreateSignOffRequest(Title: "Blocked SignOff")) as ObjectResult;
        forbiddenCreate.Should().NotBeNull();
        forbiddenCreate!.StatusCode.Should().Be(403);
    }

    // =========================================================================
    // 3. COMPANY MODULE MATRIX, AUDIT TRAIL & SQL DUMP IMPORT/EXPORT TESTS
    // =========================================================================

    [Fact]
    public async Task CompanyModuleMatrix_AuditModules_And_SqlDumpParser_ShouldIncludeWorkloadAndSignOff()
    {
        // 1. Company Module Matrix bulk update
        var companiesController = new CompaniesController(_context, _adminTenant);
        var bulkReq = new BulkUpdateCompanyModuleMatrixRequest(new List<CompanyModuleItemRequest>
        {
            new CompanyModuleItemRequest(
                CompanyId: 1,
                EnableDms: true,
                EnableTicketing: true,
                EnableInvoicing: true,
                EnableWorkload: false,
                EnableSignOff: true
            ),
            new CompanyModuleItemRequest(
                CompanyId: 2,
                EnableDms: true,
                EnableTicketing: false,
                EnableInvoicing: false,
                EnableWorkload: true,
                EnableSignOff: false
            )
        });

        var bulkRes = await companiesController.BulkUpdateModuleMatrix(bulkReq) as OkObjectResult;
        bulkRes.Should().NotBeNull();

        var matrixRes = await companiesController.GetModuleMatrix() as OkObjectResult;
        matrixRes.Should().NotBeNull();
        var matrixList = matrixRes!.Value!.GetType().GetProperty("data")?.GetValue(matrixRes.Value) as List<CompanyModuleMatrixDto>;
        matrixList.Should().NotBeNull();
        matrixList!.First(c => c.CompanyId == 1).EnableWorkload.Should().BeFalse();
        matrixList!.First(c => c.CompanyId == 1).EnableSignOff.Should().BeTrue();
        matrixList!.First(c => c.CompanyId == 2).EnableWorkload.Should().BeTrue();
        matrixList!.First(c => c.CompanyId == 2).EnableSignOff.Should().BeFalse();

        // 2. AuditLogsController available modules list
        var auditController = new AuditLogsController(_context);
        var modulesRes = auditController.GetAvailableModules() as OkObjectResult;
        modulesRes.Should().NotBeNull();
        var modulesJson = JsonSerializer.Serialize(
            modulesRes!.Value,
            new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        modulesJson.Should().Contain("Gantt & Beban Kerja Tim");
        modulesJson.Should().Contain("UAT & BAST Digital");

        // 3. SqlDumpImportParser parses enable_workload, enable_sign_off, task_dependencies & deliverable_sign_offs
        var sampleSql = @"
INSERT INTO companies (id, name, code, enable_dms, enable_ticketing, enable_invoicing, enable_workload, enable_sign_off)
VALUES (10, 'PT Nusantara Digital', 'NSD', true, true, true, false, true);

INSERT INTO task_dependencies (id, company_id, project_id, predecessor_task_id, successor_task_id, dependency_type, lag_days, notes)
VALUES (55, 10, 101, 1001, 1002, 'FinishToStart', 2, 'SQL Dump Dependency');

INSERT INTO deliverable_sign_offs (id, document_number, title, sign_off_type, status, company_id, client_name, digital_signature_hash, revision_count)
VALUES (77, 'BAST-202612-0001', 'BAST Akhir Proyek', 'UAT & BAST', 3, 10, 'PT Klien Utama', 'abcdef1234567890', 1);

INSERT INTO deliverable_sign_off_histories (id, sign_off_id, actor_name, action, notes)
VALUES (88, 77, 'Direktur Klien', 'Approved', 'Disetujui penuh');
";

        var parsed = SqlDumpImportParser.Parse(sampleSql);
        parsed.Data.Companies.Should().ContainSingle(c => c.Code == "NSD" && c.EnableWorkload == false && c.EnableSignOff == true);
        parsed.Data.TaskDependencies.Should().ContainSingle(d => d.PredecessorTaskId == 1001 && d.SuccessorTaskId == 1002 && d.LagDays == 2);
        parsed.Data.DeliverableSignOffs.Should().ContainSingle(s => s.DocumentNumber == "BAST-202612-0001" && s.Status == SignOffStatus.Approved && s.RevisionCount == 1);
        parsed.Data.DeliverableSignOffHistories.Should().ContainSingle(h => h.SignOffId == 77 && h.Action == "Approved");
    }

    private sealed class FakeTenantService : ICurrentTenantService
    {
        public FakeTenantService(int? companyId, string? companyCode, string? userId, bool isAdmin, bool isProjectManager)
        {
            CompanyId = companyId;
            CompanyCode = companyCode;
            UserId = userId;
            IsAdmin = isAdmin;
            IsProjectManager = isProjectManager;
        }

        public int? CompanyId { get; }
        public string? CompanyCode { get; }
        public string? UserId { get; }
        public bool IsAdmin { get; }
        public bool IsProjectManager { get; }
        public bool IsPurgeAdmin => IsAdmin;
    }
}
