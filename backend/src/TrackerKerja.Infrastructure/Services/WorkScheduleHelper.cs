using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Persistence;

namespace TrackerKerja.Infrastructure.Services;

public static class WorkScheduleHelper
{
    public const string AlignWithWorkingHoursKey = "TaskDurationAlignWithWorkingHours";
    public const string DefaultWorkStartKey = "DefaultWorkStartTime";
    public const string DefaultWorkEndKey = "DefaultWorkEndTime";
    public const string UserScheduleKeyPrefix = "UserWorkSchedule_";

    public const string FallbackWorkStart = "08:00";
    public const string FallbackWorkEnd = "17:00";
    public static readonly TimeSpan WibOffset = TimeSpan.FromHours(7);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private sealed class StoredUserSchedule
    {
        public string WorkStartTime { get; set; } = FallbackWorkStart;
        public string WorkEndTime { get; set; } = FallbackWorkEnd;
        public bool RandomizeEnabled { get; set; }
        public int RandomizeRangeMinutes { get; set; } = 15;
    }

    public static bool TryParseTime(string? value, out TimeOnly time)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            var trimmed = value.Trim();
            if (TimeOnly.TryParseExact(trimmed, "HH:mm", out time) ||
                TimeOnly.TryParseExact(trimmed, "H:mm", out time) ||
                TimeOnly.TryParseExact(trimmed, "HH:mm:ss", out time))
            {
                return true;
            }
        }
        time = default;
        return false;
    }

    public static string NormalizeTimeString(string? value, string fallback)
    {
        return TryParseTime(value, out var parsed)
            ? parsed.ToString("HH:mm")
            : fallback;
    }

    public static async Task<bool> IsAlignWithWorkingHoursEnabledAsync(AppDbContext context, CancellationToken ct = default)
    {
        var setting = await context.SystemSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Key == AlignWithWorkingHoursKey, ct);

        if (setting == null || string.IsNullOrWhiteSpace(setting.Value))
        {
            return true; // Default checked / enabled
        }

        return !string.Equals(setting.Value.Trim(), "false", StringComparison.OrdinalIgnoreCase) &&
               !string.Equals(setting.Value.Trim(), "0", StringComparison.OrdinalIgnoreCase);
    }

    public static async Task<(string Start, string End)> GetGlobalDefaultWorkHoursAsync(AppDbContext context, CancellationToken ct = default)
    {
        var keys = new[] { DefaultWorkStartKey, DefaultWorkEndKey };
        var settings = await context.SystemSettings
            .AsNoTracking()
            .Where(s => keys.Contains(s.Key))
            .ToDictionaryAsync(s => s.Key, s => s.Value, ct);

        var start = settings.TryGetValue(DefaultWorkStartKey, out var sVal)
            ? NormalizeTimeString(sVal, FallbackWorkStart)
            : FallbackWorkStart;

        var end = settings.TryGetValue(DefaultWorkEndKey, out var eVal)
            ? NormalizeTimeString(eVal, FallbackWorkEnd)
            : FallbackWorkEnd;

        return (start, end);
    }

    public static async Task<UserWorkScheduleDto> GetUserWorkScheduleAsync(
        AppDbContext context,
        string? userId,
        CancellationToken ct = default)
    {
        var alignEnabled = await IsAlignWithWorkingHoursEnabledAsync(context, ct);
        var (globalStart, globalEnd) = await GetGlobalDefaultWorkHoursAsync(context, ct);

        var workStart = globalStart;
        var workEnd = globalEnd;
        var randomizeEnabled = false;
        var randomizeRange = 15;
        var hasCustomSchedule = false;

        if (!string.IsNullOrWhiteSpace(userId))
        {
            var key = $"{UserScheduleKeyPrefix}{userId}";
            var userSetting = await context.SystemSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Key == key, ct);

            if (userSetting != null && !string.IsNullOrWhiteSpace(userSetting.Value))
            {
                try
                {
                    var parsed = JsonSerializer.Deserialize<StoredUserSchedule>(userSetting.Value, JsonOptions);
                    if (parsed != null)
                    {
                        workStart = NormalizeTimeString(parsed.WorkStartTime, globalStart);
                        workEnd = NormalizeTimeString(parsed.WorkEndTime, globalEnd);
                        randomizeEnabled = parsed.RandomizeEnabled;
                        randomizeRange = Math.Clamp(parsed.RandomizeRangeMinutes, 0, 120);
                        hasCustomSchedule = true;
                    }
                }
                catch
                {
                    // Fallback to global defaults if JSON is malformed
                }
            }
        }

        return new UserWorkScheduleDto(
            workStart,
            workEnd,
            randomizeEnabled,
            randomizeRange,
            alignEnabled,
            hasCustomSchedule
        );
    }

    public static async Task<UserWorkScheduleDto> SaveUserWorkScheduleAsync(
        AppDbContext context,
        string userId,
        UpdateUserWorkScheduleRequest request,
        CancellationToken ct = default)
    {
        var (globalStart, globalEnd) = await GetGlobalDefaultWorkHoursAsync(context, ct);
        var normalizedStart = NormalizeTimeString(request.WorkStartTime, globalStart);
        var normalizedEnd = NormalizeTimeString(request.WorkEndTime, globalEnd);
        var clampedRange = Math.Clamp(request.RandomizeRangeMinutes, 0, 120);

        var stored = new StoredUserSchedule
        {
            WorkStartTime = normalizedStart,
            WorkEndTime = normalizedEnd,
            RandomizeEnabled = request.RandomizeEnabled,
            RandomizeRangeMinutes = clampedRange
        };

        var json = JsonSerializer.Serialize(stored, JsonOptions);
        var key = $"{UserScheduleKeyPrefix}{userId}";

        var existing = await context.SystemSettings.FirstOrDefaultAsync(s => s.Key == key, ct);
        if (existing != null)
        {
            existing.Value = json;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
        }
        else
        {
            context.SystemSettings.Add(new SystemSetting
            {
                Key = key,
                Value = json,
                Description = $"Preferensi jadwal kerja dan pengacakan presensi pengguna {userId}",
                UpdatedAt = DateTimeOffset.UtcNow
            });
        }

        await context.SaveChangesAsync(ct);

        var alignEnabled = await IsAlignWithWorkingHoursEnabledAsync(context, ct);
        return new UserWorkScheduleDto(
            normalizedStart,
            normalizedEnd,
            request.RandomizeEnabled,
            clampedRange,
            alignEnabled,
            true
        );
    }

    public static (DateTimeOffset ClockInUtc, DateTimeOffset ClockOutUtc, double TotalHours) BuildAttendanceTimes(
        DateOnly date,
        string workStartStr,
        string workEndStr,
        bool randomize,
        int randomizeRangeMinutes,
        Random? rng = null)
    {
        var startTime = TryParseTime(workStartStr, out var st) ? st : new TimeOnly(8, 0);
        var endTime = TryParseTime(workEndStr, out var et) ? et : new TimeOnly(17, 0);

        var clockInWib = new DateTimeOffset(date.Year, date.Month, date.Day, startTime.Hour, startTime.Minute, 0, WibOffset);
        var clockOutWib = new DateTimeOffset(date.Year, date.Month, date.Day, endTime.Hour, endTime.Minute, 0, WibOffset);
        if (clockOutWib <= clockInWib)
        {
            clockOutWib = clockOutWib.AddDays(1);
        }

        if (randomize && randomizeRangeMinutes > 0)
        {
            var random = rng ?? Random.Shared;
            var range = Math.Clamp(randomizeRangeMinutes, 1, 120);
            var inDelta = random.Next(-range, range + 1);
            var outDelta = random.Next(-range, range + 1);

            clockInWib = clockInWib.AddMinutes(inDelta);
            clockOutWib = clockOutWib.AddMinutes(outDelta);

            if (clockOutWib <= clockInWib.AddMinutes(30))
            {
                clockOutWib = clockInWib.AddHours(1);
            }
        }

        var grossHours = (clockOutWib - clockInWib).TotalHours;
        // Kurangi 1 jam istirahat siang untuk shift kerja penuh (>= 6 jam), mis. 08:00 - 17:00 = 8.0 jam kerja efektif
        var effectiveHours = grossHours >= 6.0 ? grossHours - 1.0 : grossHours;
        var totalHours = Math.Round(Math.Max(0.1, effectiveHours), 2);
        return (clockInWib.ToUniversalTime(), clockOutWib.ToUniversalTime(), totalHours);
    }

    public static async Task<(DateTimeOffset StartTimeUtc, DateTimeOffset EndTimeUtc, bool AlignedWithWorkingHours, string WorkStartTime, string WorkEndTime)>
        ResolveTaskSessionWindowAsync(
            AppDbContext context,
            string userId,
            int durationMinutes,
            DateOnly? targetDate = null,
            DateTimeOffset? nowUtcOverride = null,
            CancellationToken ct = default)
    {
        var safeDuration = Math.Max(1, durationMinutes);
        var nowUtc = nowUtcOverride ?? DateTimeOffset.UtcNow;
        var schedule = await GetUserWorkScheduleAsync(context, userId, ct);

        if (!schedule.AlignTaskDurationWithWorkingHours)
        {
            var start = nowUtc;
            var end = start.AddMinutes(safeDuration);
            return (start, end, false, schedule.WorkStartTime, schedule.WorkEndTime);
        }

        var nowWib = nowUtc.ToOffset(WibOffset);
        var date = targetDate ?? DateOnly.FromDateTime(nowWib.DateTime);

        var startTime = TryParseTime(schedule.WorkStartTime, out var st) ? st : new TimeOnly(8, 0);
        var endTime = TryParseTime(schedule.WorkEndTime, out var et) ? et : new TimeOnly(17, 0);

        var workStartWib = new DateTimeOffset(date.Year, date.Month, date.Day, startTime.Hour, startTime.Minute, 0, WibOffset);
        var workEndWib = new DateTimeOffset(date.Year, date.Month, date.Day, endTime.Hour, endTime.Minute, 0, WibOffset);
        if (workEndWib <= workStartWib)
        {
            workEndWib = workEndWib.AddDays(1);
        }

        // Periksa apakah user sudah memiliki presensi khusus hari itu (jika belum punya jadwal kustom)
        if (!schedule.HasCustomSchedule)
        {
            var attendance = await context.Attendances
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.UserId == userId && a.Date == date, ct);

            if (attendance?.ClockIn.HasValue == true)
            {
                var attInWib = attendance.ClockIn.Value.ToOffset(WibOffset);
                workStartWib = attInWib;
                if (attendance.ClockOut.HasValue && attendance.ClockOut.Value > attendance.ClockIn.Value)
                {
                    workEndWib = attendance.ClockOut.Value.ToOffset(WibOffset);
                }
                else if (workEndWib <= workStartWib)
                {
                    workEndWib = workStartWib.AddHours(9);
                }
            }
        }

        var dayStartUtc = new DateTimeOffset(date.Year, date.Month, date.Day, 0, 0, 0, WibOffset).ToUniversalTime();
        var dayEndUtc = new DateTimeOffset(date.Year, date.Month, date.Day, 23, 59, 59, WibOffset).ToUniversalTime();

        var existingSessions = await context.Sessions
            .AsNoTracking()
            .Where(s => s.UserId == userId && s.StartTime >= dayStartUtc && s.StartTime <= dayEndUtc)
            .Select(s => new { s.StartTime, s.EndTime, s.Duration })
            .ToListAsync(ct);

        DateTimeOffset candidateStartWib = workStartWib;
        if (existingSessions.Count > 0)
        {
            var latestEndUtc = existingSessions
                .Select(s => s.EndTime ?? s.StartTime.AddSeconds(Math.Max(0, s.Duration)))
                .Max();
            var latestEndWib = latestEndUtc.ToOffset(WibOffset);

            if (latestEndWib > workStartWib && latestEndWib < workEndWib)
            {
                candidateStartWib = latestEndWib;
            }
        }

        var candidateEndWib = candidateStartWib.AddMinutes(safeDuration);
        var windowMinutes = (workEndWib - workStartWib).TotalMinutes;

        if (candidateEndWib > workEndWib)
        {
            if (safeDuration <= windowMinutes)
            {
                candidateEndWib = workEndWib;
                candidateStartWib = workEndWib.AddMinutes(-safeDuration);
            }
            else
            {
                candidateStartWib = workStartWib;
                candidateEndWib = workStartWib.AddMinutes(safeDuration);
            }
        }

        return (
            candidateStartWib.ToUniversalTime(),
            candidateEndWib.ToUniversalTime(),
            true,
            workStartWib.ToString("HH:mm"),
            workEndWib.ToString("HH:mm")
        );
    }
}
