using System.Text.Json;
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

public class InvoiceClientSharingTests
{
    private sealed class StubTenantService : ICurrentTenantService
    {
        public string? UserId { get; init; }
        public string? UserName { get; init; }
        public string? Email { get; init; }
        public int? CompanyId { get; init; }
        public string? CompanyCode { get; init; }
        public bool IsAdmin { get; init; }
        public bool IsSuperAdmin { get; init; }
        public bool IsProjectManager { get; init; }
        public bool IsClient { get; init; }
        public bool IsDataPurgeAdmin { get; init; }
    }

    private sealed class CapturingNotificationService : INotificationService
    {
        public List<(string UserId, int CompanyId, string Title, string Message, string Category, string? ActionUrl)> Sent { get; } = new();

        public Task<NotificationDto> SendNotificationAsync(
            string userId,
            int companyId,
            string title,
            string message,
            string category = "Task",
            string? actionUrl = null,
            string? createdByUserId = null)
        {
            Sent.Add((userId, companyId, title, message, category, actionUrl));
            return Task.FromResult(new NotificationDto(
                Sent.Count, userId, companyId, title, message, category, actionUrl, false, null, DateTimeOffset.UtcNow, null));
        }

        public Task<int> BroadcastCompanyAsync(
            int companyId,
            string title,
            string message,
            string category = "Broadcast",
            string? actionUrl = null,
            string? createdByUserId = null) => Task.FromResult(0);
    }

    private static AppDbContext CreateSeededContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new AppDbContext(options);

        var senderComp = new Company { Id = 1, Name = "MaktabIT Technology", Code = "MAKTABIT", ContactEmail = "billing@maktabit.com" };
        var clientComp = new Company { Id = 2, Name = "PT Elistec Indonesia", Code = "ELISTEC", ContactEmail = "finance@elistec.com" };
        var otherComp = new Company { Id = 3, Name = "PT Luar Negeri", Code = "OTHER", ContactEmail = "hi@other.com" };
        context.Companies.AddRange(senderComp, clientComp, otherComp);

        context.Users.AddRange(
            new AppUser { Id = "sender-admin", FullName = "Admin Maktab", Email = "admin@maktabit.com", JobTitle = "Admin", CompanyId = 1, IsActive = true, IsApproved = true },
            new AppUser { Id = "client-pm", FullName = "PM Elistec", Email = "pm@elistec.com", JobTitle = "Project Manager", CompanyId = 2, IsActive = true, IsApproved = true },
            new AppUser { Id = "client-staff", FullName = "Staff Elistec", Email = "staff@elistec.com", JobTitle = "Developer", CompanyId = 2, IsActive = true, IsApproved = true },
            new AppUser { Id = "client-inactive", FullName = "Inactive Elistec", Email = "old@elistec.com", JobTitle = "Staff", CompanyId = 2, IsActive = false, IsApproved = true },
            new AppUser { Id = "other-pm", FullName = "PM Other", Email = "pm@other.com", JobTitle = "Project Manager", CompanyId = 3, IsActive = true, IsApproved = true }
        );

        var clientRecord = new Client
        {
            Id = 50,
            Name = "PT Elistec Indonesia",
            Code = "ELISTEC",
            Email = "finance@elistec.com",
            CompanyId = 1,
            SourceCompanyId = 2
        };
        context.Clients.Add(clientRecord);

        context.Invoices.AddRange(
            new Invoice
            {
                Id = 100,
                InvoiceNumber = "INV-2026-001",
                CompanyId = 1,
                ClientId = 50,
                ClientName = "PT Elistec Indonesia",
                ClientEmail = "finance@elistec.com",
                Status = InvoiceStatus.Draft,
                TotalAmount = 5_550_000m,
                IssueDate = DateTimeOffset.UtcNow,
                DueDate = DateTimeOffset.UtcNow.AddDays(14),
                CreatedByUserId = "sender-admin"
            },
            new Invoice
            {
                Id = 101,
                InvoiceNumber = "INV-2026-002",
                CompanyId = 1,
                ClientId = 50,
                ClientName = "PT Elistec Indonesia",
                ClientEmail = "finance@elistec.com",
                Status = InvoiceStatus.Draft,
                TotalAmount = 2_000_000m,
                IssueDate = DateTimeOffset.UtcNow,
                DueDate = DateTimeOffset.UtcNow.AddDays(14),
                CreatedByUserId = "sender-admin"
            }
        );

        context.SaveChanges();
        return context;
    }

    private static JsonElement ToJson(object? value) =>
        JsonDocument.Parse(JsonSerializer.Serialize(value, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles
        })).RootElement;

    [Fact]
    public async Task UpdateInvoiceStatus_ToSent_NotifiesActiveClientUsers_AndDoesNotDuplicate()
    {
        using var context = CreateSeededContext();
        var notif = new CapturingNotificationService();
        var senderTenant = new StubTenantService { UserId = "sender-admin", CompanyId = 1, IsAdmin = true };
        var controller = new InvoicesController(context, senderTenant, notificationService: notif);

        var res1 = await controller.UpdateInvoiceStatus(100, new UpdateInvoiceStatusRequest(InvoiceStatus.Sent));
        var ok1 = Assert.IsType<OkObjectResult>(res1);
        var root1 = ToJson(ok1.Value);
        Assert.True(root1.GetProperty("success").GetBoolean());
        Assert.Equal(2, root1.GetProperty("notifiedUsersCount").GetInt32());

        // Only active & approved users in Company 2 (client-pm & client-staff) are notified
        Assert.Equal(2, notif.Sent.Count);
        Assert.All(notif.Sent, n =>
        {
            Assert.Equal(2, n.CompanyId);
            Assert.Equal("Invoice", n.Category);
            Assert.Contains("MaktabIT Technology", n.Title);
            Assert.Contains("INV-2026-001", n.Message);
            Assert.Equal("/invoices?viewInvoiceId=100", n.ActionUrl);
        });

        // Calling Sent -> Sent again must NOT send duplicate notifications
        await controller.UpdateInvoiceStatus(100, new UpdateInvoiceStatusRequest(InvoiceStatus.Sent));
        Assert.Equal(2, notif.Sent.Count);
    }

    [Fact]
    public async Task ClientCompanyUsers_CanViewSentInvoiceReadOnly_CannotViewDraft_CannotModify()
    {
        using var context = CreateSeededContext();
        var senderCtrl = new InvoicesController(context, new StubTenantService { UserId = "sender-admin", CompanyId = 1, IsAdmin = true });
        await senderCtrl.UpdateInvoiceStatus(100, new UpdateInvoiceStatusRequest(InvoiceStatus.Sent));

        // 1. Regular non-PM staff in client company can open sent invoice #100 (read-only)
        var clientStaffCtrl = new InvoicesController(context, new StubTenantService { UserId = "client-staff", CompanyId = 2 });
        var viewRes = Assert.IsType<OkObjectResult>(await clientStaffCtrl.GetInvoiceById(100));
        var viewData = ToJson(viewRes.Value).GetProperty("data");
        Assert.Equal("INV-2026-001", viewData.GetProperty("invoiceNumber").GetString());
        Assert.True(viewData.GetProperty("isReceivedFromOtherCompany").GetBoolean());
        Assert.Equal(2, viewData.GetProperty("recipientCompanyId").GetInt32());

        // 2. Client staff CANNOT view Draft invoice #101 (403)
        var draftRes = await clientStaffCtrl.GetInvoiceById(101);
        Assert.Equal(403, Assert.IsType<ObjectResult>(draftRes).StatusCode);

        // 3. Client PM CANNOT modify status of received invoice #100 (403)
        var clientPmCtrl = new InvoicesController(context, new StubTenantService { UserId = "client-pm", CompanyId = 2, IsProjectManager = true });
        var modifyRes = await clientPmCtrl.UpdateInvoiceStatus(100, new UpdateInvoiceStatusRequest(InvoiceStatus.Paid));
        Assert.Equal(403, Assert.IsType<ObjectResult>(modifyRes).StatusCode);

        // 4. Client PM list includes received Sent #100 and excludes Draft #101
        var listRes = Assert.IsType<OkObjectResult>(await clientPmCtrl.GetInvoices());
        var listData = ToJson(listRes.Value).GetProperty("data");
        Assert.Equal(1, listData.GetArrayLength());
        Assert.Equal(100, listData[0].GetProperty("id").GetInt32());
        Assert.True(listData[0].GetProperty("isReceivedFromOtherCompany").GetBoolean());

        // 5. Unrelated third company PM gets 403 on #100
        var otherPmCtrl = new InvoicesController(context, new StubTenantService { UserId = "other-pm", CompanyId = 3, IsProjectManager = true });
        var otherRes = await otherPmCtrl.GetInvoiceById(100);
        Assert.Equal(403, Assert.IsType<ObjectResult>(otherRes).StatusCode);
    }
}
