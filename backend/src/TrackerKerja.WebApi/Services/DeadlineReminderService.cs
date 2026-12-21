using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Infrastructure.Persistence;

namespace TrackerKerja.WebApi.Services;

/// <summary>
/// Mengirim pengingat 24 jam sebelum tenggat tugas (kategori "Deadline").
/// Pengiriman otomatis dilewati bila pengguna menonaktifkan "Pengingat Batas Waktu".
/// </summary>
public class DeadlineReminderService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DeadlineReminderService> _logger;

    public DeadlineReminderService(IServiceScopeFactory scopeFactory, ILogger<DeadlineReminderService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Deadline reminder run failed");
            }
            await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
        }
    }

    public async Task<int> RunOnceAsync(CancellationToken ct = default)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var notifier = scope.ServiceProvider.GetRequiredService<INotificationService>();

        var now = DateTimeOffset.UtcNow;
        var limit = now.AddHours(24);

        var tasks = await context.Tasks.IgnoreQueryFilters()
            .AsNoTracking()
            .Where(t => t.AssignedToUserId != null && t.DueDate != null
                        && t.DueDate > now && t.DueDate <= limit
                        && t.Status != Domain_Done && t.CompanyId != null)
            .Select(t => new { t.Id, t.Title, t.AssignedToUserId, t.CompanyId, t.DueDate })
            .Take(500)
            .ToListAsync(ct);

        var sent = 0;
        foreach (var t in tasks)
        {
            var url = $"/tasks?deadline={t.Id}";
            var since = now.AddHours(-48);
            var exists = await context.UserNotifications.IgnoreQueryFilters()
                .AnyAsync(n => n.UserId == t.AssignedToUserId && n.ActionUrl == url && n.CreatedAt >= since, ct);
            if (exists) continue;

            var dto = await notifier.SendNotificationAsync(
                t.AssignedToUserId!, t.CompanyId!.Value,
                "Pengingat Batas Waktu",
                $"Tugas \"{t.Title}\" berakhir dalam 24 jam ({t.DueDate!.Value.ToOffset(TimeSpan.FromHours(7)):dd MMM yyyy HH:mm} WIB).",
                "Deadline", url, null);
            if (dto.Id > 0) sent++;
        }
        return sent;
    }

    private const TrackerKerja.Domain.Enums.TaskStatus Domain_Done = TrackerKerja.Domain.Enums.TaskStatus.Done;
}
