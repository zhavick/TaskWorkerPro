using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Hubs;
using TrackerKerja.Infrastructure.Persistence;

namespace TrackerKerja.Infrastructure.Services;

public class NotificationService : INotificationService
{
    private readonly AppDbContext _context;
    private readonly IHubContext<NotificationHub> _hubContext;

    public NotificationService(AppDbContext context, IHubContext<NotificationHub> hubContext)
    {
        _context = context;
        _hubContext = hubContext;
    }

    private async Task SyncSequenceAsync()
    {
        if (!_context.Database.IsRelational()) return;
        var providerName = _context.Database.ProviderName ?? string.Empty;
        if (!providerName.Contains("Npgsql", StringComparison.OrdinalIgnoreCase)) return;

        try
        {
            await _context.Database.ExecuteSqlRawAsync(
                "SELECT setval(pg_get_serial_sequence('user_notifications', 'id'), COALESCE((SELECT MAX(id) FROM user_notifications), 1), (SELECT COUNT(*) > 0 FROM user_notifications));");
        }
        catch
        {
            // Ignore
        }
    }

    public async Task<NotificationDto> SendNotificationAsync(
        string userId,
        int companyId,
        string title,
        string message,
        string category = "Task",
        string? actionUrl = null,
        string? createdByUserId = null)
    {
        // Hormati preferensi notifikasi pengguna (enable / disable)
        var prefKey = NotificationPreferenceHelper.KeyForCategory(category);
        if (prefKey != null && !await NotificationPreferenceHelper.IsEnabledAsync(_context, userId, prefKey))
        {
            return new NotificationDto(
                0, userId, companyId, title.Trim(), message.Trim(),
                string.IsNullOrWhiteSpace(category) ? "Task" : category.Trim(),
                actionUrl, true, null, DateTimeOffset.UtcNow, null);
        }

        var notification = new UserNotification
        {
            UserId = userId,
            CompanyId = companyId,
            Title = title.Trim(),
            Message = message.Trim(),
            Category = string.IsNullOrWhiteSpace(category) ? "Task" : category.Trim(),
            ActionUrl = actionUrl,
            IsRead = false,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedByUserId = createdByUserId
        };

        _context.UserNotifications.Add(notification);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            await SyncSequenceAsync();
            await _context.SaveChangesAsync();
        }

        string? creatorName = null;
        if (!string.IsNullOrEmpty(createdByUserId))
        {
            var creator = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == createdByUserId);
            creatorName = creator?.FullName ?? creator?.UserName;
        }

        var dto = new NotificationDto(
            notification.Id,
            notification.UserId,
            notification.CompanyId,
            notification.Title,
            notification.Message,
            notification.Category,
            notification.ActionUrl,
            notification.IsRead,
            notification.ReadAt,
            notification.CreatedAt,
            creatorName
        );

        // Push real-time event to user
        await _hubContext.Clients.User(userId).SendAsync("ReceiveNotification", dto);

        return dto;
    }

    public async Task<int> BroadcastCompanyAsync(
        int companyId,
        string title,
        string message,
        string category = "Broadcast",
        string? actionUrl = null,
        string? createdByUserId = null)
    {
        var activeUsers = await _context.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(u => u.CompanyId == companyId && u.IsApproved && u.IsActive)
            .ToListAsync();

        if (activeUsers.Count == 0) return 0;

        string? creatorName = null;
        if (!string.IsNullOrEmpty(createdByUserId))
        {
            var creator = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == createdByUserId);
            creatorName = creator?.FullName ?? creator?.UserName;
        }

        var now = DateTimeOffset.UtcNow;
        var cleanCategory = string.IsNullOrWhiteSpace(category) ? "Broadcast" : category.Trim();
        var cleanTitle = title.Trim();
        var cleanMessage = message.Trim();

        var broadcastKey = NotificationPreferenceHelper.KeyForCategory(cleanCategory);
        if (broadcastKey != null)
        {
            await NotificationPreferenceHelper.EnsureSchemaAsync(_context);
            var disabledIds = (await _context.UserNotificationPreferences.AsNoTracking()
                .Where(p => p.Key == broadcastKey && !p.IsEnabled)
                .Select(p => p.UserId)
                .ToListAsync()).ToHashSet();
            if (disabledIds.Count > 0)
                activeUsers = activeUsers.Where(u => !disabledIds.Contains(u.Id)).ToList();
            if (activeUsers.Count == 0) return 0;
        }

        var notifications = activeUsers.Select(u => new UserNotification
        {
            UserId = u.Id,
            CompanyId = companyId,
            Title = cleanTitle,
            Message = cleanMessage,
            Category = cleanCategory,
            ActionUrl = actionUrl,
            IsRead = false,
            CreatedAt = now,
            CreatedByUserId = createdByUserId
        }).ToList();

        _context.UserNotifications.AddRange(notifications);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            await SyncSequenceAsync();
            await _context.SaveChangesAsync();
        }

        // Broadcast to company group
        var sampleDto = new NotificationDto(
            0,
            string.Empty,
            companyId,
            cleanTitle,
            cleanMessage,
            cleanCategory,
            actionUrl,
            false,
            null,
            now,
            creatorName
        );

        if (broadcastKey != null)
        {
            await _hubContext.Clients.Users(activeUsers.Select(u => u.Id).ToList()).SendAsync("ReceiveNotification", sampleDto);
        }
        else
        {
            await _hubContext.Clients.Group($"company_{companyId}").SendAsync("ReceiveNotification", sampleDto);
        }

        return notifications.Count;
    }
}
