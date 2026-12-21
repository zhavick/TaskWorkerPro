using System.Text.Json;
using ClosedXML.Excel;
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

public class CareerImportAndPmChartFixTests
{
    private sealed class FakeTenantService : ICurrentTenantService
    {
        public int? CompanyId { get; set; } = 1;
        public string? CompanyCode { get; set; } = "DEMO";
        public string? UserId { get; set; } = "usr-pm";
        public bool IsAdmin { get; set; } = false;
        public bool IsSuperAdmin { get; set; } = false;
        public bool IsProjectManager { get; set; } = false;
        public bool IsPurgeAdmin => IsAdmin;
    }

    private static AppDbContext CreateDb(ICurrentTenantService tenant)
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"FixTests_{Guid.NewGuid()}")
            .Options;
        return new AppDbContext(opts, tenant);
    }

    [Fact]
    public async Task ProfileController_UpdateProfileDetails_AllowsEmptyPositionAndSavesCareer()
    {
        var tenant = new FakeTenantService { UserId = "usr-career-1" };
        using var db = CreateDb(tenant);
        db.Companies.Add(new Company { Id = 1, Name = "PT Demo", Code = "DEMO" });
        db.Users.Add(new AppUser
        {
            Id = "usr-career-1",
            FullName = "Demo Dev",
            Email = "dev@demo.com",
            UserName = "dev@demo.com",
            CompanyId = 1,
            IsApproved = true
        });
        await db.SaveChangesAsync();

        var controller = new ProfileController(db, tenant);
        var req = new UpdateProfileDetailsRequest(
            Careers: new List<UserCareerItemRequest>
            {
                new("PT Teknologi Maju", 2022, 1, null, null, true, "Senior Engineer", null, "Membangun API")
            },
            Skills: null
        );

        var res = await controller.UpdateProfileDetails(req) as OkObjectResult;
        res.Should().NotBeNull();
        res!.StatusCode.Should().Be(200);

        var saved = await db.UserCareers.Where(c => c.UserId == "usr-career-1").ToListAsync();
        saved.Should().HaveCount(1);
        saved[0].CompanyName.Should().Be("PT Teknologi Maju");
        saved[0].Position.Should().Be("");
    }

    [Fact]
    public async Task ExcelImport_TracksDuplicatesInFileAndDiscrepanciesAccurately()
    {
        var tenant = new FakeTenantService { UserId = "usr-admin", IsAdmin = true };
        using var db = CreateDb(tenant);
        db.Companies.Add(new Company { Id = 1, Name = "PT Demo", Code = "DEMO" });
        db.Users.Add(new AppUser
        {
            Id = "usr-dev",
            FullName = "Budi Dev",
            Email = "budi@demo.com",
            UserName = "budi@demo.com",
            CompanyId = 1,
            IsApproved = true
        });
        await db.SaveChangesAsync();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Tasks");
        ws.Cell(1, 1).Value = "project_name";
        ws.Cell(1, 2).Value = "title";
        ws.Cell(1, 3).Value = "status";
        ws.Cell(1, 4).Value = "developer_emails";

        // Row 2: Task A (Proyek 1)
        ws.Cell(2, 1).Value = "Proyek 1";
        ws.Cell(2, 2).Value = "Implementasi Login";
        ws.Cell(2, 3).Value = "IN_PROGRESS";
        ws.Cell(2, 4).Value = "budi@demo.com";

        // Row 3: Duplicate in file of Row 2
        ws.Cell(3, 1).Value = "Proyek 1";
        ws.Cell(3, 2).Value = "Implementasi Login";
        ws.Cell(3, 3).Value = "DONE";
        ws.Cell(3, 4).Value = "budi@demo.com";

        // Row 4: Same title but different project (Proyek 2 -> must NOT overwrite Proyek 1!)
        ws.Cell(4, 1).Value = "Proyek 2";
        ws.Cell(4, 2).Value = "Implementasi Login";
        ws.Cell(4, 3).Value = "TODO";
        ws.Cell(4, 4).Value = "budi@demo.com";

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        ms.Position = 0;

        var service = new TaskExcelImportService(db);
        var preview = await service.PreviewImportAsync(ms, "test.xlsx", 1);

        preview.TotalRows.Should().Be(3);
        preview.DuplicateInFileCount.Should().Be(1);
        preview.NewCount.Should().Be(2);
        preview.Rows[1].IsDuplicateInFile.Should().BeTrue();
        preview.Rows[1].DuplicateOfRowIndex.Should().Be(1);

        var commit = await service.CommitImportAsync(
            new TaskImportCommitRequest(null, null, null, preview.Rows, CompanyId: 1),
            1);

        commit.TotalProcessed.Should().Be(3);
        commit.TotalCreated.Should().Be(2);
        commit.TotalDuplicatesInFile.Should().Be(1);
        commit.Discrepancies.Should().NotBeNull();
        commit.Discrepancies!.Should().Contain(d => d.Category == "Duplikat di File");
    }

    [Fact]
    public async Task Dashboard_GetProductivityChart_ForProjectManager_IncludesAllTeamMembers()
    {
        var tenant = new FakeTenantService { UserId = "usr-pm", CompanyId = 1, IsAdmin = false, IsProjectManager = true };
        using var db = CreateDb(tenant);
        db.Companies.Add(new Company { Id = 1, Name = "PT Demo", Code = "DEMO" });
        db.Users.AddRange(
            new AppUser { Id = "usr-pm", FullName = "PM User", UserName = "user.pm@demo.com", Email = "user.pm@demo.com", JobTitle = "Project Manager", CompanyId = 1, IsApproved = true },
            new AppUser { Id = "usr-fe", FullName = "Frontend Dev", UserName = "user.ui@demo.com", Email = "user.ui@demo.com", JobTitle = "Frontend", CompanyId = 1, IsApproved = true },
            new AppUser { Id = "usr-be", FullName = "Backend Dev", UserName = "user.be@demo.com", Email = "user.be@demo.com", JobTitle = "Backend", CompanyId = 1, IsApproved = true }
        );
        db.Projects.Add(new Project { Id = 10, Name = "Proyek Web", CompanyId = 1, ProjectManagerId = "usr-pm" });

        var now = DateTimeOffset.UtcNow;
        db.Tasks.AddRange(
            new WorkTask { Id = 1, Title = "PM Planning", CompanyId = 1, ProjectId = 10, AssignedToUserId = "usr-pm", Status = Domain.Enums.TaskStatus.Done, UpdatedAt = now },
            new WorkTask { Id = 2, Title = "UI Dashboard", CompanyId = 1, ProjectId = 10, AssignedToUserId = "usr-fe", Status = Domain.Enums.TaskStatus.Done, UpdatedAt = now },
            new WorkTask { Id = 3, Title = "API Auth", CompanyId = 1, ProjectId = 10, AssignedToUserId = "usr-be", Status = Domain.Enums.TaskStatus.InProgress, UpdatedAt = now }
        );

        // Hanya PM yang punya sesi timesheet 7 hari terakhir; member FE & BE punya tugas (atau sesi)
        db.Sessions.Add(new WorkSession
        {
            Id = 1,
            TaskId = 1,
            UserId = "usr-pm",
            StartTime = now.AddHours(-2),
            EndTime = now.AddHours(-1),
            Duration = 3600,
            CreatedAt = now
        });
        await db.SaveChangesAsync();

        var controller = new DashboardController(db, tenant);
        var result = await controller.GetProductivityChart(days: 7) as OkObjectResult;
        result.Should().NotBeNull();

        var json = JsonSerializer.SerializeToElement(result!.Value);
        var byTeam = json.GetProperty("byTeam");
        byTeam.GetArrayLength().Should().Be(3);

        var names = byTeam.EnumerateArray().Select(e => e.GetProperty("name").GetString()).ToList();
        names.Should().Contain(new[] { "PM User", "Frontend Dev", "Backend Dev" });
    }
}
