using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Domain.Enums;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.WebApi.Controllers;
using Xunit;

namespace TrackerKerja.Tests;

public class ClientCreatorCollaborationTests : IDisposable
{
    private readonly string _tempDir;
    private readonly FakeWebHostEnvironment _env;

    public ClientCreatorCollaborationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "TrackerKerjaCollabTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _env = new FakeWebHostEnvironment { ContentRootPath = _tempDir };
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, true); } catch { }
        }
    }

    private static AppDbContext CreateContext(string dbName, ICurrentTenantService tenant)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new AppDbContext(options, tenant);
    }

    private static void SeedBaseScenario(string dbName)
    {
        var adminTenant = new FakeTenantService(null, null, "usr-superadmin", isAdmin: true, isProjectManager: false);
        using var ctx = CreateContext(dbName, adminTenant);

        var creatorComp = new Company { Id = 1, Name = "Creator Studio", Code = "CRE" };
        var clientComp = new Company { Id = 2, Name = "Client Nusantara", Code = "CLN", CreatedByCompanyId = 1, CreatedByUserId = "usr-cre-pm" };
        var unrelatedComp = new Company { Id = 3, Name = "Unrelated Corp", Code = "UNR" };
        ctx.Companies.AddRange(creatorComp, clientComp, unrelatedComp);

        ctx.Clients.Add(new Client
        {
            Id = 1,
            Name = "Client Nusantara",
            Email = "client@nusantara.local",
            CompanyId = 1,
            SourceCompanyId = 2,
            IsActive = true
        });

        ctx.Users.AddRange(
            new AppUser { Id = "usr-cre-pm", FullName = "PM Creator", Email = "pm@cre.local", JobTitle = "Project Manager", CompanyId = 1, IsApproved = true, IsActive = true },
            new AppUser { Id = "usr-cre-staff", FullName = "Staff Creator", Email = "staff@cre.local", JobTitle = "Software Engineer", CompanyId = 1, IsApproved = true, IsActive = true },
            new AppUser { Id = "usr-cln-staff", FullName = "Staff Client", Email = "staff@cln.local", JobTitle = "Product Owner", CompanyId = 2, IsApproved = true, IsActive = true },
            new AppUser { Id = "usr-unr-staff", FullName = "Staff Unrelated", Email = "staff@unr.local", JobTitle = "Staff", CompanyId = 3, IsApproved = true, IsActive = true }
        );

        var sharedProj = new Project
        {
            Id = 10,
            Name = "Portal Client Shared",
            Description = "Proyek kolaborasi",
            Color = "#6366F1",
            Status = ProjectStatus.Active,
            CompanyId = 1,
            ClientCompanyId = 2,
            IsSharedWithClient = true,
            ClientName = "Client Nusantara",
            ProjectManagerId = "usr-cre-pm"
        };
        var privateProj = new Project
        {
            Id = 11,
            Name = "Internal Creator Only",
            Description = "Proyek internal",
            Color = "#10B981",
            Status = ProjectStatus.Active,
            CompanyId = 1,
            IsSharedWithClient = false,
            ProjectManagerId = "usr-cre-pm"
        };
        ctx.Projects.AddRange(sharedProj, privateProj);
        ctx.ProjectSharedCompanies.Add(new ProjectSharedCompany { Id = 1, ProjectId = 10, CompanyId = 2, SharedByUserId = "usr-cre-pm" });

        ctx.Tasks.AddRange(
            new WorkTask
            {
                Id = 100,
                Title = "Task di Proyek Shared",
                Description = "Desc",
                CompanyId = 1,
                ProjectId = 10,
                Status = Domain.Enums.TaskStatus.InProgress,
                Priority = TaskPriority.High,
                AssignedToUserId = "usr-cre-staff",
                CreatedByUserId = "usr-cre-pm"
            },
            new WorkTask
            {
                Id = 101,
                Title = "Task Internal Creator",
                Description = "Desc",
                CompanyId = 1,
                ProjectId = 11,
                Status = Domain.Enums.TaskStatus.Todo,
                Priority = TaskPriority.Medium,
                AssignedToUserId = "usr-cre-staff",
                CreatedByUserId = "usr-cre-pm"
            }
        );

        ctx.SaveChanges();
    }

    [Fact]
    public async Task CompaniesController_ShouldShowConnectedClientAndCreatorCompanies_AndHideUnrelated()
    {
        var dbName = "CollabComp_" + Guid.NewGuid().ToString("N");
        SeedBaseScenario(dbName);

        var creatorStaffTenant = new FakeTenantService(1, "CRE", "usr-cre-staff", false, false);
        using var creCtx = CreateContext(dbName, creatorStaffTenant);
        var creCtrl = new CompaniesController(creCtx, creatorStaffTenant);

        var creRes = await creCtrl.GetCompanies() as OkObjectResult;
        creRes.Should().NotBeNull();
        var json = System.Text.Json.JsonSerializer.Serialize(creRes!.Value);
        json.Should().Contain("Creator Studio");
        json.Should().Contain("Client Nusantara");
        json.Should().Contain("Perusahaan Client");
        json.Should().NotContain("Unrelated Corp");

        var clientStaffTenant = new FakeTenantService(2, "CLN", "usr-cln-staff", false, false);
        using var clnCtx = CreateContext(dbName, clientStaffTenant);
        var clnCtrl = new CompaniesController(clnCtx, clientStaffTenant);

        var clnRes = await clnCtrl.GetCompanies() as OkObjectResult;
        clnRes.Should().NotBeNull();
        var clnJson = System.Text.Json.JsonSerializer.Serialize(clnRes!.Value);
        clnJson.Should().Contain("Client Nusantara");
        clnJson.Should().Contain("Creator Studio");
        clnJson.Should().Contain("Perusahaan Pembuat");
        clnJson.Should().NotContain("Unrelated Corp");
    }

    [Fact]
    public async Task ProjectsController_SharedProject_AccessibleByClientCompany_BlockedForUnrelated_AndCannotBeDeletedByClient()
    {
        var dbName = "CollabProj_" + Guid.NewGuid().ToString("N");
        SeedBaseScenario(dbName);

        // Client company sees shared project (10) and NOT private project (11)
        var clientTenant = new FakeTenantService(2, "CLN", "usr-cln-staff", false, false);
        using var clnCtx = CreateContext(dbName, clientTenant);
        var clnProjCtrl = new ProjectsController(clnCtx, clientTenant);

        var listRes = await clnProjCtrl.GetProjects() as OkObjectResult;
        listRes.Should().NotBeNull();
        var listJson = System.Text.Json.JsonSerializer.Serialize(listRes!.Value);
        listJson.Should().Contain("Portal Client Shared");
        listJson.Should().NotContain("Internal Creator Only");

        var detailRes = await clnProjCtrl.GetProjectById(10) as OkObjectResult;
        detailRes.Should().NotBeNull();
        var detailJson = System.Text.Json.JsonSerializer.Serialize(detailRes!.Value);
        detailJson.Should().Contain("Task di Proyek Shared");

        // Unrelated company gets 403/404 on shared project 10
        var unrTenant = new FakeTenantService(3, "UNR", "usr-unr-staff", false, false);
        using var unrCtx = CreateContext(dbName, unrTenant);
        var unrProjCtrl = new ProjectsController(unrCtx, unrTenant);
        var unrDetailRes = await unrProjCtrl.GetProjectById(10) as ObjectResult;
        unrDetailRes.Should().NotBeNull();
        unrDetailRes!.StatusCode.Should().BeOneOf(403, 404);

        // Client company cannot delete owner's shared project
        var clnPmTenant = new FakeTenantService(2, "CLN", "usr-cln-staff", false, true);
        using var clnPmCtx = CreateContext(dbName, clnPmTenant);
        var clnPmCtrl = new ProjectsController(clnPmCtx, clnPmTenant);
        var delRes = await clnPmCtrl.DeleteProject(10) as ObjectResult;
        delRes.Should().NotBeNull();
        delRes!.StatusCode.Should().Be(403);
    }

    [Fact]
    public async Task ProjectsController_ShareProject_CanSharePrivateProjectWithClient_AndRejectsUnrelatedCompany()
    {
        var dbName = "CollabShare_" + Guid.NewGuid().ToString("N");
        SeedBaseScenario(dbName);

        var crePmTenant = new FakeTenantService(1, "CRE", "usr-cre-pm", false, true);
        using var creCtx = CreateContext(dbName, crePmTenant);
        var projCtrl = new ProjectsController(creCtx, crePmTenant);

        // Attempt sharing with unrelated company 3 -> 400 BadRequest
        var badShare = await projCtrl.ShareProject(11, new ProjectShareRequest(new List<int> { 3 }, null, true)) as BadRequestObjectResult;
        badShare.Should().NotBeNull();

        // Share internal project 11 with connected client company 2 -> 200 OK
        var goodShare = await projCtrl.ShareProject(11, new ProjectShareRequest(new List<int> { 2 }, 2, true)) as OkObjectResult;
        goodShare.Should().NotBeNull();

        var clientTenant = new FakeTenantService(2, "CLN", "usr-cln-staff", false, false);
        using var clnCtx = CreateContext(dbName, clientTenant);
        var clnProjCtrl = new ProjectsController(clnCtx, clientTenant);
        var clnList = await clnProjCtrl.GetProjects() as OkObjectResult;
        var clnJson = System.Text.Json.JsonSerializer.Serialize(clnList!.Value);
        clnJson.Should().Contain("Internal Creator Only");
    }

    [Fact]
    public async Task MessagesController_CreatorAndClientRegularStaff_CanMessageEachOther_AndSeeRelationshipLabel()
    {
        var dbName = "CollabMsg_" + Guid.NewGuid().ToString("N");
        SeedBaseScenario(dbName);

        var creStaffTenant = new FakeTenantService(1, "CRE", "usr-cre-staff", false, false);
        using var creCtx = CreateContext(dbName, creStaffTenant);
        var creMsgCtrl = new MessagesController(creCtx, creStaffTenant, _env);

        // Creator staff sends message to Client staff
        var sendRes = await creMsgCtrl.SendMessage(new SendUserMessageRequest
        {
            ReceiverId = "usr-cln-staff",
            Subject = "Update Proyek Shared",
            Content = "Silakan review progress portal."
        }) as OkObjectResult;
        sendRes.Should().NotBeNull();
        sendRes!.StatusCode.Should().Be(200);

        // Creator staff contacts list includes Client staff with label "Perusahaan Client", excludes Unrelated staff
        var contactsRes = await creMsgCtrl.GetContacts() as OkObjectResult;
        var contactsJson = System.Text.Json.JsonSerializer.Serialize(contactsRes!.Value);
        contactsJson.Should().Contain("Staff Client");
        contactsJson.Should().Contain("Perusahaan Client");
        contactsJson.Should().NotContain("Staff Unrelated");

        // Client staff replies to Creator staff
        var clnStaffTenant = new FakeTenantService(2, "CLN", "usr-cln-staff", false, false);
        using var clnCtx = CreateContext(dbName, clnStaffTenant);
        var clnMsgCtrl = new MessagesController(clnCtx, clnStaffTenant, _env);

        var replyRes = await clnMsgCtrl.SendMessage(new SendUserMessageRequest
        {
            ReceiverId = "usr-cre-staff",
            Subject = "Re: Update Proyek Shared",
            Content = "Terima kasih, kami cek sekarang."
        }) as OkObjectResult;
        replyRes.Should().NotBeNull();

        // Client staff trying to message unrelated company 3 -> 403 Forbidden
        var forbiddenRes = await clnMsgCtrl.SendMessage(new SendUserMessageRequest
        {
            ReceiverId = "usr-unr-staff",
            Subject = "Halo",
            Content = "Tes akses lintas perusahaan tak terkait"
        }) as ObjectResult;
        forbiddenRes.Should().NotBeNull();
        forbiddenRes!.StatusCode.Should().Be(403);
    }

    [Fact]
    public async Task MembersController_CreatorAndClientUsers_CanViewEachOthersProfile_ReadOnly_WhileUnrelatedIsForbidden()
    {
        var dbName = "CollabMember_" + Guid.NewGuid().ToString("N");
        SeedBaseScenario(dbName);

        var clnStaffTenant = new FakeTenantService(2, "CLN", "usr-cln-staff", false, false);
        using var clnCtx = CreateContext(dbName, clnStaffTenant);
        var membersCtrl = new MembersController(clnCtx, clnStaffTenant);

        // Client user sees both Client & Creator members, not Unrelated
        var listRes = await membersCtrl.GetMembers() as OkObjectResult;
        listRes.Should().NotBeNull();
        var listJson = System.Text.Json.JsonSerializer.Serialize(listRes!.Value);
        listJson.Should().Contain("PM Creator");
        listJson.Should().Contain("Perusahaan Pembuat");
        listJson.Should().NotContain("Staff Unrelated");

        // Client user views Creator PM profile -> 200 OK with canManage = false
        var profileRes = await membersCtrl.GetMemberById("usr-cre-pm") as OkObjectResult;
        profileRes.Should().NotBeNull();
        var profileJson = System.Text.Json.JsonSerializer.Serialize(profileRes!.Value);
        profileJson.Should().Contain("PM Creator");
        profileJson.Should().Contain("\"canManage\":false");
        profileJson.Should().Contain("Perusahaan Pembuat");

        // Client user CANNOT view Unrelated user profile -> ForbidResult
        var unrelatedRes = await membersCtrl.GetMemberById("usr-unr-staff");
        unrelatedRes.Should().BeOfType<ForbidResult>();

        // Client Admin CANNOT edit Creator PM profile -> ForbidResult
        var clnAdminTenant = new FakeTenantService(2, "CLN", "usr-cln-staff", true, false);
        using var clnAdminCtx = CreateContext(dbName, clnAdminTenant);
        var clnAdminCtrl = new MembersController(clnAdminCtx, clnAdminTenant);
        var editPartnerRes = await clnAdminCtrl.UpdateMember("usr-cre-pm", new UpdateMemberRequest("Hacked Name", "Admin", null, null, null, null));
        editPartnerRes.Should().BeOfType<ForbidResult>();
    }

    private class FakeTenantService : ICurrentTenantService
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

    private class FakeWebHostEnvironment : IWebHostEnvironment
    {
        public string WebRootPath { get; set; } = Directory.GetCurrentDirectory();
        public IFileProvider WebRootFileProvider { get; set; } = null!;
        public string ApplicationName { get; set; } = "TrackerKerja.Tests";
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
        public string ContentRootPath { get; set; } = Directory.GetCurrentDirectory();
        public string EnvironmentName { get; set; } = "Development";
    }
}
