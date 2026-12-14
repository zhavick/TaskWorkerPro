using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Hubs;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;
using TrackerKerja.WebApi.Controllers;
using Xunit;

namespace TrackerKerja.Tests;

public class NotificationsAdminFixTests
{
    private sealed class FakeTenant : ICurrentTenantService
    {
        public int? CompanyId { get; set; } = null;
        public string? CompanyCode { get; set; } = null;
        public string? UserId { get; set; } = "usr-admin";
        public bool IsAdmin { get; set; } = true;
        public bool IsSuperAdmin { get; set; } = false;
        public bool IsProjectManager { get; set; } = false;
        public bool IsPurgeAdmin => true;
    }

    private sealed class FakeProxy : IClientProxy
    {
        public Task SendCoreAsync(string method, object?[] args, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeClients : IHubClients
    {
        private readonly FakeProxy _p = new();
        public IClientProxy All => _p;
        public IClientProxy AllExcept(IReadOnlyList<string> c) => _p;
        public IClientProxy Client(string c) => _p;
        public IClientProxy Clients(IReadOnlyList<string> c) => _p;
        public IClientProxy Group(string g) => _p;
        public IClientProxy GroupExcept(string g, IReadOnlyList<string> c) => _p;
        public IClientProxy Groups(IReadOnlyList<string> g) => _p;
        public IClientProxy User(string u) => _p;
        public IClientProxy Users(IReadOnlyList<string> u) => _p;
    }

    private sealed class FakeHub : IHubContext<NotificationHub>
    {
        public IHubClients Clients { get; } = new FakeClients();
        public IGroupManager Groups => throw new NotImplementedException();
    }

    [Fact]
    public async Task Admin_CanBroadcast_MarkReadStaysRead_AndDeleteDoesNotReseedUnreadSamples()
    {
        var tenant = new FakeTenant { CompanyId = null, UserId = "usr-admin", IsAdmin = true, IsSuperAdmin = false };
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"NotifAdminFix_{Guid.NewGuid()}")
            .Options;
        using var db = new AppDbContext(opts, tenant);

        // Notice: CompanyId = 4 (no CompanyId = 1!), reproducing real prod DB
        db.Companies.Add(new Company { Id = 4, Name = "MaktabIT Technology", Code = "MAKTABIT" });
        db.Users.AddRange(
            new AppUser { Id = "usr-admin", FullName = "Admin", Email = "admin@maktabit.local", UserName = "admin@maktabit.local", CompanyId = 4, IsApproved = true, IsActive = true },
            new AppUser { Id = "usr-staff", FullName = "Staff", Email = "staff@maktabit.local", UserName = "staff@maktabit.local", CompanyId = 4, IsApproved = true, IsActive = true }
        );
        await db.SaveChangesAsync();

        var notifService = new NotificationService(db, new FakeHub());
        var controller = new NotificationsController(db, tenant, notifService);

        // 1. Admin broadcasts notification (adds data)
        var broadcastRes = await controller.Broadcast(new BroadcastNotificationRequest(
            Title: "Info Penting",
            Message: "Jadwal maintenance malam ini",
            Category: "Broadcast",
            ActionUrl: "/announcements",
            TargetUserId: null));
        broadcastRes.Should().BeOfType<OkObjectResult>();

        var adminNotifs = await db.UserNotifications.IgnoreQueryFilters()
            .Where(n => n.UserId == "usr-admin")
            .ToListAsync();
        adminNotifs.Should().ContainSingle();
        var notifId = adminNotifs[0].Id;

        // 2. Mark as read — must stay read on subsequent GetNotifications & GetUnreadCount
        var readRes = await controller.MarkAsRead(notifId);
        readRes.Should().BeOfType<OkObjectResult>();

        var unreadRes = (OkObjectResult)await controller.GetUnreadCount();
        var unreadDto = unreadRes.Value!.GetType().GetProperty("data")!.GetValue(unreadRes.Value) as NotificationUnreadCountDto;
        unreadDto!.UnreadCount.Should().Be(0);

        var listAfterRead = (OkObjectResult)await controller.GetNotifications(new NotificationFilterRequest());
        var itemsAfterRead = listAfterRead.Value!.GetType().GetProperty("data")!.GetValue(listAfterRead.Value) as List<NotificationDto>;
        itemsAfterRead.Should().ContainSingle();
        itemsAfterRead![0].IsRead.Should().BeTrue();

        // 3. Delete notification — must stay deleted (NO automatic re-seeding of unread sample notifications!)
        var delRes = await controller.DeleteNotification(notifId);
        delRes.Should().BeOfType<OkObjectResult>();

        var listAfterDelete = (OkObjectResult)await controller.GetNotifications(new NotificationFilterRequest());
        var itemsAfterDelete = listAfterDelete.Value!.GetType().GetProperty("data")!.GetValue(listAfterDelete.Value) as List<NotificationDto>;
        itemsAfterDelete.Should().BeEmpty();

        var unreadAfterDelete = (OkObjectResult)await controller.GetUnreadCount();
        var unreadDtoAfterDelete = unreadAfterDelete.Value!.GetType().GetProperty("data")!.GetValue(unreadAfterDelete.Value) as NotificationUnreadCountDto;
        unreadDtoAfterDelete!.UnreadCount.Should().Be(0);
    }
}
