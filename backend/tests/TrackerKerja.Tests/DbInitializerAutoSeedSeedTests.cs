using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;
using TrackerKerja.Domain.Enums;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;

namespace TrackerKerja.Tests;

public class DbInitializerAutoSeedSeedTests
{
    [Fact]
    public async Task SeedAsync_WhenDatabaseIsEmpty_ShouldSeedDemoCompanyUsersAndSampleTasks()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new AppDbContext(options);

        // Run SeedAsync
        await DbInitializer.SeedAsync(context);

        // 1. Verify Companies (PT. Demo Aplikasi Sejahtera & MaktabIT Technology)
        var companies = await context.Companies.ToListAsync();
        Assert.Contains(companies, c => c.Name.Contains("Demo Aplikasi Sejahtera") && c.Code == "DEMOAPP");
        Assert.Contains(companies, c => c.Name.Contains("MaktabIT") && c.Code == "MAKTABIT");

        var demoCompany = companies.First(c => c.Code == "DEMOAPP");

        // 2. Verify Demo Users & Passwords
        var users = await context.Users.ToListAsync();
        Assert.Contains(users, u => u.Email == "admin@trackerkerja.local");
        Assert.Contains(users, u => u.Email == "admin@trackerkerja.com");
        Assert.Contains(users, u => u.Email == "user.ui@demo.com" && u.CompanyId == demoCompany.Id);
        Assert.Contains(users, u => u.Email == "user.backend@demo.com" && u.CompanyId == demoCompany.Id);
        Assert.Contains(users, u => u.Email == "user.pm@demo.com" && u.CompanyId == demoCompany.Id);

        var uiUser = users.First(u => u.Email == "user.ui@demo.com");
        var backendUser = users.First(u => u.Email == "user.backend@demo.com");
        var pmUser = users.First(u => u.Email == "user.pm@demo.com");

        Assert.True(PasswordHasher.VerifyPassword("Password123!", uiUser.PasswordHash!));
        Assert.True(PasswordHasher.VerifyPassword("Password123!", backendUser.PasswordHash!));
        Assert.True(PasswordHasher.VerifyPassword("Password123!", pmUser.PasswordHash!));

        // 3. Verify Roles
        var userRoles = await context.UserRoles.ToListAsync();
        Assert.Contains(userRoles, ur => ur.UserId == pmUser.Id && ur.RoleId == "r-pm");
        Assert.Contains(userRoles, ur => ur.UserId == uiUser.Id && ur.RoleId == "r-member");
        Assert.Contains(userRoles, ur => ur.UserId == backendUser.Id && ur.RoleId == "r-member");

        // 4. Verify 2 Demo Projects
        var projects = await context.Projects.Where(p => p.CompanyId == demoCompany.Id).OrderBy(p => p.Id).ToListAsync();
        Assert.Equal(2, projects.Count);
        Assert.Contains(projects, p => p.Name.Contains("Portal Layanan Pelanggan"));
        Assert.Contains(projects, p => p.Name.Contains("Integrasi API Pembayaran"));

        // 5. Verify Exactly 10 Sample Tasks
        var tasks = await context.Tasks.Where(t => t.CompanyId == demoCompany.Id).ToListAsync();
        Assert.Equal(10, tasks.Count);

        var p1Tasks = tasks.Where(t => t.ProjectId == projects[0].Id).ToList();
        var p2Tasks = tasks.Where(t => t.ProjectId == projects[1].Id).ToList();
        Assert.Equal(5, p1Tasks.Count);
        Assert.Equal(5, p2Tasks.Count);

        // 6. Verify Attendances, Timesheets, Invoices are Empty (as requested)
        var attendances = await context.Attendances.ToListAsync();
        Assert.Empty(attendances);

        var invoices = await context.Invoices.ToListAsync();
        Assert.Empty(invoices);

        // 7. Verify Master Data is Retained
        var holidays = await context.Holidays.ToListAsync();
        Assert.NotEmpty(holidays);

        var badges = await context.MasterBadges.ToListAsync();
        Assert.NotEmpty(badges);

        var itemCategories = await context.MasterItemCategories.ToListAsync();
        Assert.NotEmpty(itemCategories);

        // 8. Idempotency Check: Running SeedAsync again should not duplicate tasks or users
        int initialTaskCount = tasks.Count;
        int initialUserCount = users.Count;
        int initialProjectCount = projects.Count;

        await DbInitializer.SeedAsync(context);

        Assert.Equal(initialTaskCount, await context.Tasks.Where(t => t.CompanyId == demoCompany.Id).CountAsync());
        Assert.Equal(initialUserCount, await context.Users.CountAsync());
        Assert.Equal(initialProjectCount, await context.Projects.Where(p => p.CompanyId == demoCompany.Id).CountAsync());
    }
}
