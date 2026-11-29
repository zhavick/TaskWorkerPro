using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;

namespace TrackerKerja.WebApi.Controllers;

[ApiController]
[Route("api/messages")]
[Authorize]
public class MessagesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _tenantService;
    private readonly IWebHostEnvironment? _environment;

    private static bool _tablesChecked = false;

    public MessagesController(
        AppDbContext context,
        ICurrentTenantService tenantService,
        IWebHostEnvironment? environment = null)
    {
        _context = context;
        _tenantService = tenantService;
        _environment = environment;
    }

    private async Task EnsureMessageTablesAsync()
    {
        if (_tablesChecked) return;
        try
        {
            var isRelational = _context.Database.IsRelational();
            if (isRelational)
            {
                var ddl = @"
                    CREATE TABLE IF NOT EXISTS user_messages (
                        id SERIAL PRIMARY KEY,
                        sender_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
                        receiver_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
                        sender_company_id INTEGER REFERENCES companies(id) ON DELETE SET NULL,
                        receiver_company_id INTEGER REFERENCES companies(id) ON DELETE SET NULL,
                        subject VARCHAR(250) NOT NULL,
                        content TEXT NOT NULL,
                        attachment_url VARCHAR(500),
                        attachment_file_name VARCHAR(250),
                        attachment_file_size BIGINT,
                        attachment_content_type VARCHAR(100),
                        is_read BOOLEAN NOT NULL DEFAULT FALSE,
                        read_at TIMESTAMPTZ,
                        created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
                    );
                    CREATE INDEX IF NOT EXISTS ix_user_messages_sender_id ON user_messages(sender_id);
                    CREATE INDEX IF NOT EXISTS ix_user_messages_receiver_id ON user_messages(receiver_id);
                    CREATE INDEX IF NOT EXISTS ix_user_messages_created_at ON user_messages(created_at);
                ";
                await _context.Database.ExecuteSqlRawAsync(ddl);
            }
            _tablesChecked = true;
        }
        catch
        {
            // Abaikan jika in-memory atau tabel sudah ada
            _tablesChecked = true;
        }
    }

    private async Task<bool> IsUserSystemAdminAsync(string? userId)
    {
        if (_tenantService.IsAdmin || _tenantService.IsSuperAdmin) return true;
        if (User?.Identity?.IsAuthenticated == true && (User.IsInRole("Administrator") || User.IsInRole("SuperAdmin"))) return true;
        if (string.IsNullOrEmpty(userId)) return false;

        var isDbAdmin = await _context.UserRoles.AnyAsync(ur => ur.UserId == userId && 
            (ur.RoleId == "r-admin" || _context.Roles.Any(r => r.Id == ur.RoleId && (r.Name == "Administrator" || r.Name == "Admin" || r.Name == "SuperAdmin"))));
        if (isDbAdmin) return true;

        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user != null)
        {
            if (user.Id == "usr-superadmin" ||
                user.Email?.Equals("admin@trackerkerja.local", StringComparison.OrdinalIgnoreCase) == true ||
                user.Email?.Equals("admin@trackerkerja.com", StringComparison.OrdinalIgnoreCase) == true ||
                user.JobTitle.Contains("Admin", StringComparison.OrdinalIgnoreCase) ||
                user.JobTitle.Contains("Architect", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private async Task<bool> IsUserProjectManagerAsync(string? userId)
    {
        if (_tenantService.IsProjectManager) return true;
        if (User?.Identity?.IsAuthenticated == true && (User.IsInRole("Project Manager") || User.IsInRole("ProjectManager") || User.IsInRole("PM"))) return true;
        if (string.IsNullOrEmpty(userId)) return false;

        var isDbPm = await _context.UserRoles.AnyAsync(ur => ur.UserId == userId && 
            (ur.RoleId == "r-project-manager" || _context.Roles.Any(r => r.Id == ur.RoleId && (r.Name == "Project Manager" || r.Name == "ProjectManager" || r.Name == "PM"))));
        if (isDbPm) return true;

        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user != null)
        {
            if (user.JobTitle.Contains("Project Manager", StringComparison.OrdinalIgnoreCase) || user.JobTitle.Equals("PM", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private async Task<bool> CanCommunicateAsync(string senderId, int? senderCompanyId, string receiverId, int? receiverCompanyId)
    {
        if (senderId == receiverId) return true;

        // Aturan 3: Admin memiliki hak penuh untuk berkomunikasi dengan semua user lintas perusahaan manapun
        var isAdmin = await IsUserSystemAdminAsync(senderId);
        if (isAdmin) return true;

        // Aturan 2: PM boleh berkomunikasi dengan user sesama perusahaan dan diluar perusahaan
        var isPm = await IsUserProjectManagerAsync(senderId);
        if (isPm) return true;

        // Aturan 1: User biasa hanya dapat berkomunikasi dengan user sesama perusahaannya
        if (senderCompanyId.HasValue && receiverCompanyId.HasValue && senderCompanyId.Value == receiverCompanyId.Value)
        {
            return true;
        }

        // Aturan 4: Perusahaan pembuat & perusahaan client (serta mitra proyek shared) boleh saling berkomunikasi lintas role
        if (await CompanyRelationshipHelper.AreCompaniesConnectedAsync(_context, senderCompanyId, receiverCompanyId))
        {
            return true;
        }

        return false;
    }

    private async Task<int> GetMaxChatAttachmentSizeMbAsync(int? senderCompanyId)
    {
        int maxMb = 25; // default standar jika belum diset

        try
        {
            // Cek konfigurasi sistem di SystemSettings
            var setting = await _context.SystemSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Key == "MaxChatAttachmentSizeMb" || s.Key == "Chat:MaxAttachmentSizeMb");

            if (setting != null && int.TryParse(setting.Value, out var parsedMb) && parsedMb > 0)
            {
                maxMb = parsedMb;
            }

            // Cek batasan kuota upload perusahaan jika diset lebih spesifik
            if (senderCompanyId.HasValue)
            {
                var company = await _context.Companies
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == senderCompanyId.Value);

                if (company != null && company.MaxUploadFileSizeBytes > 0)
                {
                    var companyLimitMb = (int)(company.MaxUploadFileSizeBytes / (1024 * 1024));
                    if (companyLimitMb > 0 && companyLimitMb < maxMb)
                    {
                        maxMb = companyLimitMb;
                    }
                }
            }
        }
        catch
        {
            // Fallback default jika tabel belum ada atau mode test
        }

        return maxMb;
    }

    [HttpGet("upload-limit")]
    public async Task<IActionResult> GetUploadLimit()
    {
        await EnsureMessageTablesAsync();

        var currentUserId = _tenantService.UserId;
        var senderCompanyId = _tenantService.CompanyId;
        if (!string.IsNullOrEmpty(currentUserId) && !senderCompanyId.HasValue)
        {
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == currentUserId);
            senderCompanyId = user?.CompanyId;
        }

        var maxMb = await GetMaxChatAttachmentSizeMbAsync(senderCompanyId);
        return Ok(new
        {
            success = true,
            maxUploadSizeMb = maxMb,
            maxUploadSizeBytes = (long)maxMb * 1024 * 1024
        });
    }

    [HttpGet("contacts")]
    public async Task<IActionResult> GetContacts([FromQuery] string? search = null)
    {
        await EnsureMessageTablesAsync();

        var currentUserId = _tenantService.UserId;
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        var currentUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == currentUserId);
        var senderCompanyId = _tenantService.CompanyId ?? currentUser?.CompanyId;
        var rel = await CompanyRelationshipHelper.GetRelatedCompaniesAsync(_context, senderCompanyId);

        var isAdmin = await IsUserSystemAdminAsync(currentUserId);
        var isPm = await IsUserProjectManagerAsync(currentUserId);

        var query = _context.Users
            .Include(u => u.Company)
            .AsNoTracking()
            .Where(u => u.Id != currentUserId && u.IsApproved && u.IsActive);

        // Filter daftar kontak berdasarkan hak komunikasi RBAC & relasi client-pembuat / proyek shared
        if (!isAdmin && !isPm)
        {
            if (senderCompanyId.HasValue)
            {
                var connectedIds = rel.AllConnectedCompanyIds;
                query = query.Where(u =>
                    u.CompanyId == senderCompanyId.Value ||
                    (u.CompanyId.HasValue && connectedIds.Contains(u.CompanyId.Value)));
            }
            else
            {
                return Ok(new { success = true, data = new List<MessageContactDto>() });
            }
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(u => u.FullName.ToLower().Contains(s) || 
                                     (u.Email != null && u.Email.ToLower().Contains(s)) ||
                                     u.JobTitle.ToLower().Contains(s));
        }

        var users = await query.OrderBy(u => u.FullName).ToListAsync();

        // Hitung unread messages dari masing-masing kontak untuk current user
        var unreadCounts = await _context.Messages
            .AsNoTracking()
            .Where(m => m.ReceiverId == currentUserId && !m.IsRead)
            .GroupBy(m => m.SenderId)
            .Select(g => new { SenderId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.SenderId, g => g.Count);

        var lastMessageAts = await _context.Messages
            .AsNoTracking()
            .Where(m => m.SenderId == currentUserId || m.ReceiverId == currentUserId)
            .GroupBy(m => m.SenderId == currentUserId ? m.ReceiverId : m.SenderId)
            .Select(g => new { ContactId = g.Key, LastAt = g.Max(m => m.CreatedAt) })
            .ToDictionaryAsync(g => g.ContactId, g => g.LastAt);

        var dtos = users.Select(u => new MessageContactDto(
            u.Id,
            u.FullName,
            u.Email ?? "",
            u.JobTitle,
            u.AvatarColor ?? "#6366F1",
            u.ProfilePictureUrl,
            u.CompanyId,
            u.Company?.Name,
            senderCompanyId.HasValue && u.CompanyId == senderCompanyId.Value,
            unreadCounts.TryGetValue(u.Id, out var count) ? count : 0,
            lastMessageAts.TryGetValue(u.Id, out var lastAt) ? lastAt : null,
            CompanyRelationshipHelper.GetRelationshipLabel(senderCompanyId, u.CompanyId, rel)
        ))
        .OrderByDescending(c => c.UnreadCount > 0)
        .ThenByDescending(c => c.LastMessageAt ?? DateTimeOffset.MinValue)
        .ThenBy(c => c.FullName)
        .ToList();

        return Ok(new { success = true, data = dtos, isPrivileged = isAdmin || isPm });
    }

    [HttpGet("conversations")]
    public async Task<IActionResult> GetConversations()
    {
        await EnsureMessageTablesAsync();

        var currentUserId = _tenantService.UserId;
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        var currentUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == currentUserId);
        var senderCompanyId = _tenantService.CompanyId ?? currentUser?.CompanyId;
        var rel = await CompanyRelationshipHelper.GetRelatedCompaniesAsync(_context, senderCompanyId);

        // Ambil pesan terkait user ini
        var messages = await _context.Messages
            .Include(m => m.Sender).ThenInclude(s => s!.Company)
            .Include(m => m.Receiver).ThenInclude(r => r!.Company)
            .AsNoTracking()
            .Where(m => m.SenderId == currentUserId || m.ReceiverId == currentUserId)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();

        var groupedByContact = messages
            .GroupBy(m => m.SenderId == currentUserId ? m.ReceiverId : m.SenderId)
            .ToList();

        var conversations = new List<MessageConversationSummaryDto>();

        foreach (var group in groupedByContact)
        {
            var contactId = group.Key;
            var latestMessage = group.First();
            var contactUser = latestMessage.SenderId == currentUserId ? latestMessage.Receiver : latestMessage.Sender;

            if (contactUser == null)
            {
                contactUser = await _context.Users.Include(u => u.Company).AsNoTracking().FirstOrDefaultAsync(u => u.Id == contactId);
            }

            var unreadCount = group.Count(m => m.ReceiverId == currentUserId && !m.IsRead);
            var snippet = latestMessage.Content.Length > 80 
                ? latestMessage.Content.Substring(0, 80) + "..." 
                : latestMessage.Content;

            conversations.Add(new MessageConversationSummaryDto(
                contactId,
                contactUser?.FullName ?? "Pengguna",
                contactUser?.AvatarColor ?? "#6366F1",
                contactUser?.ProfilePictureUrl,
                contactUser?.JobTitle,
                contactUser?.CompanyId,
                contactUser?.Company?.Name,
                senderCompanyId.HasValue && contactUser?.CompanyId == senderCompanyId.Value,
                unreadCount,
                latestMessage.Subject,
                snippet,
                latestMessage.CreatedAt,
                latestMessage.SenderId == currentUserId,
                CompanyRelationshipHelper.GetRelationshipLabel(senderCompanyId, contactUser?.CompanyId, rel)
            ));
        }

        conversations = conversations.OrderByDescending(c => c.LastMessageAt).ToList();

        return Ok(new { success = true, data = conversations });
    }

    [HttpGet]
    public async Task<IActionResult> GetMessages(
        [FromQuery] string? contactId = null,
        [FromQuery] string? filter = "all",
        [FromQuery] string? search = null)
    {
        await EnsureMessageTablesAsync();

        var currentUserId = _tenantService.UserId;
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        var query = _context.Messages
            .Include(m => m.Sender).ThenInclude(s => s!.Company)
            .Include(m => m.Receiver).ThenInclude(r => r!.Company)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrEmpty(contactId))
        {
            // Thread percakapan spesifik antara current user dan contactId
            query = query.Where(m => (m.SenderId == currentUserId && m.ReceiverId == contactId) ||
                                     (m.SenderId == contactId && m.ReceiverId == currentUserId));
        }
        else
        {
            query = query.Where(m => m.SenderId == currentUserId || m.ReceiverId == currentUserId);
        }

        if (string.Equals(filter, "inbox", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(m => m.ReceiverId == currentUserId);
        }
        else if (string.Equals(filter, "sent", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(m => m.SenderId == currentUserId);
        }
        else if (string.Equals(filter, "unread", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(m => m.ReceiverId == currentUserId && !m.IsRead);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(m => m.Subject.ToLower().Contains(s) || 
                                     m.Content.ToLower().Contains(s) ||
                                     (m.Sender != null && m.Sender.FullName.ToLower().Contains(s)) ||
                                     (m.Receiver != null && m.Receiver.FullName.ToLower().Contains(s)));
        }

        var messages = !string.IsNullOrEmpty(contactId)
            ? await query.OrderBy(m => m.CreatedAt).ToListAsync()
            : await query.OrderByDescending(m => m.CreatedAt).ToListAsync();

        // Tandai pesan belum dibaca dari contactId sebagai terbaca secara otomatis
        if (!string.IsNullOrEmpty(contactId))
        {
            var unreadIncoming = await _context.Messages
                .Where(m => m.SenderId == contactId && m.ReceiverId == currentUserId && !m.IsRead)
                .ToListAsync();

            if (unreadIncoming.Count > 0)
            {
                var now = DateTimeOffset.UtcNow;
                foreach (var unread in unreadIncoming)
                {
                    unread.IsRead = true;
                    unread.ReadAt = now;
                }

                // Sinkronisasi status baca ke UserNotifications terkait pesan
                try
                {
                    var relatedNotifs = await _context.UserNotifications
                        .Where(n => n.UserId == currentUserId && !n.IsRead && n.Category == "Message" && n.ActionUrl != null && n.ActionUrl.Contains(contactId))
                        .ToListAsync();

                    foreach (var rn in relatedNotifs)
                    {
                        rn.IsRead = true;
                        rn.ReadAt = now;
                    }
                }
                catch
                {
                    // Abaikan jika tabel notifikasi belum ada
                }

                await _context.SaveChangesAsync();
            }
        }

        var dtos = messages.Select(m => new UserMessageDto(
            m.Id,
            m.SenderId,
            m.Sender?.FullName ?? "Pengirim",
            m.Sender?.AvatarColor ?? "#6366F1",
            m.Sender?.ProfilePictureUrl,
            m.Sender?.JobTitle,
            m.SenderCompanyId ?? m.Sender?.CompanyId,
            m.SenderCompany?.Name ?? m.Sender?.Company?.Name,
            m.ReceiverId,
            m.Receiver?.FullName ?? "Penerima",
            m.Receiver?.AvatarColor ?? "#6366F1",
            m.Receiver?.ProfilePictureUrl,
            m.Receiver?.JobTitle,
            m.ReceiverCompanyId ?? m.Receiver?.CompanyId,
            m.ReceiverCompany?.Name ?? m.Receiver?.Company?.Name,
            m.Subject,
            m.Content,
            m.AttachmentUrl,
            m.AttachmentFileName,
            m.AttachmentFileSize,
            m.AttachmentContentType,
            m.IsRead,
            m.ReadAt,
            m.CreatedAt,
            m.SenderId == currentUserId
        )).ToList();

        return Ok(new { success = true, data = dtos });
    }

    [HttpPost]
    public async Task<IActionResult> SendMessage(
        [FromForm] SendUserMessageRequest request,
        IFormFile? attachment = null)
    {
        await EnsureMessageTablesAsync();

        var currentUserId = _tenantService.UserId;
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.ReceiverId))
        {
            return BadRequest(new { success = false, message = "Penerima pesan wajib dipilih." });
        }

        if (string.IsNullOrWhiteSpace(request.Subject))
        {
            return BadRequest(new { success = false, message = "Subjek pesan wajib diisi." });
        }

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            return BadRequest(new { success = false, message = "Isi pesan wajib diisi." });
        }

        var sender = await _context.Users.Include(u => u.Company).FirstOrDefaultAsync(u => u.Id == currentUserId);
        if (sender == null) return NotFound(new { success = false, message = "Pengirim tidak ditemukan." });

        var receiver = await _context.Users.Include(u => u.Company).FirstOrDefaultAsync(u => u.Id == request.ReceiverId);
        if (receiver == null) return NotFound(new { success = false, message = "Penerima tidak ditemukan." });

        var senderCompanyId = _tenantService.CompanyId ?? sender.CompanyId;
        var receiverCompanyId = receiver.CompanyId;

        // Validasi Aturan Komunikasi RBAC (Aturan 1, 2, 3)
        var canSend = await CanCommunicateAsync(currentUserId, senderCompanyId, receiver.Id, receiverCompanyId);
        if (!canSend)
        {
            return StatusCode(403, new
            {
                success = false,
                message = "Akses Ditolak: Pengguna reguler hanya diperbolehkan berkomunikasi dengan anggota sesama perusahaannya. Untuk berkomunikasi lintas perusahaan, hubungi Project Manager atau Administrator."
            });
        }

        // Aturan 5: File yang di-upload akan disimpan bersama 1 folder dengan user tersebut dan letakkan di dalam folder profile
        string? attachmentUrl = null;
        string? attachmentFileName = null;
        long? attachmentFileSize = null;
        string? attachmentContentType = null;

        if (attachment != null && attachment.Length > 0)
        {
            // Validasi batas ukuran berkas lampiran percakapan berdasarkan konfigurasi sistem
            var maxMb = await GetMaxChatAttachmentSizeMbAsync(senderCompanyId);
            long maxBytes = (long)maxMb * 1024 * 1024;

            if (attachment.Length > maxBytes)
            {
                var formattedSize = attachment.Length < 1024 * 1024 
                    ? $"{attachment.Length / 1024.0:F1} KB" 
                    : $"{attachment.Length / (1024.0 * 1024.0):F1} MB";

                return BadRequest(new 
                { 
                    success = false, 
                    message = $"Ukuran lampiran berkas ({formattedSize}) melebihi batas maksimal {maxMb} MB yang diizinkan dalam konfigurasi." 
                });
            }

            var contentRoot = _environment?.ContentRootPath ?? Directory.GetCurrentDirectory();
            // Simpan di folder profile user tersebut: uploads/profiles/{userId}
            var userProfileDir = Path.Combine(contentRoot, "uploads", "profiles", currentUserId);
            if (!Directory.Exists(userProfileDir))
            {
                Directory.CreateDirectory(userProfileDir);
            }

            var rawFileName = Path.GetFileName(attachment.FileName);
            var safeExt = Path.GetExtension(rawFileName);
            var safeBaseName = Path.GetFileNameWithoutExtension(rawFileName)
                .Replace(" ", "_")
                .Replace("&", "_")
                .Replace("?", "_")
                .Replace("#", "_");

            if (safeBaseName.Length > 40) safeBaseName = safeBaseName.Substring(0, 40);

            var uniqueFileName = $"msg_{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}_{safeBaseName}{safeExt}";
            var physicalPath = Path.Combine(userProfileDir, uniqueFileName);

            using (var stream = new FileStream(physicalPath, FileMode.Create))
            {
                await attachment.CopyToAsync(stream);
            }

            attachmentUrl = $"/uploads/profiles/{currentUserId}/{uniqueFileName}";
            attachmentFileName = rawFileName;
            attachmentFileSize = attachment.Length;
            attachmentContentType = attachment.ContentType;
        }

        var message = new UserMessage
        {
            SenderId = currentUserId,
            ReceiverId = receiver.Id,
            SenderCompanyId = senderCompanyId,
            ReceiverCompanyId = receiverCompanyId,
            Subject = request.Subject.Trim(),
            Content = request.Content.Trim(),
            AttachmentUrl = attachmentUrl,
            AttachmentFileName = attachmentFileName,
            AttachmentFileSize = attachmentFileSize,
            AttachmentContentType = attachmentContentType,
            IsRead = false,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _context.Messages.Add(message);

        // Buat UserNotification untuk penerima pesan agar langsung muncul tanda notifikasi
        var notifSummary = request.Content.Length > 90 ? request.Content.Substring(0, 90) + "..." : request.Content;
        var notification = new UserNotification
        {
            UserId = receiver.Id,
            CompanyId = receiverCompanyId ?? senderCompanyId ?? 1,
            Title = $"Pesan Baru dari {sender.FullName}",
            Message = $"[{request.Subject.Trim()}] {notifSummary}",
            Category = "Message",
            ActionUrl = $"/messages?contactId={currentUserId}",
            IsRead = false,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedByUserId = currentUserId
        };
        _context.UserNotifications.Add(notification);

        await _context.SaveChangesAsync();

        var dto = new UserMessageDto(
            message.Id,
            message.SenderId,
            sender.FullName,
            sender.AvatarColor ?? "#6366F1",
            sender.ProfilePictureUrl,
            sender.JobTitle,
            message.SenderCompanyId,
            sender.Company?.Name,
            message.ReceiverId,
            receiver.FullName,
            receiver.AvatarColor ?? "#6366F1",
            receiver.ProfilePictureUrl,
            receiver.JobTitle,
            message.ReceiverCompanyId,
            receiver.Company?.Name,
            message.Subject,
            message.Content,
            message.AttachmentUrl,
            message.AttachmentFileName,
            message.AttachmentFileSize,
            message.AttachmentContentType,
            message.IsRead,
            message.ReadAt,
            message.CreatedAt,
            true
        );

        return Ok(new { success = true, message = "Pesan berhasil dikirim.", data = dto });
    }

    [HttpPatch("{id:int}/read")]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        var currentUserId = _tenantService.UserId;
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        var message = await _context.Messages.FirstOrDefaultAsync(m => m.Id == id && m.ReceiverId == currentUserId);
        if (message == null) return NotFound(new { success = false, message = "Pesan tidak ditemukan." });

        if (!message.IsRead)
        {
            message.IsRead = true;
            message.ReadAt = DateTimeOffset.UtcNow;

            try
            {
                var relatedNotifs = await _context.UserNotifications
                    .Where(n => n.UserId == currentUserId && !n.IsRead && n.Category == "Message" && n.ActionUrl != null && n.ActionUrl.Contains(message.SenderId))
                    .ToListAsync();

                foreach (var rn in relatedNotifs)
                {
                    rn.IsRead = true;
                    rn.ReadAt = message.ReadAt;
                }
            }
            catch { }

            await _context.SaveChangesAsync();
        }

        return Ok(new { success = true, message = "Pesan ditandai sebagai telah dibaca." });
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllAsRead([FromQuery] string? contactId = null)
    {
        var currentUserId = _tenantService.UserId;
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        var query = _context.Messages.Where(m => m.ReceiverId == currentUserId && !m.IsRead);
        if (!string.IsNullOrEmpty(contactId))
        {
            query = query.Where(m => m.SenderId == contactId);
        }

        var unreadMessages = await query.ToListAsync();
        if (unreadMessages.Count > 0)
        {
            var now = DateTimeOffset.UtcNow;
            foreach (var m in unreadMessages)
            {
                m.IsRead = true;
                m.ReadAt = now;
            }

            try
            {
                var unreadNotificationsQuery = _context.UserNotifications
                    .Where(n => n.UserId == currentUserId && !n.IsRead && n.Category == "Message");
                if (!string.IsNullOrEmpty(contactId))
                {
                    unreadNotificationsQuery = unreadNotificationsQuery.Where(n => n.ActionUrl != null && n.ActionUrl.Contains(contactId));
                }
                var relatedNotifs = await unreadNotificationsQuery.ToListAsync();
                foreach (var n in relatedNotifs)
                {
                    n.IsRead = true;
                    n.ReadAt = now;
                }
            }
            catch { }

            await _context.SaveChangesAsync();
        }

        return Ok(new { success = true, message = $"{unreadMessages.Count} pesan ditandai telah dibaca." });
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount()
    {
        await EnsureMessageTablesAsync();

        var currentUserId = _tenantService.UserId;
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        var unreadCount = await _context.Messages
            .AsNoTracking()
            .CountAsync(m => m.ReceiverId == currentUserId && !m.IsRead);

        return Ok(new { success = true, unreadCount });
    }

    [HttpPost("sync")]
    public async Task<IActionResult> SyncMessages([FromQuery] DateTimeOffset? since = null)
    {
        await EnsureMessageTablesAsync();

        var currentUserId = _tenantService.UserId;
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        var unreadCount = await _context.Messages
            .AsNoTracking()
            .CountAsync(m => m.ReceiverId == currentUserId && !m.IsRead);

        var query = _context.Messages
            .Include(m => m.Sender)
            .Include(m => m.Receiver)
            .AsNoTracking()
            .Where(m => m.SenderId == currentUserId || m.ReceiverId == currentUserId);

        if (since.HasValue)
        {
            query = query.Where(m => m.CreatedAt >= since.Value);
        }

        var recentMessages = await query.OrderByDescending(m => m.CreatedAt).Take(20).ToListAsync();

        return Ok(new
        {
            success = true,
            serverTime = DateTimeOffset.UtcNow,
            unreadCount,
            newCount = recentMessages.Count,
            hasNew = recentMessages.Count > 0
        });
    }
}
