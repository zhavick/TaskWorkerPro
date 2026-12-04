using FluentAssertions;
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

public class DuplicateTaskDetectionTests
{
    private class FakeTenantService : ICurrentTenantService
    {
        public FakeTenantService(int? companyId, string? companyCode, string? userId, bool isAdmin)
        {
            CompanyId = companyId;
            CompanyCode = companyCode;
            UserId = userId;
            IsAdmin = isAdmin;
        }

        public int? CompanyId { get; }
        public string? CompanyCode { get; }
        public string? UserId { get; }
        public bool IsAdmin { get; }
    }

    private readonly AppDbContext _context;
    private readonly FakeTenantService _tenantService;

    public DuplicateTaskDetectionTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _tenantService = new FakeTenantService(10, "WCH", "admin-1", true);
        _context = new AppDbContext(options, _tenantService);

        _context.Companies.Add(new Company { Id = 10, Name = "Wahana Holding", Code = "WCH" });
        _context.Users.Add(new AppUser
        {
            Id = "user-1",
            Email = "john@wahana.com",
            FullName = "John Doe",
            CompanyId = 10,
            IsApproved = true
        });
        _context.Projects.Add(new Project { Id = 1, Name = "Proyek Alpha", CompanyId = 10 });
        _context.SaveChanges();
    }

    [Fact]
    public async Task Dashboard_GetStats_WhenDuplicateTasksExist_ShouldReportDuplicateWarning()
    {
        // Arrange: Seed 1 primary task + 1 duplicate clone
        var now = DateTimeOffset.UtcNow;
        _context.Tasks.AddRange(
            new WorkTask
            {
                Id = 100,
                Title = "Implementasi Fitur Export Excel",
                Description = "Ekspor data ke excel",
                CompanyId = 10,
                ProjectId = 1,
                AssignedToUserId = "user-1",
                Status = Domain.Enums.TaskStatus.InProgress,
                Priority = TaskPriority.High,
                CreatedAt = now.AddHours(-2)
            },
            new WorkTask
            {
                Id = 101, // Redundant clone
                Title = "Implementasi Fitur Export Excel",
                Description = "Ekspor data ke excel",
                CompanyId = 10,
                ProjectId = 1,
                AssignedToUserId = "user-1",
                Status = Domain.Enums.TaskStatus.InProgress,
                Priority = TaskPriority.High,
                CreatedAt = now.AddHours(-1)
            }
        );
        await _context.SaveChangesAsync();

        var controller = new DashboardController(_context, _tenantService);

        // Act
        var result = await controller.GetStats() as OkObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var data = result.Value.GetType().GetProperty("data")?.GetValue(result.Value);
        data.Should().NotBeNull();

        var integrity = data!.GetType().GetProperty("integrity")?.GetValue(data);
        integrity.Should().NotBeNull();

        var dupCount = (int)(integrity!.GetType().GetProperty("duplicateTasksCount")?.GetValue(integrity) ?? 0);
        var dupGroups = (int)(integrity!.GetType().GetProperty("duplicateGroupsCount")?.GetValue(integrity) ?? 0);

        dupCount.Should().Be(1);
        dupGroups.Should().Be(1);
    }

    [Fact]
    public async Task Dashboard_GetDuplicateTasks_ShouldIdentifyPrimaryAndDuplicateCopies()
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        _context.Tasks.AddRange(
            new WorkTask
            {
                Id = 200,
                Title = "Desain Skema Database",
                CompanyId = 10,
                ProjectId = 1,
                AssignedToUserId = "user-1",
                CreatedAt = now.AddHours(-5)
            },
            new WorkTask
            {
                Id = 201, // Clone 1
                Title = "Desain Skema Database",
                CompanyId = 10,
                ProjectId = 1,
                AssignedToUserId = "user-1",
                CreatedAt = now.AddHours(-4)
            },
            new WorkTask
            {
                Id = 202, // Clone 2
                Title = "Desain Skema Database",
                CompanyId = 10,
                ProjectId = 1,
                AssignedToUserId = "user-1",
                CreatedAt = now.AddHours(-3)
            }
        );
        await _context.SaveChangesAsync();

        var controller = new DashboardController(_context, _tenantService);

        // Act
        var result = await controller.GetDuplicateTasks() as OkObjectResult;

        // Assert
        result.Should().NotBeNull();
        var summary = result!.Value.GetType().GetProperty("data")?.GetValue(result.Value) as DuplicateTasksSummaryDto;
        summary.Should().NotBeNull();
        summary!.TotalDuplicateGroups.Should().Be(1);
        summary.TotalRedundantTasks.Should().Be(2);

        var grp = summary.Groups.First();
        grp.PrimaryTask.Id.Should().Be(200); // Earliest
        grp.DuplicateCopies.Should().HaveCount(2);
        grp.DuplicateCopies.Select(d => d.Id).Should().Contain(new[] { 201, 202 });
    }

    [Fact]
    public async Task Dashboard_CleanupDuplicateTasks_ShouldDeleteRedundantCopiesAndRelinkSessions()
    {
        // Arrange
        var now = DateTimeOffset.UtcNow;
        _context.Tasks.AddRange(
            new WorkTask
            {
                Id = 300,
                Title = "Testing Integrasi API",
                CompanyId = 10,
                ProjectId = 1,
                AssignedToUserId = "user-1",
                CreatedAt = now.AddHours(-2)
            },
            new WorkTask
            {
                Id = 301, // Duplicate to delete
                Title = "Testing Integrasi API",
                CompanyId = 10,
                ProjectId = 1,
                AssignedToUserId = "user-1",
                CreatedAt = now.AddHours(-1)
            }
        );

        // Session attached to duplicate clone
        _context.Sessions.Add(new WorkSession
        {
            Id = 501,
            TaskId = 301,
            UserId = "user-1",
            StartTime = now.AddMinutes(-30),
            Duration = 1800
        });

        await _context.SaveChangesAsync();

        var controller = new DashboardController(_context, _tenantService);

        // Act
        var result = await controller.CleanupDuplicateTasks(new CleanupDuplicateTasksRequest(CompanyId: 10)) as OkObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        // Primary task 300 still exists
        var primary = await _context.Tasks.FirstOrDefaultAsync(t => t.Id == 300);
        primary.Should().NotBeNull();

        // Duplicate clone 301 deleted
        var clone = await _context.Tasks.FirstOrDefaultAsync(t => t.Id == 301);
        clone.Should().BeNull();

        // Session 501 re-pointed to primary task 300
        var session = await _context.Sessions.FirstOrDefaultAsync(s => s.Id == 501);
        session.Should().NotBeNull();
        session!.TaskId.Should().Be(300);
    }

    [Fact]
    public async Task TasksController_CreateTask_WhenExactDuplicateExists_ShouldReject()
    {
        // Arrange
        _context.Tasks.Add(new WorkTask
        {
            Id = 400,
            Title = "Rapat Koordinasi Mingguan",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "user-1"
        });
        await _context.SaveChangesAsync();

        var controller = new TasksController(_context, _tenantService);

        var request = new CreateTaskRequest(
            Title: "Rapat Koordinasi Mingguan",
            Description: "Rapat rutin",
            Priority: TaskPriority.Medium,
            Status: Domain.Enums.TaskStatus.Todo,
            Progress: 0,
            Milestone: null,
            Obstacle: null,
            Solution: null,
            ProjectId: 1,
            CategoryId: null,
            AssignedToUserId: "user-1",
            ParentTaskId: null,
            StartDate: null,
            DueDate: null
        );

        // Act
        var result = await controller.CreateTask(request) as BadRequestObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(400);

        // Total tasks remains 1, does not multiply
        var total = await _context.Tasks.CountAsync(t => t.Title == "Rapat Koordinasi Mingguan");
        total.Should().Be(1);
    }

    [Fact]
    public async Task TasksController_GetDuplicateTasks_SupportsExactAndTitleMatchModes()
    {
        var now = DateTimeOffset.UtcNow;
        _context.Projects.Add(new Project { Id = 2, Name = "Proyek Beta", CompanyId = 10 });
        _context.Tasks.AddRange(
            new WorkTask
            {
                Id = 601,
                Title = "Integrasi Payment Gateway",
                CompanyId = 10,
                ProjectId = 1,
                AssignedToUserId = "user-1",
                CreatedAt = now.AddHours(-3)
            },
            new WorkTask
            {
                Id = 602, // Exact duplicate (same title, project, PIC)
                Title = "Integrasi Payment Gateway",
                CompanyId = 10,
                ProjectId = 1,
                AssignedToUserId = "user-1",
                CreatedAt = now.AddHours(-2)
            },
            new WorkTask
            {
                Id = 603, // Same title in different project
                Title = "Setup CI/CD Pipeline",
                CompanyId = 10,
                ProjectId = 1,
                AssignedToUserId = "user-1",
                CreatedAt = now.AddHours(-2)
            },
            new WorkTask
            {
                Id = 604, // Same title in Project 2
                Title = "Setup CI/CD Pipeline",
                CompanyId = 10,
                ProjectId = 2,
                AssignedToUserId = "user-1",
                CreatedAt = now.AddHours(-1)
            }
        );
        await _context.SaveChangesAsync();

        var controller = new TasksController(_context, _tenantService);

        // Mode exact: only "Integrasi Payment Gateway"
        var exactRes = await controller.GetDuplicateTasks(matchMode: "exact") as OkObjectResult;
        exactRes.Should().NotBeNull();
        var exactSummary = exactRes!.Value!.GetType().GetProperty("data")?.GetValue(exactRes.Value) as DuplicateTasksSummaryDto;
        exactSummary.Should().NotBeNull();
        exactSummary!.TotalDuplicateGroups.Should().Be(1);
        exactSummary.Groups.First().Title.Should().Be("Integrasi Payment Gateway");

        // Mode title: detects both duplicate titles across projects
        var titleRes = await controller.GetDuplicateTasks(matchMode: "title") as OkObjectResult;
        titleRes.Should().NotBeNull();
        var titleSummary = titleRes!.Value!.GetType().GetProperty("data")?.GetValue(titleRes.Value) as DuplicateTasksSummaryDto;
        titleSummary.Should().NotBeNull();
        titleSummary!.TotalDuplicateGroups.Should().Be(2);
        titleSummary.Groups.Select(g => g.Title).Should().Contain(new[] { "Integrasi Payment Gateway", "Setup CI/CD Pipeline" });
    }
}
