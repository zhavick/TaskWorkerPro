namespace TrackerKerja.Domain.Entities;

/// <summary>
/// Preferensi notifikasi per-pengguna (enable / disable per saluran/kategori).
/// Jika baris tidak ada, nilai default = aktif.
/// </summary>
public class UserNotificationPreference
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
