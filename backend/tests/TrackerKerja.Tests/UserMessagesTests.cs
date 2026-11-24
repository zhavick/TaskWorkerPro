using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using System.Text;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.WebApi.Controllers;
using Xunit;

namespace TrackerKerja.Tests;

public class UserMessagesTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly FakeTenantService _staffTenant;
    private readonly FakeTenantService _staffOtherTenant;
    private readonly FakeTenantService _pmTenant;
    private readonly FakeTenantService _adminTenant;
    private readonly FakeWebHostEnvironment _env;
    private readonly string _testTempDir;

    public UserMessagesTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: "MsgTest_" + Guid.NewGuid().ToString("N"))
            .Options;

        _staffTenant = new FakeTenantService(1, "WCH", "usr-staff-wch", isAdmin: false, isProjectManager: false);
        _staffOtherTenant = new FakeTenantService(2, "OTH", "usr-staff-oth", isAdmin: false, isProjectManager: false);
        _pmTenant = new FakeTenantService(1, "WCH", "usr-pm-wch", isAdmin: false, isProjectManager: true);
        _adminTenant = new FakeTenantService(1, "WCH", "usr-admin-wch", isAdmin: true, isProjectManager: false);

        _context = new AppDbContext(options, _adminTenant);

        _testTempDir = Path.Combine(Path.GetTempPath(), "TrackerKerjaMsgTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_testTempDir);
        _env = new FakeWebHostEnvironment { ContentRootPath = _testTempDir };

        // Seed companies
        var comp1 = new Company { Id = 1, Name = "Wahana Holding", Code = "WCH" };
        var comp2 = new Company { Id = 2, Name = "Other Corp", Code = "OTH" };
        _context.Companies.AddRange(comp1, comp2);

        // Seed users
        var staff1 = new AppUser { Id = "usr-staff-wch", FullName = "Staff Wahana 1", Email = "staff1@wahana.local", CompanyId = 1, IsApproved = true, IsActive = true };
        var staff2 = new AppUser { Id = "usr-staff-wch-2", FullName = "Staff Wahana 2", Email = "staff2@wahana.local", CompanyId = 1, IsApproved = true, IsActive = true };
        var pm = new AppUser { Id = "usr-pm-wch", FullName = "PM Wahana", Email = "pm@wahana.local", JobTitle = "Project Manager", CompanyId = 1, IsApproved = true, IsActive = true };
        var admin = new AppUser { Id = "usr-admin-wch", FullName = "Admin Wahana", Email = "admin@trackerkerja.local", JobTitle = "System Administrator", CompanyId = 1, IsApproved = true, IsActive = true };
        var otherStaff = new AppUser { Id = "usr-staff-oth", FullName = "Staff Other Corp", Email = "staff@other.local", CompanyId = 2, IsApproved = true, IsActive = true };

        _context.Users.AddRange(staff1, staff2, pm, admin, otherStaff);
        _context.SaveChanges();
    }

    public void Dispose()
    {
        _context.Dispose();
        if (Directory.Exists(_testTempDir))
        {
            try { Directory.Delete(_testTempDir, true); } catch { }
        }
    }

    [Fact]
    public async Task SendMessage_RegularStaff_ToSameCompanyUser_ShouldSucceed()
    {
        var controller = new MessagesController(_context, _staffTenant, _env);

        var request = new SendUserMessageRequest
        {
            ReceiverId = "usr-staff-wch-2",
            Subject = "Koordinasi Sprint 3",
            Content = "Halo rekan, sprint 3 kita mulai jam 10 ya."
        };

        var result = await controller.SendMessage(request) as OkObjectResult;
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var msg = await _context.Messages.FirstOrDefaultAsync(m => m.Subject == "Koordinasi Sprint 3");
        msg.Should().NotBeNull();
        msg!.SenderId.Should().Be("usr-staff-wch");
        msg.ReceiverId.Should().Be("usr-staff-wch-2");
        msg.SenderCompanyId.Should().Be(1);
        msg.ReceiverCompanyId.Should().Be(1);
    }

    [Fact]
    public async Task SendMessage_RegularStaff_ToOtherCompanyUser_ShouldReturn403Forbidden()
    {
        // Aturan 1: user reguler hanya dapat berkomunikasi dengan user sesama perusahaannya
        var controller = new MessagesController(_context, _staffTenant, _env);

        var request = new SendUserMessageRequest
        {
            ReceiverId = "usr-staff-oth", // Perusahaan 2
            Subject = "Pesan Cross Company Ilegal",
            Content = "Pesan ini harus ditolak oleh RBAC sistem."
        };

        var result = await controller.SendMessage(request) as ObjectResult;
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(403);

        var msg = await _context.Messages.FirstOrDefaultAsync(m => m.Subject == "Pesan Cross Company Ilegal");
        msg.Should().BeNull();
    }

    [Fact]
    public async Task SendMessage_ProjectManager_ToOtherCompanyUser_ShouldSucceed()
    {
        // Aturan 2: user PM boleh berkomunikasi dengan user sesama perusahaan dan diluar perusahaan
        var controller = new MessagesController(_context, _pmTenant, _env);

        var request = new SendUserMessageRequest
        {
            ReceiverId = "usr-staff-oth", // Perusahaan 2
            Subject = "Koordinasi Lintas Perusahaan oleh PM",
            Content = "Selamat siang, mari kita diskusikan project handover."
        };

        var result = await controller.SendMessage(request) as OkObjectResult;
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var msg = await _context.Messages.FirstOrDefaultAsync(m => m.Subject == "Koordinasi Lintas Perusahaan oleh PM");
        msg.Should().NotBeNull();
        msg!.SenderId.Should().Be("usr-pm-wch");
        msg.ReceiverId.Should().Be("usr-staff-oth");
    }

    [Fact]
    public async Task SendMessage_Admin_ToOtherCompanyUser_ShouldSucceed()
    {
        // Aturan 3: user Admin memiliki hak penuh untuk berkomunikasi dengan semua user lintas perusahaan manapun
        var controller = new MessagesController(_context, _adminTenant, _env);

        var request = new SendUserMessageRequest
        {
            ReceiverId = "usr-staff-oth", // Perusahaan 2
            Subject = "Pemberitahuan Sistem oleh Admin",
            Content = "Akan ada maintenance server jam 23:00."
        };

        var result = await controller.SendMessage(request) as OkObjectResult;
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var msg = await _context.Messages.FirstOrDefaultAsync(m => m.Subject == "Pemberitahuan Sistem oleh Admin");
        msg.Should().NotBeNull();
        msg!.SenderId.Should().Be("usr-admin-wch");
        msg.ReceiverId.Should().Be("usr-staff-oth");
    }

    [Fact]
    public async Task SendMessage_WithAttachment_ShouldStoreInUserProfileDirectory()
    {
        // Aturan 5: file yang di upload akan disimpan bersama 1 folder dengan user tersebut dan letakkan di dalam folder profile
        var controller = new MessagesController(_context, _staffTenant, _env);

        var fileContent = "Ini adalah file attachment dokumen panduan kerja.";
        var fileBytes = Encoding.UTF8.GetBytes(fileContent);
        var stream = new MemoryStream(fileBytes);
        var formFile = new FormFile(stream, 0, fileBytes.Length, "attachment", "panduan_proyek.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var request = new SendUserMessageRequest
        {
            ReceiverId = "usr-staff-wch-2",
            Subject = "Dokumen Panduan Sprint",
            Content = "Berikut terlampir dokumen panduan sprint kita."
        };

        var result = await controller.SendMessage(request, formFile) as OkObjectResult;
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var msg = await _context.Messages.FirstOrDefaultAsync(m => m.Subject == "Dokumen Panduan Sprint");
        msg.Should().NotBeNull();
        msg!.AttachmentUrl.Should().NotBeNullOrEmpty();
        msg.AttachmentUrl.Should().StartWith("/uploads/profiles/usr-staff-wch/");
        msg.AttachmentFileName.Should().Be("panduan_proyek.pdf");
        msg.AttachmentFileSize.Should().Be(fileBytes.Length);

        // Verifikasi fisik file tersimpan di folder uploads/profiles/{userId}
        var expectedDir = Path.Combine(_env.ContentRootPath, "uploads", "profiles", "usr-staff-wch");
        Directory.Exists(expectedDir).Should().BeTrue();
        var savedFiles = Directory.GetFiles(expectedDir);
        savedFiles.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetContacts_RegularUser_ShouldOnlySeeSameCompanyContacts()
    {
        // Aturan 1: Kontak yang muncul untuk user biasa hanya sesama perusahaannya
        var controller = new MessagesController(_context, _staffTenant, _env);

        var actionResult = await controller.GetContacts() as OkObjectResult;
        actionResult.Should().NotBeNull();

        var json = System.Text.Json.JsonSerializer.Serialize(actionResult!.Value);
        // Pastikan tidak mengandung ID atau nama kontak dari Perusahaan 2
        json.Should().NotContain("usr-staff-oth");
        json.Should().NotContain("Staff Other Corp");
        // Tapi mengandung kontak dari Perusahaan 1
        json.Should().Contain("usr-staff-wch-2");
    }

    [Fact]
    public async Task GetContacts_ProjectManager_ShouldSeeCrossCompanyContacts()
    {
        // Aturan 2: PM dapat melihat kontak lintas perusahaan
        var controller = new MessagesController(_context, _pmTenant, _env);

        var actionResult = await controller.GetContacts() as OkObjectResult;
        actionResult.Should().NotBeNull();

        var json = System.Text.Json.JsonSerializer.Serialize(actionResult!.Value);
        json.Should().Contain("usr-staff-oth");
        json.Should().Contain("Staff Other Corp");
    }

    [Fact]
    public async Task Sync_ShouldReturnLatestUnreadCountAndRecentMessages()
    {
        // Tambahkan 1 pesan yang belum dibaca untuk staff Wahana 1
        var unreadMsg = new UserMessage
        {
            SenderId = "usr-staff-wch-2",
            ReceiverId = "usr-staff-wch",
            SenderCompanyId = 1,
            ReceiverCompanyId = 1,
            Subject = "Update Task",
            Content = "Task backend sudah selesai",
            IsRead = false,
            CreatedAt = DateTimeOffset.UtcNow
        };
        _context.Messages.Add(unreadMsg);
        await _context.SaveChangesAsync();

        var controller = new MessagesController(_context, _staffTenant, _env);
        var syncResult = await controller.SyncMessages() as OkObjectResult;
        syncResult.Should().NotBeNull();

        var json = System.Text.Json.JsonSerializer.Serialize(syncResult!.Value);
        json.Should().Contain("\"unreadCount\":1");

        var unreadResult = await controller.GetUnreadCount() as OkObjectResult;
        unreadResult.Should().NotBeNull();
        var unreadJson = System.Text.Json.JsonSerializer.Serialize(unreadResult!.Value);
        unreadJson.Should().Contain("\"unreadCount\":1");
    }

    [Fact]
    public async Task GetMessages_ShouldMarkMessageAndRelatedUserNotificationAsRead()
    {
        // Setup unread message dan user notification terkait
        var unreadMsg = new UserMessage
        {
            Id = 999,
            SenderId = "usr-staff-wch-2",
            ReceiverId = "usr-staff-wch",
            SenderCompanyId = 1,
            ReceiverCompanyId = 1,
            Subject = "Info Rapat",
            Content = "Rapat jam 14.00",
            IsRead = false,
            CreatedAt = DateTimeOffset.UtcNow
        };
        _context.Messages.Add(unreadMsg);

        var notif = new UserNotification
        {
            UserId = "usr-staff-wch",
            CompanyId = 1,
            Title = "Pesan Baru",
            Message = "Rapat jam 14.00",
            Category = "Message",
            ActionUrl = "/messages?contactId=usr-staff-wch-2",
            IsRead = false,
            CreatedAt = DateTimeOffset.UtcNow
        };
        _context.UserNotifications.Add(notif);
        await _context.SaveChangesAsync();

        var controller = new MessagesController(_context, _staffTenant, _env);
        var result = await controller.GetMessages("usr-staff-wch-2") as OkObjectResult;
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var updatedMsg = await _context.Messages.FirstOrDefaultAsync(m => m.Id == 999);
        updatedMsg!.IsRead.Should().BeTrue();
        updatedMsg.ReadAt.Should().NotBeNull();

        var updatedNotif = await _context.UserNotifications.FirstOrDefaultAsync(n => n.UserId == "usr-staff-wch" && n.Category == "Message");
        updatedNotif!.IsRead.Should().BeTrue();
        updatedNotif.ReadAt.Should().NotBeNull();
    }

    [Fact]
    public async Task GetUploadLimit_ShouldReturnConfiguredValueFromSystemSettings()
    {
        // Set konfigurasi 15 MB
        _context.SystemSettings.Add(new SystemSetting
        {
            Key = "MaxChatAttachmentSizeMb",
            Value = "15",
            Description = "Batas maksimal upload chat",
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _context.SaveChangesAsync();

        var controller = new MessagesController(_context, _staffTenant, _env);
        var result = await controller.GetUploadLimit() as OkObjectResult;
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var json = System.Text.Json.JsonSerializer.Serialize(result!.Value);
        json.Should().Contain("\"maxUploadSizeMb\":15");
        json.Should().Contain("\"maxUploadSizeBytes\":15728640");
    }

    [Fact]
    public async Task SendMessage_WhenAttachmentExceedsConfiguredSize_ShouldReturn400BadRequest()
    {
        // Set konfigurasi maksimal 1 MB
        _context.SystemSettings.Add(new SystemSetting
        {
            Key = "MaxChatAttachmentSizeMb",
            Value = "1",
            Description = "Batas maksimal upload 1MB",
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _context.SaveChangesAsync();

        // Buat file attachment berukuran 2 MB (melebihi batas 1 MB)
        var largeContent = new byte[2 * 1024 * 1024];
        var stream = new MemoryStream(largeContent);
        var formFile = new FormFile(stream, 0, largeContent.Length, "attachment", "large_file.zip")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/zip"
        };

        var request = new SendUserMessageRequest
        {
            ReceiverId = "usr-staff-wch-2",
            Subject = "Kirim File Besar",
            Content = "Ini file berukuran 2 MB"
        };

        var controller = new MessagesController(_context, _staffTenant, _env);
        var result = await controller.SendMessage(request, formFile) as BadRequestObjectResult;

        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(400);

        var json = System.Text.Json.JsonSerializer.Serialize(result!.Value);
        json.Should().Contain("melebihi batas maksimal 1 MB");
    }

    [Fact]
    public async Task SendMessage_WhenAttachmentWithinConfiguredSize_ShouldSucceed()
    {
        // Set konfigurasi maksimal 10 MB
        _context.SystemSettings.Add(new SystemSetting
        {
            Key = "MaxChatAttachmentSizeMb",
            Value = "10",
            Description = "Batas maksimal upload 10MB",
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _context.SaveChangesAsync();

        // Buat file 500 KB (di bawah batas 10 MB)
        var validContent = new byte[500 * 1024];
        var stream = new MemoryStream(validContent);
        var formFile = new FormFile(stream, 0, validContent.Length, "attachment", "valid_doc.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var request = new SendUserMessageRequest
        {
            ReceiverId = "usr-staff-wch-2",
            Subject = "Dokumen Valid",
            Content = "Ukuran dokumen 500 KB aman dikirim."
        };

        var controller = new MessagesController(_context, _staffTenant, _env);
        var result = await controller.SendMessage(request, formFile) as OkObjectResult;

        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var msg = await _context.Messages.FirstOrDefaultAsync(m => m.Subject == "Dokumen Valid");
        msg.Should().NotBeNull();
        msg!.AttachmentFileSize.Should().Be(500 * 1024);
    }

    // Helper fake classes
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
