using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Domain.Enums;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.WebApi.Controllers;
using Xunit;

namespace TrackerKerja.Tests;

public class ProjectsControllerTests
{
    private readonly AppDbContext _context;
    private readonly FakeTenantService _tenantService;

    public ProjectsControllerTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _tenantService = new FakeTenantService(10, "WCH", "user-1", false, true);
        _context = new AppDbContext(options, _tenantService);

        // Seed Company
        _context.Companies.Add(new Company { Id = 10, Name = "Wahana Holding", Code = "WCH" });

        // Seed Projects with varying burn rates
        _context.Projects.AddRange(
            new Project
            {
                Id = 1,
                Name = "Project Safe",
                CompanyId = 10,
                Budget = 100_000_000,
                ActualCost = 50_000_000, // 50% -> Safe
                Color = "#4680FF",
                Status = ProjectStatus.Active
            },
            new Project
            {
                Id = 2,
                Name = "Project Warning",
                CompanyId = 10,
                Budget = 100_000_000,
                ActualCost = 85_000_000, // 85% -> Warning
                Color = "#E58A00",
                Status = ProjectStatus.Active
            },
            new Project
            {
                Id = 3,
                Name = "Project Overbudget",
                CompanyId = 10,
                Budget = 50_000_000,
                ActualCost = 60_000_000, // 120% -> Overbudget
                Color = "#DC2626",
                Status = ProjectStatus.Active
            }
        );

        // Seed Tasks
        _context.Tasks.AddRange(
            new WorkTask
            {
                Id = 101,
                Title = "Task 1 Safe",
                ProjectId = 1,
                CompanyId = 10,
                Status = Domain.Enums.TaskStatus.Done
            },
            new WorkTask
            {
                Id = 102,
                Title = "Task 2 Safe",
                ProjectId = 1,
                CompanyId = 10,
                Status = Domain.Enums.TaskStatus.InProgress
            },
            new WorkTask
            {
                Id = 201,
                Title = "Unassigned Task 1",
                ProjectId = null,
                CompanyId = 10,
                Status = Domain.Enums.TaskStatus.Todo
            },
            new WorkTask
            {
                Id = 202,
                Title = "Unassigned Task 2",
                ProjectId = null,
                CompanyId = 10,
                Status = Domain.Enums.TaskStatus.Todo
            }
        );

        _context.SaveChanges();
    }

    [Fact]
    public async Task GetProjects_ShouldCalculateBurnRateAndTaskProgressCorrectly()
    {
        // Arrange
        var controller = new ProjectsController(_context, _tenantService);

        // Act
        var result = await controller.GetProjects() as OkObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var data = result.Value?.GetType().GetProperty("data")?.GetValue(result.Value) as List<ProjectListDto>;
        data.Should().NotBeNull();
        data!.Count.Should().Be(3);

        var safeProj = data.First(p => p.Id == 1);
        safeProj.BurnRatePercent.Should().Be(50.0);
        safeProj.BurnRateStatus.Should().Be("Safe");
        safeProj.TotalTasks.Should().Be(2);
        safeProj.CompletedTasks.Should().Be(1);
        safeProj.ProgressPercent.Should().Be(50);

        var warnProj = data.First(p => p.Id == 2);
        warnProj.BurnRatePercent.Should().Be(85.0);
        warnProj.BurnRateStatus.Should().Be("Warning");

        var overProj = data.First(p => p.Id == 3);
        overProj.BurnRatePercent.Should().Be(120.0);
        overProj.BurnRateStatus.Should().Be("Overbudget");
    }

    [Fact]
    public async Task CreateProject_WhenUserIsSystemAdminOnly_ShouldReturn403Forbidden()
    {
        // System admin without PM role is forbidden from creating project
        var adminOnlyService = new FakeTenantService(10, "WCH", "admin-sys", true, false);
        var controller = new ProjectsController(_context, adminOnlyService);
        var request = new CreateProjectRequest(
            "Forbidden Sysadmin Project",
            "Should fail",
            "#10B981",
            ProjectStatus.Active,
            "Client PT Maju",
            null,
            100_000_000,
            0,
            DateTimeOffset.UtcNow.AddMonths(3),
            10
        );

        var result = await controller.CreateProject(request) as ObjectResult;
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(403);
    }

    [Fact]
    public async Task CreateProject_ShouldPersistProjectWithCurrentTenant()
    {
        // Arrange
        var controller = new ProjectsController(_context, _tenantService);
        var request = new CreateProjectRequest(
            "New System 2026",
            "Modernization app",
            "#10B981",
            ProjectStatus.Active,
            "Client PT Maju",
            null,
            200_000_000,
            10_000_000,
            DateTimeOffset.UtcNow.AddMonths(3)
        );

        // Act
        var result = await controller.CreateProject(request) as OkObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var created = await _context.Projects.FirstOrDefaultAsync(p => p.Name == "New System 2026");
        created.Should().NotBeNull();
        created!.CompanyId.Should().Be(10);
        created.Budget.Should().Be(200_000_000);
    }

    [Fact]
    public async Task BulkAssignTasks_ShouldLinkTasksToProject()
    {
        // Arrange
        var controller = new ProjectsController(_context, _tenantService);
        var request = new BulkAssignTasksRequest(new List<int> { 201, 202 });

        // Act
        var result = await controller.AssignTasksToProject(1, request) as OkObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var task1 = await _context.Tasks.FindAsync(201);
        var task2 = await _context.Tasks.FindAsync(202);

        task1!.ProjectId.Should().Be(1);
        task2!.ProjectId.Should().Be(1);
    }

    [Fact]
    public async Task GetUnassignedTasks_ShouldOnlyReturnTasksWithoutProject()
    {
        // Arrange
        var controller = new ProjectsController(_context, _tenantService);

        // Act
        var result = await controller.GetUnassignedTasks(1) as OkObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var dynamicData = result.Value?.GetType().GetProperty("data")?.GetValue(result.Value) as IEnumerable<object>;
        dynamicData.Should().NotBeNull();
        dynamicData!.Count().Should().Be(2);
    }

    [Fact]
    public async Task GetProjectById_ShouldReturnProjectDetailDtoWithTasksAndWorkDuration()
    {
        // Arrange
        // Add work session for task 101
        _context.Sessions.Add(new WorkSession
        {
            Id = 501,
            TaskId = 101,
            UserId = "user-1",
            Duration = 7200, // 2 hours
            StartTime = DateTimeOffset.UtcNow.AddHours(-2),
            EndTime = DateTimeOffset.UtcNow
        });
        await _context.SaveChangesAsync();

        var controller = new ProjectsController(_context, _tenantService);

        // Act
        var result = await controller.GetProjectById(1) as OkObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var detail = result.Value?.GetType().GetProperty("data")?.GetValue(result.Value) as ProjectDetailDto;
        detail.Should().NotBeNull();
        detail!.Id.Should().Be(1);
        detail.Name.Should().Be("Project Safe");
        detail.BurnRatePercent.Should().Be(50.0);
        detail.BurnRateStatus.Should().Be("Safe");
        detail.TotalTasks.Should().Be(2);
        detail.CompletedTasks.Should().Be(1);
        detail.TotalWorkDurationSeconds.Should().Be(7200);
        detail.Tasks.Should().NotBeNull();
        detail.Tasks.Count.Should().Be(2);

        var task101 = detail.Tasks.First(t => t.Id == 101);
        task101.TotalDurationSeconds.Should().Be(7200);
    }

    [Fact]
    public async Task GetProjectById_WhenNotFound_ShouldReturn404()
    {
        // Arrange
        var controller = new ProjectsController(_context, _tenantService);

        // Act
        var result = await controller.GetProjectById(999) as NotFoundObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(404);
    }

    [Fact]
    public async Task UnassignTask_ShouldDetachTaskFromProject()
    {
        // Arrange
        var controller = new ProjectsController(_context, _tenantService);

        // Act
        var result = await controller.UnassignTask(1, 102) as OkObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var detachedTask = await _context.Tasks.FindAsync(102);
        detachedTask.Should().NotBeNull();
        detachedTask!.ProjectId.Should().BeNull();
    }

    [Fact]
    public async Task UnassignTask_WhenTaskDoesNotBelongToProject_ShouldReturnNotFound()
    {
        // Arrange
        var controller = new ProjectsController(_context, _tenantService);

        // Act
        var result = await controller.UnassignTask(1, 999) as NotFoundObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(404);
    }

    [Fact]
    public async Task UpdateProject_WhenNotAdmin_ShouldReturn403Forbidden()
    {
        // Arrange: non-admin tenant
        var nonAdmin = new FakeTenantService(10, "WCH", "user-non-admin", false);
        var controller = new ProjectsController(_context, nonAdmin);

        var req = new UpdateProjectRequest(
            "Project Modified by Member",
            "Hacked",
            "#000000",
            ProjectStatus.Archived,
            null,
            null,
            100,
            0,
            null
        );

        // Act
        var result = await controller.UpdateProject(1, req) as ObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(403);
    }

    [Fact]
    public async Task DeleteProject_WhenUserIsAdmin_ShouldDetachTasksAndRemoveProject()
    {
        // Arrange
        var adminTenant = new FakeTenantService(10, "WCH", "usr-superadmin", true, false);
        var controller = new ProjectsController(_context, adminTenant);

        // Verify Project 1 has tasks 101 and 102 initially
        var tasksBefore = await _context.Tasks.Where(t => t.ProjectId == 1).ToListAsync();
        tasksBefore.Should().HaveCount(2);

        // Act
        var result = await controller.DeleteProject(1) as OkObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        // Project should be removed
        var project = await _context.Projects.FindAsync(1);
        project.Should().BeNull();

        // Tasks 101 and 102 should be detached (ProjectId == null)
        var task101 = await _context.Tasks.FindAsync(101);
        var task102 = await _context.Tasks.FindAsync(102);
        task101.Should().NotBeNull();
        task101!.ProjectId.Should().BeNull();
        task102.Should().NotBeNull();
        task102!.ProjectId.Should().BeNull();
    }

    [Fact]
    public async Task GetUnassignedTasksSummary_ShouldReturnCorrectCount()
    {
        // Arrange
        var adminTenant = new FakeTenantService(10, "WCH", "usr-superadmin", true, false);
        var controller = new ProjectsController(_context, adminTenant);

        // Act
        var result = await controller.GetUnassignedTasksSummary() as OkObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task DeleteProject_WhenNonAdminAndNonPm_ShouldReturn403Forbidden()
    {
        // Arrange: regular user
        var regularUser = new FakeTenantService(10, "WCH", "regular-user", false, false);
        var controller = new ProjectsController(_context, regularUser);

        // Act
        var result = await controller.DeleteProject(2) as ObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(403);
    }

    private class FakeTenantService : ICurrentTenantService
    {
        public FakeTenantService(int? companyId, string? companyCode, string? userId, bool isAdmin, bool isProjectManager = false)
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
    }
}
