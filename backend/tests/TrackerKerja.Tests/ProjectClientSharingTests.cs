using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Domain.Enums;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;
using TrackerKerja.WebApi.Controllers;
using Xunit;

namespace TrackerKerja.Tests;

public class ProjectClientSharingTests
{
    private sealed class StubNotificationService : INotificationService
    {
        private readonly AppDbContext _ctx;
        public StubNotificationService(AppDbContext ctx) => _ctx = ctx;

        public async Task<NotificationDto> SendNotificationAsync(string userId, int companyId, string title, string message, string category = "System", string? actionUrl = null, string? createdByUserId = null)
        {
            var n = new UserNotification
            {
                UserId = userId,
                CompanyId = companyId,
                Title = title,
                Message = message,
                Category = category,
                ActionUrl = actionUrl,
                CreatedByUserId = createdByUserId,
                IsRead = false,
                CreatedAt = DateTimeOffset.UtcNow
            };
            _ctx.UserNotifications.Add(n);
            await _ctx.SaveChangesAsync();
            return new NotificationDto(n.Id, n.UserId, n.CompanyId, n.Title, n.Message, n.Category, n.ActionUrl, n.IsRead, n.ReadAt, n.CreatedAt, n.CreatedByUserId);
        }

        public Task<int> BroadcastCompanyAsync(int companyId, string title, string message, string category = "Announcement", string? actionUrl = null, string? createdByUserId = null)
            => Task.FromResult(0);
    }

    private sealed class StubTenantService : ICurrentTenantService
    {
        public int? CompanyId { get; set; }
        public string? CompanyCode { get; set; }
        public string? UserId { get; set; }
        public bool IsSuperAdmin { get; set; }
        public bool IsAdmin { get; set; }
        public bool IsProjectManager { get; set; }
        public bool IsPurgeAdmin { get; set; }
    }

    private static AppDbContext CreateDbContext(string dbName, ICurrentTenantService tenant)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new AppDbContext(options, tenant);
    }

    private static ProjectsController CreateController(AppDbContext ctx, ICurrentTenantService tenant, INotificationService? notif = null)
    {
        var controller = new ProjectsController(ctx, tenant, notif);
        var claims = new List<Claim>();
        if (!string.IsNullOrEmpty(tenant.UserId))
            claims.Add(new Claim(ClaimTypes.NameIdentifier, tenant.UserId));
        if (tenant.CompanyId.HasValue)
            claims.Add(new Claim("companyId", tenant.CompanyId.Value.ToString()));
        if (tenant.IsAdmin)
            claims.Add(new Claim(ClaimTypes.Role, "Administrator"));
        if (tenant.IsProjectManager)
            claims.Add(new Claim(ClaimTypes.Role, "Project Manager"));

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"))
            }
        };
        return controller;
    }

    [Fact]
    public async Task OwnerCanFetchAllClientCompanies_ShareProject_AndClientLoginUserCanViewProjectInfo()
    {
        var dbName = $"ProjectClientSharing_{Guid.NewGuid():N}";

        // Seed companies, users, project, and tasks
        var seedTenant = new StubTenantService { IsSuperAdmin = true };
        await using (var seedCtx = CreateDbContext(dbName, seedTenant))
        {
            seedCtx.Companies.AddRange(
                new Company { Id = 4, Name = "MaktabIT Technology", Code = "MAKTABIT", ContactEmail = "zhavick@gmail.com" },
                new Company { Id = 6, Name = "Tugu Pratama Insurance", Code = "TUGU", ContactEmail = "finance@tugu.com" },
                new Company { Id = 7, Name = "PT. Elang Fiber Nusantara", Code = "ELANG", ContactEmail = "anggi@elangfiber.com" }
            );

            seedCtx.Users.AddRange(
                new AppUser
                {
                    Id = "usr-pm-maktabit",
                    UserName = "zhavick@gmail.com",
                    Email = "zhavick@gmail.com",
                    FullName = "Zhavick",
                    JobTitle = "Project Manager",
                    CompanyId = 4,
                    PasswordHash = "hashed-pw",
                    IsApproved = true,
                    IsActive = true
                },
                new AppUser
                {
                    Id = "usr-client-tugu-active",
                    UserName = "dewi.lingga@tugu.com",
                    Email = "dewi.lingga@tugu.com",
                    FullName = "Dewi Lingga",
                    JobTitle = "Client PIC",
                    CompanyId = 6,
                    PasswordHash = "hashed-pw",
                    IsApproved = true,
                    IsActive = true
                },
                new AppUser
                {
                    Id = "usr-client-tugu-pending",
                    UserName = "pending@tugu.com",
                    Email = "pending@tugu.com",
                    FullName = "User Pending",
                    JobTitle = "Staff",
                    CompanyId = 6,
                    PasswordHash = "hashed-pw",
                    IsApproved = false,
                    IsActive = true
                },
                new AppUser
                {
                    Id = "usr-other-elang",
                    UserName = "anggi@elangfiber.com",
                    Email = "anggi@elangfiber.com",
                    FullName = "Anggi",
                    JobTitle = "Member",
                    CompanyId = 7,
                    PasswordHash = "hashed-pw",
                    IsApproved = true,
                    IsActive = true
                }
            );

            seedCtx.Projects.Add(new Project
            {
                Id = 101,
                Name = "Portal Klaim Tugu",
                Description = "Proyek implementasi portal klaim",
                CompanyId = 4,
                ProjectManagerId = "usr-pm-maktabit",
                Status = ProjectStatus.Active,
                Budget = 100_000_000m
            });

            seedCtx.Tasks.Add(new WorkTask
            {
                Id = 501,
                Title = "Integrasi API Settlement",
                ProjectId = 101,
                CompanyId = 4,
                AssignedToUserId = "usr-pm-maktabit",
                Status = Domain.Enums.TaskStatus.InProgress,
                Progress = 60
            });

            await seedCtx.SaveChangesAsync();
        }

        // 1. Owner PM (Company 4, non-SuperAdmin) fetches share targets
        var ownerTenant = new StubTenantService
        {
            UserId = "usr-pm-maktabit",
            CompanyId = 4,
            IsSuperAdmin = false,
            IsProjectManager = true
        };
        await using (var ownerCtx = CreateDbContext(dbName, ownerTenant))
        {
            var notifSvc = new StubNotificationService(ownerCtx);
            var ownerCtrl = CreateController(ownerCtx, ownerTenant, notifSvc);

            var targetsRes = await ownerCtrl.GetShareTargets(excludeCompanyId: 4);
            var targetsOk = Assert.IsType<OkObjectResult>(targetsRes);
            var targetsJson = JsonSerializer.Serialize(targetsOk.Value);
            using var targetsDoc = JsonDocument.Parse(targetsJson);
            var targetArr = targetsDoc.RootElement.GetProperty("data");
            Assert.Equal(2, targetArr.GetArrayLength());

            var tugu = targetArr.EnumerateArray().First(c => c.GetProperty("Id").GetInt32() == 6);
            Assert.Equal("Tugu Pratama Insurance", tugu.GetProperty("Name").GetString());
            var tuguUsers = tugu.GetProperty("Users").EnumerateArray().ToList();
            Assert.Equal(2, tuguUsers.Count);
            Assert.Contains(tuguUsers, u => u.GetProperty("Id").GetString() == "usr-client-tugu-active" && u.GetProperty("CanLogin").GetBoolean());
            Assert.Contains(tuguUsers, u => u.GetProperty("Id").GetString() == "usr-client-tugu-pending" && !u.GetProperty("CanLogin").GetBoolean());

            // 2. Owner PM shares project 101 with Company 6 targeting Dewi Lingga
            var shareRes = await ownerCtrl.ShareProject(101, new ProjectShareRequest(
                SharedCompanyIds: new List<int> { 6 },
                ClientCompanyId: 6,
                IsSharedWithClient: true,
                TargetUserIds: new List<string> { "usr-client-tugu-active" }
            ));
            var shareOk = Assert.IsType<OkObjectResult>(shareRes);
            var shareJson = JsonSerializer.Serialize(shareOk.Value);
            using var shareDoc = JsonDocument.Parse(shareJson);
            Assert.True(shareDoc.RootElement.GetProperty("success").GetBoolean());
            Assert.Equal(1, shareDoc.RootElement.GetProperty("data").GetProperty("notifiedUserCount").GetInt32());

            // Verify notification created for Dewi Lingga
            var notifs = await ownerCtx.UserNotifications.IgnoreQueryFilters()
                .Where(n => n.UserId == "usr-client-tugu-active" && n.ActionUrl == "/projects/101")
                .ToListAsync();
            Assert.Single(notifs);
        }

        // 3. Client user (Dewi Lingga, Company 6, regular non-admin member) logs in and views project list, detail, and tasks
        var clientTenant = new StubTenantService
        {
            UserId = "usr-client-tugu-active",
            CompanyId = 6,
            IsSuperAdmin = false,
            IsAdmin = false,
            IsProjectManager = false
        };
        await using (var clientCtx = CreateDbContext(dbName, clientTenant))
        {
            var clientCtrl = CreateController(clientCtx, clientTenant);

            var listRes = await clientCtrl.GetProjects();
            var listOk = Assert.IsType<OkObjectResult>(listRes);
            var listJson = JsonSerializer.Serialize(listOk.Value);
            using var listDoc = JsonDocument.Parse(listJson);
            var projects = listDoc.RootElement.GetProperty("data").EnumerateArray().ToList();
            Assert.Single(projects);
            Assert.Equal(101, projects[0].GetProperty("Id").GetInt32());
            Assert.True(projects[0].GetProperty("IsSharedToCurrentUser").GetBoolean());
            Assert.Equal(1, projects[0].GetProperty("TotalTasks").GetInt32());

            var detailRes = await clientCtrl.GetProjectById(101);
            var detailOk = Assert.IsType<OkObjectResult>(detailRes);
            var detailJson = JsonSerializer.Serialize(detailOk.Value);
            using var detailDoc = JsonDocument.Parse(detailJson);
            var detail = detailDoc.RootElement.GetProperty("data");
            Assert.Equal("Portal Klaim Tugu", detail.GetProperty("Name").GetString());
            Assert.Equal("MaktabIT Technology", detail.GetProperty("CompanyName").GetString());
            Assert.True(detail.GetProperty("IsSharedToCurrentUser").GetBoolean());
            Assert.Equal(1, detail.GetProperty("Tasks").GetArrayLength());

            var tasksRes = await clientCtrl.GetProjectTasks(101);
            var tasksOk = Assert.IsType<OkObjectResult>(tasksRes);
            var tasksJson = JsonSerializer.Serialize(tasksOk.Value);
            using var tasksDoc = JsonDocument.Parse(tasksJson);
            Assert.Equal(1, tasksDoc.RootElement.GetProperty("data").GetArrayLength());
        }

        // 4. Unrelated Company 7 user cannot access project 101
        var otherTenant = new StubTenantService
        {
            UserId = "usr-other-elang",
            CompanyId = 7,
            IsSuperAdmin = false
        };
        await using (var otherCtx = CreateDbContext(dbName, otherTenant))
        {
            var otherCtrl = CreateController(otherCtx, otherTenant);
            var forbiddenRes = await otherCtrl.GetProjectById(101);
            var statusRes = Assert.IsType<ObjectResult>(forbiddenRes);
            Assert.Equal(403, statusRes.StatusCode);
        }
    }
}
