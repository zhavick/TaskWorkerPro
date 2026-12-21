using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Hubs;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;
using TrackerKerja.WebApi.Controllers;
using Xunit;

namespace TrackerKerja.Tests;

public class NotificationPreferenceTests
{
    private sealed class FakeTenant : ICurrentTenantService
    {
        public int? CompanyId { get; set; } = 1;
        public string? CompanyCode { get; set; } = "DEMO";
        public string? UserId { get; set; } = "u1";
        public bool IsAdmin { get; set; }
        public bool IsSuperAdmin { get; set; }
        public bool IsProjectManager { get; set; }
        public bool IsPurgeAdmin => IsAdmin;
    }

    private sealed class FakeProxy : IClientProxy
    {
        public int Sent;
        public Task SendCoreAsync(string method, object?[] args, CancellationToken ct = default)
        { Sent++; return Task.CompletedTask; }
    }

    private sealed class FakeClients : IHubClients
    {
        public FakeProxy Proxy { get; } = new();
        public IClientProxy All => Proxy;
        public IClientProxy AllExcept(IReadOnlyList<string> c) => Proxy;
        public IClientProxy Client(string c) => Proxy;
        public IClientProxy Clients(IReadOnlyList<string> c) => Proxy;
        public IClientProxy Group(string g) => Proxy;
        public IClientProxy GroupExcept(string g, IReadOnlyList<string> c) => Proxy;
        public IClientProxy Groups(IReadOnlyList<string> g) => Proxy;
        public IClientProxy User(string u) => Proxy;
        public IClientProxy Users(IReadOnlyList<string> u) => Proxy;
    }

    private sealed class FakeHub : IHubContext<NotificationHub>
    {
        public FakeClients FakeClients { get; } = new();
        public IHubClients Clients => FakeClients;
        public IGroupManager Groups => throw new NotImplementedException();
    }

    private static (AppDbContext db, FakeTenant tenant) CreateDb()
    {
        var tenant = new FakeTenant();
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"NotifPref_{Guid.NewGuid()}").Options;
        var db = new AppDbContext(opts, tenant);
        db.Companies.Add(new Company { Id = 1, Name = "PT Demo", Code = "DEMO" });
        db.Users.Add(new AppUser { Id = "u1", FullName = "U1", Email = "u1@x.com", UserName = "u1@x.com", CompanyId = 1, IsApproved = true });
        db.Users.Add(new AppUser { Id = "u2", FullName = "U2", Email = "u2@x.com", UserName = "u2@x.com", CompanyId = 1, IsApproved = true });
        db.SaveChanges();
        return (db, tenant);
    }

    [Fact]
    public async Task Controller_SavesAndReturnsPreferences()
    {
        var (db, tenant) = CreateDb();
        var ctrl = new ProfileController(db, tenant);

        var put = await ctrl.UpdateNotificationPreferences(
            new ProfileController.UpdateNotificationPreferencesRequest(new() { ["task-assignment"] = false }));
        put.Should().BeOfType<OkObjectResult>();

        var prefs = await NotificationPreferenceHelper.GetAllAsync(db, "u1");
        prefs["task-assignment"].Should().BeFalse();
        prefs["security-alerts"].Should().BeTrue();

        var bad = await ctrl.UpdateNotificationPreferences(
            new ProfileController.UpdateNotificationPreferencesRequest(new() { ["unknown"] = false }));
        bad.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task NotificationService_SkipsDisabledCategory_AndSendsEnabled()
    {
        var (db, _) = CreateDb();
        var hub = new FakeHub();
        var svc = new NotificationService(db, hub);
        db.UserNotificationPreferences.Add(new UserNotificationPreference { UserId = "u1", Key = "task-assignment", IsEnabled = false });
        await db.SaveChangesAsync();

        var skipped = await svc.SendNotificationAsync("u1", 1, "T", "M", "Task");
        skipped.Id.Should().Be(0);
        (await db.UserNotifications.CountAsync()).Should().Be(0);

        // kategori lain / user lain tidak terpengaruh
        var other = await svc.SendNotificationAsync("u1", 1, "S", "M", "Security");
        other.Id.Should().BeGreaterThan(0);
        var u2 = await svc.SendNotificationAsync("u2", 1, "T", "M", "Task");
        u2.Id.Should().BeGreaterThan(0);
        (await db.UserNotifications.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task Broadcast_ExcludesUsersWhoDisabledAnnouncements()
    {
        var (db, _) = CreateDb();
        var svc = new NotificationService(db, new FakeHub());
        db.UserNotificationPreferences.Add(new UserNotificationPreference { UserId = "u1", Key = "announcement-modal", IsEnabled = false });
        await db.SaveChangesAsync();

        var count = await svc.BroadcastCompanyAsync(1, "Info", "Pesan", "Announcement");
        count.Should().Be(1);
        (await db.UserNotifications.AllAsync(n => n.UserId == "u2")).Should().BeTrue();
    }

    [Fact]
    public async Task Announcements_Active_ReturnsEmptyWhenModalDisabled()
    {
        var (db, tenant) = CreateDb();
        db.Announcements.Add(new Announcement
        {
            Title = "A", Content = "B", Type = "Informasi Penting", IsActive = true,
            StartDate = DateTimeOffset.UtcNow.AddDays(-1), EndDate = DateTimeOffset.UtcNow.AddDays(1), CompanyId = 1
        });
        db.UserNotificationPreferences.Add(new UserNotificationPreference { UserId = "u1", Key = "announcement-modal", IsEnabled = false });
        await db.SaveChangesAsync();

        var ctrl = new AnnouncementsController(db, tenant);
        var res = (OkObjectResult)await ctrl.GetActiveAnnouncements();
        var data = res.Value!.GetType().GetProperty("data")!.GetValue(res.Value) as System.Collections.IEnumerable;
        data!.Cast<object>().Should().BeEmpty();
    }
}
