using Microsoft.EntityFrameworkCore;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Persistence;

namespace TrackerKerja.Infrastructure.Services;

/// <summary>
/// Kunci preferensi notifikasi + pemetaan kategori notifikasi -> kunci preferensi.
/// </summary>
public static class NotificationPreferenceHelper
{
    public const string TaskAssignment = "task-assignment";
    public const string DeadlineReminder = "deadline-reminder";
    public const string AnnouncementModal = "announcement-modal";
    public const string SecurityAlerts = "security-alerts";

    public static readonly string[] AllKeys =
    {
        TaskAssignment, DeadlineReminder, AnnouncementModal, SecurityAlerts
    };

    private static bool _schemaChecked;
    private static readonly SemaphoreSlim _lock = new(1, 1);

    /// <summary>Kategori notifikasi -> kunci preferensi (null = tidak dapat dinonaktifkan).</summary>
    public static string? KeyForCategory(string? category)
    {
        switch ((category ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "task":
            case "project":
                return TaskAssignment;
            case "deadline":
            case "reminder":
                return DeadlineReminder;
            case "announcement":
                return AnnouncementModal;
            case "security":
                return SecurityAlerts;
            default:
                return null;
        }
    }

    public static async Task EnsureSchemaAsync(AppDbContext context)
    {
        if (_schemaChecked) return;
        await _lock.WaitAsync();
        try
        {
            if (_schemaChecked) return;
            if (context.Database.IsRelational())
            {
                var isPostgres = (context.Database.ProviderName ?? string.Empty)
                    .Contains("Npgsql", StringComparison.OrdinalIgnoreCase);
                var statements = isPostgres
                    ? new[]
                    {
                        @"CREATE TABLE IF NOT EXISTS user_notification_preferences (
                            id SERIAL PRIMARY KEY,
                            user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
                            key VARCHAR(100) NOT NULL,
                            is_enabled BOOLEAN NOT NULL DEFAULT TRUE,
                            updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
                        );",
                        @"CREATE UNIQUE INDEX IF NOT EXISTS ux_user_notification_preferences_user_key ON user_notification_preferences(user_id, key);"
                    }
                    : new[]
                    {
                        @"CREATE TABLE IF NOT EXISTS user_notification_preferences (
                            id INTEGER PRIMARY KEY AUTOINCREMENT,
                            user_id TEXT NOT NULL,
                            key TEXT NOT NULL,
                            is_enabled INTEGER NOT NULL DEFAULT 1,
                            updated_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
                        );",
                        @"CREATE UNIQUE INDEX IF NOT EXISTS ux_user_notification_preferences_user_key ON user_notification_preferences(user_id, key);"
                    };
                foreach (var sql in statements)
                {
                    try { await context.Database.ExecuteSqlRawAsync(sql); } catch { }
                }
            }
            _schemaChecked = true;
        }
        catch { }
        finally { _lock.Release(); }
    }

    /// <summary>Apakah pengguna mengaktifkan preferensi tertentu (default: aktif).</summary>
    public static async Task<bool> IsEnabledAsync(AppDbContext context, string userId, string key)
    {
        if (string.IsNullOrEmpty(userId)) return true;
        try
        {
            await EnsureSchemaAsync(context);
            var pref = await context.UserNotificationPreferences
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId && p.Key == key);
            return pref?.IsEnabled ?? true;
        }
        catch
        {
            return true; // gagal baca preferensi -> jangan menghilangkan notifikasi
        }
    }

    public static async Task<Dictionary<string, bool>> GetAllAsync(AppDbContext context, string userId)
    {
        var result = AllKeys.ToDictionary(k => k, _ => true);
        await EnsureSchemaAsync(context);
        var prefs = await context.UserNotificationPreferences
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .ToListAsync();
        foreach (var p in prefs)
            if (result.ContainsKey(p.Key)) result[p.Key] = p.IsEnabled;
        return result;
    }
}
