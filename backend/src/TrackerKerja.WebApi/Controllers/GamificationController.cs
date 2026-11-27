using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Domain.Enums;
using TrackerKerja.Infrastructure.Persistence;

namespace TrackerKerja.WebApi.Controllers;

[ApiController]
[Route("api/gamification")]
[Authorize]
public class GamificationController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _tenantService;
    private readonly IBadgeEvaluationService? _badgeService;

    public GamificationController(
        AppDbContext context,
        ICurrentTenantService tenantService,
        IBadgeEvaluationService? badgeService = null)
    {
        _context = context;
        _tenantService = tenantService;
        _badgeService = badgeService;
    }

    public static async Task<(bool IsUnlocked, int ConsecutiveTaskDays)> EvaluateTaskGamificationEligibilityAsync(
        AppDbContext context,
        string? userId,
        bool isAdminOrPm = false)
    {
        if (isAdminOrPm)
        {
            return (true, 2);
        }

        if (string.IsNullOrEmpty(userId))
        {
            return (false, 0);
        }

        var activeDates = new HashSet<DateOnly>();

        var userTasks = await context.Tasks
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(t => t.CreatedByUserId == userId || t.AssignedToUserId == userId)
            .Select(t => new
            {
                t.CreatedByUserId,
                t.AssignedToUserId,
                t.CreatedAt,
                t.UpdatedAt,
                t.StartDate,
                t.Status,
                t.Progress,
                HasObstacle = t.Obstacle != null && t.Obstacle != "",
                HasSolution = t.Solution != null && t.Solution != ""
            })
            .ToListAsync();

        foreach (var t in userTasks)
        {
            bool isCreator = t.CreatedByUserId == userId;
            bool isActivelyWorked = t.AssignedToUserId == userId &&
                (t.Status != Domain.Enums.TaskStatus.Todo || t.Progress > 0 || t.HasObstacle || t.HasSolution || t.UpdatedAt > t.CreatedAt.AddSeconds(5));

            if (isCreator)
            {
                activeDates.Add(DateOnly.FromDateTime(t.CreatedAt.UtcDateTime));
                if (t.StartDate.HasValue)
                {
                    activeDates.Add(DateOnly.FromDateTime(t.StartDate.Value.UtcDateTime));
                }
                if (t.UpdatedAt.UtcDateTime.Date > t.CreatedAt.UtcDateTime.Date)
                {
                    activeDates.Add(DateOnly.FromDateTime(t.UpdatedAt.UtcDateTime));
                }
            }
            else if (isActivelyWorked)
            {
                activeDates.Add(DateOnly.FromDateTime(t.UpdatedAt.UtcDateTime));
                if (t.StartDate.HasValue)
                {
                    activeDates.Add(DateOnly.FromDateTime(t.StartDate.Value.UtcDateTime));
                }
            }
        }

        var sessionDates = await context.Sessions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .Select(s => new { s.StartTime, s.EndTime })
            .ToListAsync();

        foreach (var s in sessionDates)
        {
            activeDates.Add(DateOnly.FromDateTime(s.StartTime.UtcDateTime));
            if (s.EndTime.HasValue)
            {
                activeDates.Add(DateOnly.FromDateTime(s.EndTime.Value.UtcDateTime));
            }
        }

        var auditDates = await context.AuditLogs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(a => a.UserId == userId &&
                        (a.ControllerName == "Tasks" || a.ControllerName == "Timesheets") &&
                        (a.HttpMethod == "POST" || a.HttpMethod == "PUT" || a.HttpMethod == "PATCH"))
            .Select(a => a.Timestamp)
            .ToListAsync();

        foreach (var ts in auditDates)
        {
            activeDates.Add(DateOnly.FromDateTime(ts.UtcDateTime));
        }

        if (activeDates.Count == 0)
        {
            return (false, 0);
        }

        var sortedDates = activeDates.OrderBy(d => d).ToList();
        int maxConsecutive = 1;
        int currentRun = 1;

        for (int i = 1; i < sortedDates.Count; i++)
        {
            int diff = sortedDates[i].DayNumber - sortedDates[i - 1].DayNumber;
            if (diff == 1)
            {
                currentRun++;
                if (currentRun > maxConsecutive)
                {
                    maxConsecutive = currentRun;
                }
            }
            else if (diff > 1)
            {
                currentRun = 1;
            }
        }

        return (maxConsecutive >= 2, maxConsecutive);
    }

    [HttpGet("status")]
    public async Task<IActionResult> GetGamificationStatus()
    {
        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var isAdmin = _tenantService.IsAdmin || (User?.Identity?.IsAuthenticated == true && (User.IsInRole("Administrator") || User.IsInRole("Project Manager") || User.IsInRole("ProjectManager")));
        var (hasCreatedTask, consecutiveTaskDays) = await EvaluateTaskGamificationEligibilityAsync(_context, userId, isAdmin);
        var (_, _, _, _, _, _, _, _, _, requireMonthlyLoginForBadgeUnlock, monthlyBadgeUnlockDaysThreshold, badgeDirectPointsEnabled) = await GetGamificationSettingsAsync();

        if (!hasCreatedTask)
        {
            var emptyDto = new GamificationSummaryDto(
                TotalCurrentPoints: 0,
                MonthlyCheckInPoints: 0,
                BadgePoints: 0,
                CurrentStreakDays: 0,
                HasCheckedInToday: false,
                DaysCheckedInThisMonth: 0,
                Reached15DaysMilestone: false,
                Reached30DaysMilestone: false,
                TotalBadgesUnlocked: 0,
                HasCreatedTask: false,
                ConsecutiveTaskDays: consecutiveTaskDays,
                RequiredConsecutiveTaskDays: 2,
                RequireMonthlyLoginForBadgeUnlock: requireMonthlyLoginForBadgeUnlock,
                MonthlyBadgeUnlockDaysThreshold: monthlyBadgeUnlockDaysThreshold,
                IsMonthlyBadgeUnlocked: false,
                LockedBadgePoints: 0
            );
            return Ok(new { success = true, data = emptyDto });
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var currentMonth = today.Month;
        var currentYear = today.Year;

        // 1. Check-ins this month
        var checkInsThisMonth = await _context.DailyCheckIns
            .Where(c => c.UserId == userId && c.CheckInDate.Month == currentMonth && c.CheckInDate.Year == currentYear)
            .OrderByDescending(c => c.CheckInDate)
            .ToListAsync();

        bool hasCheckedInToday = checkInsThisMonth.Any(c => c.CheckInDate == today);
        int daysCheckedInThisMonth = checkInsThisMonth.Count;
        int monthlyCheckInPoints = checkInsThisMonth.Sum(c => c.PointsEarned);

        // Milestones
        bool reached15 = daysCheckedInThisMonth >= 15;
        bool reached30 = daysCheckedInThisMonth >= 30;
        int milestoneBonus = (reached15 ? 100 : 0) + (reached30 ? 200 : 0);

        // Rule: Badge unlocking condition (login/checkin threshold in current month)
        bool isMonthlyBadgeUnlocked = !requireMonthlyLoginForBadgeUnlock || badgeDirectPointsEnabled || (daysCheckedInThisMonth >= monthlyBadgeUnlockDaysThreshold);

        if (_badgeService != null && isMonthlyBadgeUnlocked)
        {
            await _badgeService.EvaluateBadgesAsync(userId);
        }

        // 2. Permanent additive badge points (only added if rule condition is met or direct points enabled)
        var userBadges = await _context.UserBadges
            .Include(ub => ub.Badge)
            .Where(ub => ub.UserId == userId)
            .ToListAsync();

        int rawBadgePoints = userBadges.Sum(ub => ub.Badge.Points);
        int effectiveBadgePoints = (badgeDirectPointsEnabled || isMonthlyBadgeUnlocked) ? rawBadgePoints : 0;
        int lockedBadgePoints = (badgeDirectPointsEnabled || isMonthlyBadgeUnlocked) ? 0 : rawBadgePoints;

        // 3. Claims spent
        var pointsSpent = await _context.RewardClaims
            .Where(rc => rc.UserId == userId && rc.Status != ClaimStatus.Rejected)
            .SumAsync(rc => rc.PointsSpent);

        int totalCurrentPoints = Math.Max(0, (monthlyCheckInPoints + milestoneBonus + effectiveBadgePoints) - pointsSpent);

        // 4. Streak calculation with 2-day tolerance
        int currentStreak = 0;
        var lastCheckIn = await _context.DailyCheckIns
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.CheckInDate)
            .FirstOrDefaultAsync();

        if (lastCheckIn != null)
        {
            var dayDiff = today.DayNumber - lastCheckIn.CheckInDate.DayNumber;
            if (dayDiff <= 2) // within 2 days tolerance
            {
                currentStreak = lastCheckIn.StreakDay;
            }
        }

        int displayedUnlockedBadgesCount = isMonthlyBadgeUnlocked ? userBadges.Count : 0;

        var dto = new GamificationSummaryDto(
            totalCurrentPoints,
            monthlyCheckInPoints + milestoneBonus,
            effectiveBadgePoints,
            currentStreak,
            hasCheckedInToday,
            daysCheckedInThisMonth,
            reached15,
            reached30,
            displayedUnlockedBadgesCount,
            HasCreatedTask: true,
            ConsecutiveTaskDays: consecutiveTaskDays,
            RequiredConsecutiveTaskDays: 2,
            RequireMonthlyLoginForBadgeUnlock: requireMonthlyLoginForBadgeUnlock,
            MonthlyBadgeUnlockDaysThreshold: monthlyBadgeUnlockDaysThreshold,
            IsMonthlyBadgeUnlocked: isMonthlyBadgeUnlocked,
            LockedBadgePoints: lockedBadgePoints
        );

        return Ok(new { success = true, data = dto });
    }

    [HttpPost("check-in")]
    [HttpPost("checkin")]
    public async Task<IActionResult> DailyCheckIn()
    {
        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var isAdmin = _tenantService.IsAdmin || (User?.Identity?.IsAuthenticated == true && (User.IsInRole("Administrator") || User.IsInRole("Project Manager") || User.IsInRole("ProjectManager")));
        var (hasCreatedTask, consecutiveTaskDays) = await EvaluateTaskGamificationEligibilityAsync(_context, userId, isAdmin);

        if (!hasCreatedTask)
        {
            return BadRequest(new 
            { 
                success = false, 
                message = $"Anda belum dapat melakukan check-in atau mengklaim hadiah poin. Silakan buat minimal 1 tugas (task) dan mengisi task selama 2 hari berturut-turut (saat ini: {consecutiveTaskDays}/2 hari) untuk mengaktifkan fitur gamifikasi Anda." 
            });
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var existingToday = await _context.DailyCheckIns
            .FirstOrDefaultAsync(c => c.UserId == userId && c.CheckInDate == today);

        if (existingToday != null)
        {
            return BadRequest(new { success = false, message = "Anda sudah melakukan Check-In untuk hari ini." });
        }

        // Get last check-in to determine streak
        var lastCheckIn = await _context.DailyCheckIns
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.CheckInDate)
            .FirstOrDefaultAsync();

        int newStreak = 1;
        if (lastCheckIn != null)
        {
            var dayDiff = today.DayNumber - lastCheckIn.CheckInDate.DayNumber;
            if (dayDiff == 1)
            {
                newStreak = lastCheckIn.StreakDay + 1;
            }
            else if (dayDiff == 2)
            {
                // 1 day skipped, within 2-day tolerance
                newStreak = lastCheckIn.StreakDay + 1;
            }
            else
            {
                // Streak broken
                newStreak = 1;
            }
        }

        var (_, _, _, _, _, _, dailyPts, milestonePts, _,
             requireMonthlyLoginForBadgeUnlock, monthlyBadgeUnlockDaysThreshold, badgeDirectPointsEnabled) = await GetGamificationSettingsAsync();
        bool isMonthlyMilestone = newStreak >= 30;
        int pointsEarned = dailyPts;
        if (isMonthlyMilestone)
        {
            pointsEarned += milestonePts; // Monthly streak 30-day bonus per FSD 5.20.3
        }

        var entry = new DailyCheckIn
        {
            UserId = userId,
            CheckInDate = today,
            CheckInTime = DateTimeOffset.UtcNow,
            PointsEarned = pointsEarned,
            StreakDay = newStreak,
            IsMonthlyMilestone = isMonthlyMilestone
        };

        _context.DailyCheckIns.Add(entry);
        await _context.SaveChangesAsync();

        var daysCheckedInThisMonth = await _context.DailyCheckIns
            .CountAsync(c => c.UserId == userId && c.CheckInDate.Month == today.Month && c.CheckInDate.Year == today.Year);

        bool isMonthlyBadgeUnlocked = !requireMonthlyLoginForBadgeUnlock || badgeDirectPointsEnabled || (daysCheckedInThisMonth >= monthlyBadgeUnlockDaysThreshold);

        if (_badgeService != null)
        {
            await _badgeService.EvaluateBadgesAsync(userId);
        }

        string message = isMonthlyMilestone
            ? $"Luar biasa! Anda mencapai Monthly Streak 30 Hari! +{pointsEarned} Poin diperoleh & reward milestone terbuka!"
            : $"Check-In berhasil! Anda mendapatkan +{pointsEarned} Poin. Rangkaian Streak: {newStreak} Hari.";

        if (requireMonthlyLoginForBadgeUnlock && !badgeDirectPointsEnabled)
        {
            if (daysCheckedInThisMonth == monthlyBadgeUnlockDaysThreshold)
            {
                message += $" Selamat! Anda telah mencapai target {monthlyBadgeUnlockDaysThreshold} hari login bulan ini! Lencana & poin badge Anda kini terbuka!";
            }
            else if (daysCheckedInThisMonth < monthlyBadgeUnlockDaysThreshold)
            {
                var remaining = monthlyBadgeUnlockDaysThreshold - daysCheckedInThisMonth;
                message += $" (Login {remaining} hari lagi bulan ini untuk membuka lencana & poin badge).";
            }
        }

        return Ok(new
        {
            success = true,
            message,
            pointsEarned,
            streakDay = newStreak,
            isMonthlyMilestone,
            daysCheckedInThisMonth,
            monthlyBadgeUnlockDaysThreshold,
            isMonthlyBadgeUnlocked
        });
    }

    [HttpGet("monthly-progress")]
    public async Task<IActionResult> GetMonthlyProgress()
    {
        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var currentMonth = today.Month;
        var currentYear = today.Year;

        var checkIns = await _context.DailyCheckIns
            .Where(c => c.UserId == userId && c.CheckInDate.Month == currentMonth && c.CheckInDate.Year == currentYear)
            .OrderBy(c => c.CheckInDate)
            .Select(c => c.CheckInDate)
            .ToListAsync();

        return Ok(new
        {
            success = true,
            totalDays = checkIns.Count,
            progress15Percent = Math.Min(100, (int)Math.Round((double)checkIns.Count / 15.0 * 100)),
            progress30Percent = Math.Min(100, (int)Math.Round((double)checkIns.Count / 30.0 * 100)),
            dates = checkIns
        });
    }

    [HttpGet("leaderboard")]
    public async Task<IActionResult> GetLeaderboard()
    {
        var companyId = _tenantService.CompanyId;
        if (!companyId.HasValue && !string.IsNullOrEmpty(_tenantService.UserId))
        {
            var me = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == _tenantService.UserId);
            companyId = me?.CompanyId;
        }
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var currentMonth = today.Month;
        var currentYear = today.Year;

        var (_, _, _, _, _, _, _, _, _,
             requireMonthlyLoginForBadgeUnlock, monthlyBadgeUnlockDaysThreshold, badgeDirectPointsEnabled) = await GetGamificationSettingsAsync();

        var users = await _context.Users
            .Where(u => u.IsApproved && (_tenantService.IsSuperAdmin && !companyId.HasValue ? true : u.CompanyId == companyId))
            .Include(u => u.DailyCheckIns.Where(c => c.CheckInDate.Month == currentMonth && c.CheckInDate.Year == currentYear))
            .Include(u => u.Badges).ThenInclude(b => b.Badge)
            .ToListAsync();

        var leaderboard = users.Select(u =>
        {
            var checkInPts = u.DailyCheckIns.Sum(c => c.PointsEarned);
            var daysCheckedIn = u.DailyCheckIns.Count;
            bool isUserBadgeUnlocked = !requireMonthlyLoginForBadgeUnlock || badgeDirectPointsEnabled || (daysCheckedIn >= monthlyBadgeUnlockDaysThreshold);
            var badgePts = isUserBadgeUnlocked ? u.Badges.Sum(b => b.Badge.Points) : 0;
            var lastCheckIn = u.DailyCheckIns.OrderByDescending(c => c.CheckInDate).FirstOrDefault();
            int streak = lastCheckIn?.StreakDay ?? 0;

            return new
            {
                UserId = u.Id,
                UserName = u.FullName,
                UserAvatar = u.ProfilePictureUrl,
                Points = checkInPts + badgePts,
                StreakDays = streak
            };
        })
        .OrderByDescending(x => x.Points)
        .ThenByDescending(x => x.StreakDays)
        .Select((x, idx) => new LeaderboardItemDto(
            x.UserId,
            x.UserName,
            x.UserAvatar,
            x.Points,
            x.StreakDays,
            idx + 1
        ))
        .Take(10)
        .ToList();

        return Ok(new { success = true, data = leaderboard });
    }

    [HttpGet("badges")]
    public async Task<IActionResult> GetBadges()
    {
        var userId = _tenantService.UserId;
        if (!string.IsNullOrEmpty(userId) && _badgeService != null)
        {
            await _badgeService.EvaluateBadgesAsync(userId);
        }

        var (_, _, _, _, _, _, _, _, _,
             requireMonthlyLoginForBadgeUnlock, monthlyBadgeUnlockDaysThreshold, badgeDirectPointsEnabled) = await GetGamificationSettingsAsync();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        int daysCheckedInThisMonth = 0;
        if (!string.IsNullOrEmpty(userId))
        {
            daysCheckedInThisMonth = await _context.DailyCheckIns
                .CountAsync(c => c.UserId == userId && c.CheckInDate.Month == today.Month && c.CheckInDate.Year == today.Year);
        }

        bool isMonthlyBadgeUnlocked = !requireMonthlyLoginForBadgeUnlock || badgeDirectPointsEnabled || (daysCheckedInThisMonth >= monthlyBadgeUnlockDaysThreshold);

        var masterBadges = await _context.MasterBadges
            .Where(b => b.IsActive)
            .OrderBy(b => b.OrderIndex)
            .ToListAsync();

        var myUnlocked = await _context.UserBadges
            .Where(ub => ub.UserId == userId)
            .ToDictionaryAsync(ub => ub.BadgeId, ub => ub.UnlockedAt);

        var result = masterBadges.Select(b =>
        {
            bool hasAchieved = myUnlocked.ContainsKey(b.Id);
            bool isUnlocked = isMonthlyBadgeUnlocked && hasAchieved;
            return new BadgeItemDto(
                b.Id,
                b.Code,
                b.Name,
                b.Description,
                b.Category,
                b.Icon,
                b.Color,
                b.Points,
                b.Rarity,
                isUnlocked,
                isUnlocked && myUnlocked.TryGetValue(b.Id, out var dt) ? dt : null
            );
        }).ToList();

        return Ok(new
        {
            success = true,
            data = result,
            requireMonthlyLoginForBadgeUnlock,
            monthlyBadgeUnlockDaysThreshold,
            daysCheckedInThisMonth,
            isMonthlyBadgeUnlocked
        });
    }

    [HttpGet("user/{userId}")]
    public async Task<IActionResult> GetUserBadges(string userId)
    {
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
        {
            return NotFound(new { success = false, message = "Pengguna tidak ditemukan." });
        }

        var (_, _, _, _, _, _, _, _, _,
             requireMonthlyLoginForBadgeUnlock, monthlyBadgeUnlockDaysThreshold, badgeDirectPointsEnabled) = await GetGamificationSettingsAsync();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var daysCheckedInThisMonth = await _context.DailyCheckIns
            .CountAsync(c => c.UserId == userId && c.CheckInDate.Month == today.Month && c.CheckInDate.Year == today.Year);

        bool isMonthlyBadgeUnlocked = !requireMonthlyLoginForBadgeUnlock || badgeDirectPointsEnabled || (daysCheckedInThisMonth >= monthlyBadgeUnlockDaysThreshold);

        var masterBadges = await _context.MasterBadges
            .Where(b => b.IsActive)
            .OrderBy(b => b.OrderIndex)
            .ToListAsync();

        var userUnlocked = await _context.UserBadges
            .Where(ub => ub.UserId == userId)
            .ToDictionaryAsync(ub => ub.BadgeId, ub => ub.UnlockedAt);

        var badges = masterBadges.Select(b =>
        {
            bool hasAchieved = userUnlocked.ContainsKey(b.Id);
            bool isUnlocked = isMonthlyBadgeUnlocked && hasAchieved;
            return new BadgeItemDto(
                b.Id,
                b.Code,
                b.Name,
                b.Description,
                b.Category,
                b.Icon,
                b.Color,
                b.Points,
                b.Rarity,
                isUnlocked,
                isUnlocked && userUnlocked.TryGetValue(b.Id, out var dt) ? dt : null
            );
        }).ToList();

        var rawBadgePoints = masterBadges.Where(b => userUnlocked.ContainsKey(b.Id)).Sum(b => b.Points);
        var totalBadgePoints = isMonthlyBadgeUnlocked ? rawBadgePoints : 0;
        var unlockedCount = isMonthlyBadgeUnlocked ? userUnlocked.Count : 0;

        return Ok(new
        {
            success = true,
            data = new
            {
                userId = user.Id,
                userName = user.FullName,
                avatarUrl = user.ProfilePictureUrl,
                totalBadgePoints,
                unlockedCount,
                isMonthlyBadgeUnlocked,
                daysCheckedInThisMonth,
                monthlyBadgeUnlockDaysThreshold,
                requireMonthlyLoginForBadgeUnlock,
                badges
            }
        });
    }

    private async Task<(
        decimal PointRupiahValue,
        int PointReferenceBase,
        decimal PointReferenceRupiah,
        decimal MonthlyClaimBudget,
        int MinClaimPoints,
        int MaxClaimPointsPerTx,
        int DailyCheckInPoints,
        int MonthlyMilestonePoints,
        bool EnableRewardClaims,
        bool RequireMonthlyLoginForBadgeUnlock,
        int MonthlyBadgeUnlockDaysThreshold,
        bool BadgeDirectPointsEnabled)> GetGamificationSettingsAsync()
    {
        var settings = await _context.SystemSettings
            .AsNoTracking()
            .Where(s => s.Key.StartsWith("Gamification") || s.Key.StartsWith("Gamification:"))
            .ToDictionaryAsync(s => s.Key, s => s.Value);

        int pointBase = 10;
        if (settings.TryGetValue("Gamification:PointReferenceBase", out var baseStr) && int.TryParse(baseStr, out var pb))
        {
            pointBase = pb > 0 ? pb : 10;
        }
        else if (settings.TryGetValue("Gamification_PointReferenceBase", out var pb2Str) && int.TryParse(pb2Str, out var pb2))
        {
            pointBase = pb2 > 0 ? pb2 : 10;
        }

        decimal pointRefRp = 100.00m;
        if (settings.TryGetValue("Gamification:PointReferenceRupiah", out var refRpStr) &&
            decimal.TryParse(refRpStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var prp))
        {
            pointRefRp = prp;
        }
        else if (settings.TryGetValue("Gamification_PointReferenceRupiah", out var refRp2Str) &&
                 decimal.TryParse(refRp2Str, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var prp2))
        {
            pointRefRp = prp2;
        }

        decimal pointVal = pointBase > 0 ? Math.Round(pointRefRp / pointBase, 4) : 10.00m;
        if (settings.TryGetValue("Gamification:PointRupiahValue", out var valStr) &&
            decimal.TryParse(valStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var pv))
        {
            pointVal = pv;
        }
        else if (settings.TryGetValue("Gamification_PointValueRupiah", out var valLegacyStr) &&
                 decimal.TryParse(valLegacyStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var pvl))
        {
            pointVal = pvl;
        }

        decimal monthlyBudget = 5000000.00m;
        if (settings.TryGetValue("Gamification:MonthlyClaimBudget", out var mbStr) &&
            decimal.TryParse(mbStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var mb))
        {
            monthlyBudget = mb;
        }

        int minClaim = 10;
        if (settings.TryGetValue("Gamification:MinClaimPoints", out var minStr) && int.TryParse(minStr, out var mcp))
        {
            minClaim = mcp;
        }

        int maxClaim = 1000;
        if (settings.TryGetValue("Gamification:MaxClaimPointsPerTx", out var maxStr) && int.TryParse(maxStr, out var mxcp))
        {
            maxClaim = mxcp;
        }

        int dailyPts = 10;
        if (settings.TryGetValue("Gamification:DailyCheckInPoints", out var dStr) && int.TryParse(dStr, out var dp))
        {
            dailyPts = dp;
        }
        else if (settings.TryGetValue("Gamification_DailyCheckInPoints", out var dStr2) && int.TryParse(dStr2, out var dp2))
        {
            dailyPts = dp2;
        }

        int milestonePts = 500;
        if (settings.TryGetValue("Gamification:MonthlyMilestonePoints", out var msStr) && int.TryParse(msStr, out var msp))
        {
            milestonePts = msp;
        }
        else if (settings.TryGetValue("Gamification_MonthlyStreakBonusPoints", out var msStr2) && int.TryParse(msStr2, out var msp2))
        {
            milestonePts = msp2;
        }

        bool enableClaims = true;
        if (settings.TryGetValue("Gamification:EnableRewardClaims", out var encStr) && bool.TryParse(encStr, out var ec))
        {
            enableClaims = ec;
        }

        bool requireMonthlyLoginForBadgeUnlock = true;
        if (settings.TryGetValue("Gamification:RequireMonthlyLoginForBadgeUnlock", out var rmlStr) && bool.TryParse(rmlStr, out var rml))
        {
            requireMonthlyLoginForBadgeUnlock = rml;
        }

        int monthlyBadgeUnlockDaysThreshold = 22;
        if (settings.TryGetValue("Gamification:MonthlyBadgeUnlockDaysThreshold", out var mudStr) && int.TryParse(mudStr, out var mud))
        {
            monthlyBadgeUnlockDaysThreshold = mud > 0 ? mud : 22;
        }

        bool badgeDirectPointsEnabled = false;
        if (settings.TryGetValue("Gamification:BadgeDirectPointsEnabled", out var bdpStr) && bool.TryParse(bdpStr, out var bdp))
        {
            badgeDirectPointsEnabled = bdp;
        }

        return (pointVal, pointBase, pointRefRp, monthlyBudget, minClaim, maxClaim, dailyPts, milestonePts, enableClaims,
                requireMonthlyLoginForBadgeUnlock, monthlyBadgeUnlockDaysThreshold, badgeDirectPointsEnabled);
    }

    [HttpGet("config")]
    public async Task<IActionResult> GetGamificationConfig()
    {
        var (pointRupiahVal, pointBase, pointRefRp, monthlyBudget, minClaim, maxClaim, dailyPts, milestonePts, enableClaims,
             requireMonthlyLoginForBadgeUnlock, monthlyBadgeUnlockDaysThreshold, badgeDirectPointsEnabled) = await GetGamificationSettingsAsync();

        var today = DateTime.UtcNow;
        var startOfMonth = new DateTimeOffset(new DateTime(today.Year, today.Month, 1), TimeSpan.Zero);

        var claimsQuery = _context.RewardClaims.AsNoTracking();

        var totalClaimsCount = await claimsQuery.CountAsync();
        var totalPointsClaimed = await claimsQuery
            .Where(c => c.Status != ClaimStatus.Rejected)
            .SumAsync(c => (int?)c.PointsSpent) ?? 0;

        var totalApprovedAmount = await claimsQuery
            .Where(c => c.Status == ClaimStatus.Approved)
            .SumAsync(c => (decimal?)c.RupiahEquivalent) ?? 0m;

        var totalPendingAmount = await claimsQuery
            .Where(c => c.Status == ClaimStatus.Pending)
            .SumAsync(c => (decimal?)c.RupiahEquivalent) ?? 0m;

        var totalSpentMonth = await claimsQuery
            .Where(c => c.Status == ClaimStatus.Approved && c.ClaimedAt >= startOfMonth)
            .SumAsync(c => (decimal?)c.RupiahEquivalent) ?? 0m;

        var remainingMonthlyBudget = Math.Max(0m, monthlyBudget - totalSpentMonth);
        var utilizationPercent = monthlyBudget > 0 ? (double)Math.Min(100m, Math.Round((totalSpentMonth / monthlyBudget) * 100m, 2)) : 0;

        var dto = new GamificationConfigDto(
            PointRupiahValue: pointRupiahVal,
            PointReferenceBase: pointBase,
            PointReferenceRupiah: pointRefRp,
            MonthlyClaimBudget: monthlyBudget,
            MinClaimPoints: minClaim,
            MaxClaimPointsPerTx: maxClaim,
            DailyCheckInPoints: dailyPts,
            MonthlyMilestonePoints: milestonePts,
            EnableRewardClaims: enableClaims,
            TotalClaimsCount: totalClaimsCount,
            TotalPointsClaimed: totalPointsClaimed,
            TotalApprovedAmount: totalApprovedAmount,
            TotalPendingAmount: totalPendingAmount,
            TotalSpentMonth: totalSpentMonth,
            RemainingMonthlyBudget: remainingMonthlyBudget,
            BudgetUtilizationPercent: utilizationPercent,
            RequireMonthlyLoginForBadgeUnlock: requireMonthlyLoginForBadgeUnlock,
            MonthlyBadgeUnlockDaysThreshold: monthlyBadgeUnlockDaysThreshold,
            BadgeDirectPointsEnabled: badgeDirectPointsEnabled
        );

        return Ok(new { success = true, data = dto });
    }

    [HttpPut("config")]
    public async Task<IActionResult> UpdateGamificationConfig([FromBody] UpdateGamificationConfigRequest request)
    {
        var isAuthorized = await IsUserProjectManagerOrAdminAsync();
        if (!isAuthorized)
        {
            return Forbid();
        }

        async Task UpsertSetting(string key, string value, string description)
        {
            var setting = await _context.SystemSettings.FirstOrDefaultAsync(s => s.Key == key);
            if (setting != null)
            {
                setting.Value = value;
                setting.UpdatedAt = DateTimeOffset.UtcNow;
            }
            else
            {
                _context.SystemSettings.Add(new SystemSetting
                {
                    Key = key,
                    Value = value,
                    Description = description,
                    UpdatedAt = DateTimeOffset.UtcNow
                });
            }
        }

        int pointBase = request.PointReferenceBase ?? 10;
        if (pointBase <= 0) pointBase = 10;

        decimal pointRefRp = request.PointReferenceRupiah ?? 100.00m;
        if (pointRefRp < 0) pointRefRp = 0m;

        decimal pointRupiahVal = request.PointRupiahValue ?? (pointBase > 0 ? Math.Round(pointRefRp / pointBase, 4) : 10.00m);
        if (request.PointReferenceBase.HasValue && request.PointReferenceRupiah.HasValue && !request.PointRupiahValue.HasValue)
        {
            pointRupiahVal = Math.Round(pointRefRp / pointBase, 4);
        }

        await UpsertSetting("Gamification:PointReferenceBase", pointBase.ToString(), "Jumlah poin acuan rasio konversi");
        await UpsertSetting("Gamification:PointReferenceRupiah", pointRefRp.ToString("F2", System.Globalization.CultureInfo.InvariantCulture), "Nilai Rupiah untuk poin acuan");
        await UpsertSetting("Gamification:PointRupiahValue", pointRupiahVal.ToString("F4", System.Globalization.CultureInfo.InvariantCulture), "Nilai 1 Poin dalam Rupiah");
        await UpsertSetting("Gamification_PointValueRupiah", pointRupiahVal.ToString("F2", System.Globalization.CultureInfo.InvariantCulture), "Nilai konversi 1 poin dalam rupiah (Legacy sync key)");

        if (request.MonthlyClaimBudget.HasValue)
        {
            await UpsertSetting("Gamification:MonthlyClaimBudget", request.MonthlyClaimBudget.Value.ToString("F2", System.Globalization.CultureInfo.InvariantCulture), "Batas anggaran pengeluaran klaim reward per bulan");
        }

        if (request.MinClaimPoints.HasValue)
        {
            await UpsertSetting("Gamification:MinClaimPoints", request.MinClaimPoints.Value.ToString(), "Batas minimum poin per klaim");
        }

        if (request.MaxClaimPointsPerTx.HasValue)
        {
            await UpsertSetting("Gamification:MaxClaimPointsPerTx", request.MaxClaimPointsPerTx.Value.ToString(), "Batas maksimum poin per transaksi klaim");
        }

        if (request.DailyCheckInPoints.HasValue)
        {
            await UpsertSetting("Gamification:DailyCheckInPoints", request.DailyCheckInPoints.Value.ToString(), "Poin perolehan per daily check-in");
            await UpsertSetting("Gamification_DailyCheckInPoints", request.DailyCheckInPoints.Value.ToString(), "Poin reward per daily check-in (Legacy sync key)");
        }

        if (request.MonthlyMilestonePoints.HasValue)
        {
            await UpsertSetting("Gamification:MonthlyMilestonePoints", request.MonthlyMilestonePoints.Value.ToString(), "Bonus poin streak 30 hari milestone");
            await UpsertSetting("Gamification_MonthlyStreakBonusPoints", request.MonthlyMilestonePoints.Value.ToString(), "Bonus poin streak 1 bulan penuh (Legacy sync key)");
        }

        if (request.EnableRewardClaims.HasValue)
        {
            await UpsertSetting("Gamification:EnableRewardClaims", request.EnableRewardClaims.Value.ToString().ToLowerInvariant(), "Status aktif/nonaktif modul klaim hadiah");
        }

        if (request.RequireMonthlyLoginForBadgeUnlock.HasValue)
        {
            await UpsertSetting("Gamification:RequireMonthlyLoginForBadgeUnlock", request.RequireMonthlyLoginForBadgeUnlock.Value.ToString().ToLowerInvariant(), "Syarat login bulanan untuk membuka badge");
        }

        if (request.MonthlyBadgeUnlockDaysThreshold.HasValue)
        {
            await UpsertSetting("Gamification:MonthlyBadgeUnlockDaysThreshold", request.MonthlyBadgeUnlockDaysThreshold.Value.ToString(), "Target hari login per bulan untuk unlock badge");
        }

        if (request.BadgeDirectPointsEnabled.HasValue)
        {
            await UpsertSetting("Gamification:BadgeDirectPointsEnabled", request.BadgeDirectPointsEnabled.Value.ToString().ToLowerInvariant(), "Apakah badge langsung menambahkan poin tanpa syarat login bulanan");
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Konfigurasi gamifikasi dan nilai tukar poin berhasil diperbarui!"
        });
    }

    [HttpGet("rewards")]
    public async Task<IActionResult> GetRewards()
    {
        var (pointRupiahVal, _, _, _, _, _, _, _, _, _, _, _) = await GetGamificationSettingsAsync();

        var rewards = await _context.RewardItems
            .Where(r => r.IsActive)
            .OrderBy(r => r.OrderIndex)
            .Select(r => new RewardItemDto(
                r.Id,
                r.Name,
                r.Description,
                r.PointCost,
                r.PointCost * pointRupiahVal,
                r.Stock,
                r.Category,
                r.Icon,
                r.Color,
                r.IsActive
            ))
            .ToListAsync();

        return Ok(new { success = true, data = rewards });
    }

    [HttpPost("rewards/claim")]
    public async Task<IActionResult> ClaimReward([FromBody] ClaimRewardRequest request)
    {
        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var isAdmin = _tenantService.IsAdmin || (User?.Identity?.IsAuthenticated == true && (User.IsInRole("Administrator") || User.IsInRole("Project Manager") || User.IsInRole("ProjectManager")));
        var (hasCreatedTask, consecutiveTaskDays) = await EvaluateTaskGamificationEligibilityAsync(_context, userId, isAdmin);

        if (!hasCreatedTask)
        {
            return BadRequest(new 
            { 
                success = false, 
                message = $"Anda harus buat minimal 1 tugas (task) dan mengisi task selama 2 hari berturut-turut (saat ini: {consecutiveTaskDays}/2 hari) terlebih dahulu sebelum dapat menukarkan hadiah." 
            });
        }

        var (pointRupiahVal, _, _, _, minClaim, maxClaim, _, _, enableClaims,
             requireMonthlyLoginForBadgeUnlock, monthlyBadgeUnlockDaysThreshold, badgeDirectPointsEnabled) = await GetGamificationSettingsAsync();
        if (!enableClaims)
        {
            return BadRequest(new { success = false, message = "Modul penukaran hadiah sedang dinonaktifkan sementara oleh Administrator." });
        }

        var reward = await _context.RewardItems.FirstOrDefaultAsync(r => r.Id == request.RewardItemId && r.IsActive);
        if (reward == null) return NotFound(new { success = false, message = "Hadiah tidak ditemukan atau tidak aktif." });

        if (reward.Stock <= 0) return BadRequest(new { success = false, message = "Stok hadiah ini sudah habis." });

        if (reward.PointCost < minClaim)
        {
            return BadRequest(new { success = false, message = $"Batas minimum penukaran adalah {minClaim} poin." });
        }

        if (maxClaim > 0 && reward.PointCost > maxClaim)
        {
            return BadRequest(new { success = false, message = $"Batas maksimum penukaran per transaksi adalah {maxClaim} poin." });
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        // Validasi Monthly Streak Milestone Reward (FSD 5.20.3)
        if (reward.IsMonthlyMilestoneReward)
        {
            var hasMilestone = await _context.DailyCheckIns
                .AnyAsync(c => c.UserId == userId && c.CheckInDate.Month == today.Month && c.CheckInDate.Year == today.Year && c.IsMonthlyMilestone);
            if (!hasMilestone)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Hadiah ini khusus untuk pengguna yang telah meraih Monthly Streak Milestone (Streak 30 Hari)."
                });
            }
        }

        // Calculate user current available points
        var checkInPts = await _context.DailyCheckIns
            .Where(c => c.UserId == userId && c.CheckInDate.Month == today.Month && c.CheckInDate.Year == today.Year)
            .SumAsync(c => c.PointsEarned);

        var daysCheckedInThisMonth = await _context.DailyCheckIns
            .CountAsync(c => c.UserId == userId && c.CheckInDate.Month == today.Month && c.CheckInDate.Year == today.Year);

        bool isMonthlyBadgeUnlocked = !requireMonthlyLoginForBadgeUnlock || badgeDirectPointsEnabled || (daysCheckedInThisMonth >= monthlyBadgeUnlockDaysThreshold);

        var rawBadgePts = await _context.UserBadges
            .Where(ub => ub.UserId == userId)
            .SumAsync(ub => ub.Badge.Points);

        var badgePts = isMonthlyBadgeUnlocked ? rawBadgePts : 0;

        var spentPts = await _context.RewardClaims
            .Where(rc => rc.UserId == userId && rc.Status != ClaimStatus.Rejected)
            .SumAsync(rc => rc.PointsSpent);

        int available = (checkInPts + badgePts) - spentPts;

        if (available < reward.PointCost)
        {
            return BadRequest(new
            {
                success = false,
                message = $"Saldo poin Anda ({available} Poin) tidak mencukupi untuk menukar hadiah ini ({reward.PointCost} Poin)."
            });
        }

        var claim = new RewardClaim
        {
            UserId = userId,
            RewardItemId = reward.Id,
            PointsSpent = reward.PointCost,
            PointValueSnapshot = pointRupiahVal,
            RupiahEquivalent = reward.PointCost * pointRupiahVal,
            Status = ClaimStatus.Pending,
            UserNotes = request.UserNotes?.Trim(),
            ClaimedAt = DateTimeOffset.UtcNow
        };

        reward.Stock -= 1;
        _context.RewardClaims.Add(claim);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Pengajuan klaim hadiah berhasil dikirim dan menunggu persetujuan Administrator.",
            data = claim
        });
    }

    [HttpGet("rewards/claims")]
    public async Task<IActionResult> GetMyClaims()
    {
        var userId = _tenantService.UserId;
        var claims = await _context.RewardClaims
            .Include(rc => rc.RewardItem)
            .Include(rc => rc.ProcessedByUser)
            .Where(rc => rc.UserId == userId)
            .OrderByDescending(rc => rc.ClaimedAt)
            .Select(rc => new RewardClaimDto(
                rc.Id,
                rc.UserId,
                _tenantService.UserId ?? "Me",
                rc.RewardItemId,
                rc.RewardItem.Name,
                rc.PointsSpent,
                rc.RupiahEquivalent,
                rc.Status,
                rc.UserNotes,
                rc.AdminNotes,
                rc.ClaimedAt,
                rc.ProcessedAt,
                rc.ProcessedByUser != null ? rc.ProcessedByUser.FullName : null
            ))
            .ToListAsync();

        return Ok(new { success = true, data = claims });
    }

    [HttpGet("admin/claims")]
    [Authorize]
    public async Task<IActionResult> GetAdminClaims()
    {
        if (!await IsUserAdminAsync())
        {
            return StatusCode(403, new { success = false, message = "Akses ditolak: Hanya Administrator yang diizinkan." });
        }

        var claims = await _context.RewardClaims
            .Include(rc => rc.User)
            .Include(rc => rc.RewardItem)
            .Include(rc => rc.ProcessedByUser)
            .OrderByDescending(rc => rc.ClaimedAt)
            .Select(rc => new RewardClaimDto(
                rc.Id,
                rc.UserId,
                rc.User.FullName,
                rc.RewardItemId,
                rc.RewardItem.Name,
                rc.PointsSpent,
                rc.RupiahEquivalent,
                rc.Status,
                rc.UserNotes,
                rc.AdminNotes,
                rc.ClaimedAt,
                rc.ProcessedAt,
                rc.ProcessedByUser != null ? rc.ProcessedByUser.FullName : null
            ))
            .ToListAsync();

        return Ok(new { success = true, data = claims });
    }

    [HttpPost("admin/claims/{id}/process")]
    [Authorize]
    public async Task<IActionResult> ProcessClaim(int id, [FromBody] ProcessRewardClaimRequest request)
    {
        if (!await IsUserAdminAsync())
        {
            return StatusCode(403, new { success = false, message = "Akses ditolak: Hanya Administrator yang diizinkan." });
        }

        var claim = await _context.RewardClaims
            .Include(rc => rc.RewardItem)
            .FirstOrDefaultAsync(rc => rc.Id == id);

        if (claim == null) return NotFound(new { success = false, message = "Klaim hadiah tidak ditemukan." });

        if (claim.Status != ClaimStatus.Pending)
        {
            return BadRequest(new { success = false, message = "Klaim ini sudah pernah diproses sebelumnya." });
        }

        claim.Status = request.IsApproved ? ClaimStatus.Approved : ClaimStatus.Rejected;
        claim.AdminNotes = request.AdminNotes?.Trim();
        claim.ProcessedAt = DateTimeOffset.UtcNow;
        claim.ProcessedByUserId = _tenantService.UserId;

        // If rejected, restore stock
        if (!request.IsApproved && claim.RewardItem != null)
        {
            claim.RewardItem.Stock += 1;
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = request.IsApproved ? "Klaim hadiah telah disetujui." : "Klaim hadiah telah ditolak dan poin dikembalikan.",
            status = claim.Status
        });
    }

    [HttpGet("admin/rewards")]
    [Authorize]
    public async Task<IActionResult> GetAdminRewards()
    {
        if (!await IsUserAdminAsync())
        {
            return StatusCode(403, new { success = false, message = "Akses ditolak: Hanya Administrator yang diizinkan." });
        }

        var rewards = await _context.RewardItems
            .OrderBy(r => r.OrderIndex)
            .Select(r => new RewardItemDto(
                r.Id,
                r.Name,
                r.Description,
                r.PointCost,
                r.PointCost * 100.00m,
                r.Stock,
                r.Category,
                r.Icon,
                r.Color,
                r.IsActive
            ))
            .ToListAsync();

        return Ok(new { success = true, data = rewards });
    }

    [HttpPost("admin/rewards")]
    [Authorize]
    public async Task<IActionResult> CreateReward([FromBody] CreateOrUpdateRewardItemRequest request)
    {
        if (!await IsUserAdminAsync())
        {
            return StatusCode(403, new { success = false, message = "Akses ditolak: Hanya Administrator yang diizinkan." });
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { success = false, message = "Nama hadiah wajib diisi." });
        }

        if (request.PointCost <= 0)
        {
            return BadRequest(new { success = false, message = "Biaya poin harus lebih dari 0." });
        }

        var reward = new RewardItem
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            PointCost = request.PointCost,
            Stock = Math.Max(0, request.Stock),
            Category = string.IsNullOrWhiteSpace(request.Category) ? "Voucher" : request.Category.Trim(),
            Icon = string.IsNullOrWhiteSpace(request.Icon) ? "gift" : request.Icon.Trim(),
            Color = string.IsNullOrWhiteSpace(request.Color) ? "indigo" : request.Color.Trim(),
            IsActive = request.IsActive,
            IsMonthlyMilestoneReward = request.IsMonthlyMilestoneReward,
            OrderIndex = request.OrderIndex,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _context.RewardItems.Add(reward);
        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Hadiah baru berhasil ditambahkan ke katalog.", data = reward });
    }

    [HttpPut("admin/rewards/{id}")]
    [Authorize]
    public async Task<IActionResult> UpdateReward(int id, [FromBody] CreateOrUpdateRewardItemRequest request)
    {
        if (!await IsUserAdminAsync())
        {
            return StatusCode(403, new { success = false, message = "Akses ditolak: Hanya Administrator yang diizinkan." });
        }

        var reward = await _context.RewardItems.FirstOrDefaultAsync(r => r.Id == id);
        if (reward == null) return NotFound(new { success = false, message = "Item hadiah tidak ditemukan." });

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { success = false, message = "Nama hadiah wajib diisi." });
        }

        if (request.PointCost <= 0)
        {
            return BadRequest(new { success = false, message = "Biaya poin harus lebih dari 0." });
        }

        reward.Name = request.Name.Trim();
        reward.Description = request.Description?.Trim();
        reward.PointCost = request.PointCost;
        reward.Stock = Math.Max(0, request.Stock);
        reward.Category = string.IsNullOrWhiteSpace(request.Category) ? reward.Category : request.Category.Trim();
        reward.Icon = string.IsNullOrWhiteSpace(request.Icon) ? reward.Icon : request.Icon.Trim();
        reward.Color = string.IsNullOrWhiteSpace(request.Color) ? reward.Color : request.Color.Trim();
        reward.IsActive = request.IsActive;
        reward.IsMonthlyMilestoneReward = request.IsMonthlyMilestoneReward;
        reward.OrderIndex = request.OrderIndex;

        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Katalog hadiah berhasil diperbarui.", data = reward });
    }

    [HttpDelete("admin/rewards/{id}")]
    [Authorize]
    public async Task<IActionResult> DeleteReward(int id, [FromQuery] bool force = false)
    {
        if (!await IsUserAdminAsync())
        {
            return StatusCode(403, new { success = false, message = "Akses ditolak: Hanya Administrator yang diizinkan." });
        }

        var reward = await _context.RewardItems.FirstOrDefaultAsync(r => r.Id == id);
        if (reward == null) return NotFound(new { success = false, message = "Item hadiah tidak ditemukan." });

        var relatedClaims = await _context.RewardClaims.Where(rc => rc.RewardItemId == id).ToListAsync();
        bool hasClaims = relatedClaims.Count > 0;

        if (hasClaims && !force && reward.IsActive)
        {
            // Soft delete / deactivate if force is not requested and it is currently active
            reward.IsActive = false;
            await _context.SaveChangesAsync();
            return Ok(new { success = true, message = "Hadiah dinonaktifkan dari katalog karena memiliki riwayat penukaran." });
        }

        if (hasClaims)
        {
            _context.RewardClaims.RemoveRange(relatedClaims);
        }

        _context.RewardItems.Remove(reward);
        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = $"Hadiah '{reward.Name}' berhasil dihapus dari katalog." });
    }

    [HttpGet("admin/badges/awards")]
    [Authorize(Roles = "Administrator,SuperAdmin")]
    public async Task<IActionResult> GetAdminBadgeAwards()
    {
        var awards = await _context.UserBadges
            .Include(ub => ub.User)
            .Include(ub => ub.Badge)
            .OrderByDescending(ub => ub.UnlockedAt)
            .Select(ub => new UserBadgeItemDto(
                ub.Id,
                ub.UserId,
                ub.User.FullName,
                ub.BadgeId,
                ub.Badge.Name,
                ub.Badge.Code,
                ub.Badge.Icon,
                ub.Badge.Color,
                ub.Badge.Points,
                ub.Badge.Rarity,
                ub.UnlockedAt,
                ub.AwardedBy
            ))
            .ToListAsync();

        return Ok(new { success = true, data = awards });
    }

    [HttpPost("admin/badges/award")]
    [HttpPost("award")]
    [Authorize(Roles = "Administrator,SuperAdmin")]
    public async Task<IActionResult> AwardBadge([FromBody] AwardBadgeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            return BadRequest(new { success = false, message = "Pengguna penerima lencana wajib dipilih." });
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == request.UserId);
        if (user == null) return NotFound(new { success = false, message = "Pengguna tidak ditemukan." });

        var badge = await _context.MasterBadges.FirstOrDefaultAsync(b => b.Id == request.BadgeId);
        if (badge == null) return NotFound(new { success = false, message = "Master badge tidak ditemukan." });

        var existing = await _context.UserBadges.FirstOrDefaultAsync(ub => ub.UserId == request.UserId && ub.BadgeId == request.BadgeId);
        if (existing != null)
        {
            return BadRequest(new { success = false, message = $"Pengguna '{user.FullName}' sudah memiliki lencana '{badge.Name}'." });
        }

        var userBadge = new UserBadge
        {
            UserId = request.UserId,
            BadgeId = request.BadgeId,
            UnlockedAt = DateTimeOffset.UtcNow,
            AwardedBy = _tenantService.UserId ?? "Administrator"
        };

        _context.UserBadges.Add(userBadge);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Lencana '{badge.Name}' (+{badge.Points} Poin) berhasil dianugerahkan kepada '{user.FullName}'."
        });
    }

    [HttpDelete("admin/badges/{badgeId}/user/{userId}")]
    [Authorize]
    public async Task<IActionResult> RevokeBadge(int badgeId, string userId)
    {
        if (!await IsUserAdminAsync())
        {
            return StatusCode(403, new { success = false, message = "Akses ditolak: Hanya Administrator yang diizinkan." });
        }

        var userBadge = await _context.UserBadges
            .Include(ub => ub.Badge)
            .Include(ub => ub.User)
            .FirstOrDefaultAsync(ub => ub.BadgeId == badgeId && ub.UserId == userId);

        if (userBadge == null)
        {
            return NotFound(new { success = false, message = "Rekod perolehan lencana tidak ditemukan." });
        }

        _context.UserBadges.Remove(userBadge);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Lencana '{userBadge.Badge.Name}' berhasil ditarik dari pengguna '{userBadge.User.FullName}'."
        });
    }

    [HttpGet("admin/badges")]
    [Authorize]
    public async Task<IActionResult> GetAdminBadges()
    {
        if (!await IsUserAdminAsync())
        {
            return StatusCode(403, new { success = false, message = "Akses ditolak: Hanya Administrator yang diizinkan." });
        }

        var badges = await _context.MasterBadges
            .OrderBy(b => b.OrderIndex)
            .ThenBy(b => b.Id)
            .Select(b => new MasterBadgeDto(
                b.Id,
                b.Code,
                b.Name,
                b.Description,
                b.Category,
                b.Icon,
                b.Color,
                b.Points,
                b.Rarity,
                b.TriggerType,
                b.TriggerThreshold,
                b.IsActive,
                b.OrderIndex,
                b.CreatedAt
            ))
            .ToListAsync();

        return Ok(new { success = true, data = badges });
    }

    [HttpPost("admin/badges")]
    [Authorize]
    public async Task<IActionResult> CreateBadge([FromBody] CreateOrUpdateMasterBadgeRequest request)
    {
        if (!await IsUserAdminAsync())
        {
            return StatusCode(403, new { success = false, message = "Akses ditolak: Hanya Administrator yang diizinkan." });
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { success = false, message = "Nama lencana (badge) wajib diisi." });
        }

        if (request.Points < 10 || request.Points > 100)
        {
            return BadRequest(new { success = false, message = "Nilai poin lencana (badge) harus berada pada kisaran 10 hingga 100 poin." });
        }

        var code = string.IsNullOrWhiteSpace(request.Code)
            ? request.Name.Trim().ToLowerInvariant().Replace(" ", "-")
            : request.Code.Trim();

        var codeExists = await _context.MasterBadges.AnyAsync(b => b.Code.ToLower() == code.ToLower());
        if (codeExists)
        {
            return BadRequest(new { success = false, message = $"Kode lencana '{code}' sudah digunakan oleh badge lain." });
        }

        var badge = new MasterBadge
        {
            Code = code,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            Category = string.IsNullOrWhiteSpace(request.Category) ? "General" : request.Category.Trim(),
            Icon = string.IsNullOrWhiteSpace(request.Icon) ? "award" : request.Icon.Trim(),
            Color = string.IsNullOrWhiteSpace(request.Color) ? "#6366F1" : request.Color.Trim(),
            Points = Math.Clamp(request.Points, 10, 100),
            Rarity = request.Rarity,
            TriggerType = request.TriggerType,
            TriggerThreshold = Math.Max(1, request.TriggerThreshold),
            IsActive = request.IsActive,
            OrderIndex = request.OrderIndex,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _context.MasterBadges.Add(badge);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Lencana '{badge.Name}' berhasil ditambahkan ke master badges.",
            data = new MasterBadgeDto(
                badge.Id,
                badge.Code,
                badge.Name,
                badge.Description,
                badge.Category,
                badge.Icon,
                badge.Color,
                badge.Points,
                badge.Rarity,
                badge.TriggerType,
                badge.TriggerThreshold,
                badge.IsActive,
                badge.OrderIndex,
                badge.CreatedAt
            )
        });
    }

    [HttpPut("admin/badges/{id}")]
    [Authorize]
    public async Task<IActionResult> UpdateBadge(int id, [FromBody] CreateOrUpdateMasterBadgeRequest request)
    {
        if (!await IsUserAdminAsync())
        {
            return StatusCode(403, new { success = false, message = "Akses ditolak: Hanya Administrator yang diizinkan." });
        }

        var badge = await _context.MasterBadges.FirstOrDefaultAsync(b => b.Id == id);
        if (badge == null)
        {
            return NotFound(new { success = false, message = "Lencana tidak ditemukan." });
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { success = false, message = "Nama lencana (badge) wajib diisi." });
        }

        if (request.Points < 10 || request.Points > 100)
        {
            return BadRequest(new { success = false, message = "Nilai poin lencana (badge) harus berada pada kisaran 10 hingga 100 poin." });
        }

        var code = string.IsNullOrWhiteSpace(request.Code)
            ? badge.Code
            : request.Code.Trim();

        var codeExists = await _context.MasterBadges.AnyAsync(b => b.Id != id && b.Code.ToLower() == code.ToLower());
        if (codeExists)
        {
            return BadRequest(new { success = false, message = $"Kode lencana '{code}' sudah digunakan oleh badge lain." });
        }

        badge.Code = code;
        badge.Name = request.Name.Trim();
        badge.Description = request.Description?.Trim();
        badge.Category = string.IsNullOrWhiteSpace(request.Category) ? "General" : request.Category.Trim();
        badge.Icon = string.IsNullOrWhiteSpace(request.Icon) ? "award" : request.Icon.Trim();
        badge.Color = string.IsNullOrWhiteSpace(request.Color) ? "#6366F1" : request.Color.Trim();
        badge.Points = Math.Clamp(request.Points, 10, 100);
        badge.Rarity = request.Rarity;
        badge.TriggerType = request.TriggerType;
        badge.TriggerThreshold = Math.Max(1, request.TriggerThreshold);
        badge.IsActive = request.IsActive;
        badge.OrderIndex = request.OrderIndex;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Lencana '{badge.Name}' berhasil diperbarui.",
            data = new MasterBadgeDto(
                badge.Id,
                badge.Code,
                badge.Name,
                badge.Description,
                badge.Category,
                badge.Icon,
                badge.Color,
                badge.Points,
                badge.Rarity,
                badge.TriggerType,
                badge.TriggerThreshold,
                badge.IsActive,
                badge.OrderIndex,
                badge.CreatedAt
            )
        });
    }

    [HttpDelete("admin/badges/{id}")]
    [Authorize]
    public async Task<IActionResult> DeleteBadge(int id)
    {
        if (!await IsUserAdminAsync())
        {
            return StatusCode(403, new { success = false, message = "Akses ditolak: Hanya Administrator yang diizinkan." });
        }

        var badge = await _context.MasterBadges.FirstOrDefaultAsync(b => b.Id == id);
        if (badge == null)
        {
            return NotFound(new { success = false, message = "Lencana tidak ditemukan." });
        }

        var userBadges = await _context.UserBadges.Where(ub => ub.BadgeId == id).ToListAsync();
        if (userBadges.Any())
        {
            _context.UserBadges.RemoveRange(userBadges);
        }

        _context.MasterBadges.Remove(badge);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Lencana '{badge.Name}' berhasil dihapus."
        });
    }

    [HttpPatch("admin/badges/{id}/toggle-active")]
    [Authorize]
    public async Task<IActionResult> ToggleBadgeActive(int id)
    {
        if (!await IsUserAdminAsync())
        {
            return StatusCode(403, new { success = false, message = "Akses ditolak: Hanya Administrator yang diizinkan." });
        }

        var badge = await _context.MasterBadges.FirstOrDefaultAsync(b => b.Id == id);
        if (badge == null)
        {
            return NotFound(new { success = false, message = "Lencana tidak ditemukan." });
        }

        badge.IsActive = !badge.IsActive;
        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Status lencana '{badge.Name}' kini {(badge.IsActive ? "Aktif" : "Nonaktif")}.",
            isActive = badge.IsActive
        });
    }

    [HttpPost("admin/reset-points")]
    [Authorize]
    public async Task<IActionResult> ResetGamificationPoints([FromBody] ResetGamificationPointsRequest? request)
    {
        var isAuthorized = await IsUserProjectManagerOrAdminAsync();
        if (!isAuthorized)
        {
            return StatusCode(403, new { success = false, message = "Akses ditolak: Hanya Administrator dan Project Manager yang diizinkan mereset gamifikasi." });
        }

        var req = request ?? new ResetGamificationPointsRequest();
        var isSuperAdmin = _tenantService.IsSuperAdmin;
        var callerCompanyId = _tenantService.CompanyId;
        if (!callerCompanyId.HasValue && !string.IsNullOrEmpty(_tenantService.UserId))
        {
            var callerUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == _tenantService.UserId);
            callerCompanyId = callerUser?.CompanyId;
        }

        // Project Manager WAJIB terhubung ke perusahaan
        if (!isSuperAdmin && !callerCompanyId.HasValue)
        {
            return StatusCode(403, new { success = false, message = "Akses ditolak: Akun Anda tidak terasosiasi dengan perusahaan manapun." });
        }

        var isAllUsers = string.IsNullOrWhiteSpace(req.UserId) || req.UserId.Equals("all", StringComparison.OrdinalIgnoreCase);

        List<string> targetUserIds;
        string targetDescription;

        if (isAllUsers)
        {
            var usersQuery = _context.Users.AsQueryable();
            if (!isSuperAdmin && callerCompanyId.HasValue)
            {
                // Isolasi multi-tenant: PM dan Corporate Admin hanya dapat mereset tim sesama perusahaannya
                usersQuery = usersQuery.Where(u => u.CompanyId == callerCompanyId.Value);
            }
            targetUserIds = await usersQuery.Select(u => u.Id).ToListAsync();
            targetDescription = $"seluruh pengguna ({targetUserIds.Count} akun)";
        }
        else
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == req.UserId);
            if (user == null)
            {
                return NotFound(new { success = false, message = "Pengguna tidak ditemukan." });
            }

            // Isolasi multi-tenant: Pastikan target user berada di perusahaan yang sama jika bukan SuperAdmin
            if (!isSuperAdmin && callerCompanyId.HasValue && user.CompanyId != callerCompanyId.Value)
            {
                return StatusCode(403, new { success = false, message = "Akses ditolak: Anda hanya dapat mereset gamifikasi untuk anggota tim di perusahaan Anda sendiri." });
            }

            targetUserIds = new List<string> { user.Id };
            targetDescription = $"pengguna '{user.FullName}'";
        }

        int checkInsDeleted = 0;
        int badgesDeleted = 0;
        int claimsDeleted = 0;

        if (req.ResetCheckIns && targetUserIds.Count > 0)
        {
            var checkIns = await _context.DailyCheckIns
                .Where(c => targetUserIds.Contains(c.UserId))
                .ToListAsync();
            checkInsDeleted = checkIns.Count;
            if (checkInsDeleted > 0)
            {
                _context.DailyCheckIns.RemoveRange(checkIns);
            }
        }

        if (req.ResetBadges && targetUserIds.Count > 0)
        {
            var userBadges = await _context.UserBadges
                .Where(b => targetUserIds.Contains(b.UserId))
                .ToListAsync();
            badgesDeleted = userBadges.Count;
            if (badgesDeleted > 0)
            {
                _context.UserBadges.RemoveRange(userBadges);
            }

            var snapshots = await _context.UserBadgeSnapshots
                .Where(s => targetUserIds.Contains(s.UserId))
                .ToListAsync();
            if (snapshots.Count > 0)
            {
                _context.UserBadgeSnapshots.RemoveRange(snapshots);
            }
        }

        if (req.ResetClaims && targetUserIds.Count > 0)
        {
            var claims = await _context.RewardClaims
                .Where(c => targetUserIds.Contains(c.UserId))
                .ToListAsync();
            claimsDeleted = claims.Count;
            if (claimsDeleted > 0)
            {
                _context.RewardClaims.RemoveRange(claims);
            }
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Berhasil mereset poin dan progres gamifikasi untuk {targetDescription}.",
            details = new
            {
                target = targetDescription,
                isAllUsers,
                userId = req.UserId,
                deletedCheckIns = checkInsDeleted,
                deletedBadges = badgesDeleted,
                deletedClaims = claimsDeleted
            }
        });
    }

    private async Task<bool> IsUserProjectManagerOrAdminAsync()
    {
        if (_tenantService.IsAdmin || _tenantService.IsProjectManager) return true;
        var user = User;
        if (user?.Identity?.IsAuthenticated != true) return false;
        if (user.IsInRole("Administrator") || user.IsInRole("SuperAdmin") || user.IsInRole("Project Manager") || user.IsInRole("ProjectManager")) return true;
        var sub = _tenantService.UserId;
        if (string.IsNullOrEmpty(sub)) return false;
        var dbUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == sub);
        if (dbUser != null)
        {
            if (dbUser.JobTitle != null && (dbUser.JobTitle.Contains("Project Manager", StringComparison.OrdinalIgnoreCase) ||
                                           dbUser.JobTitle.Equals("PM", StringComparison.OrdinalIgnoreCase) ||
                                           dbUser.JobTitle.Contains("Admin", StringComparison.OrdinalIgnoreCase)))
                return true;

            var isPmRole = await _context.UserRoles.AnyAsync(ur => ur.UserId == dbUser.Id &&
                (ur.RoleId == "r-pm" || ur.RoleId == "r-admin" || _context.Roles.Any(r => r.Id == ur.RoleId && (r.Name == "Project Manager" || r.Name == "Administrator"))));
            if (isPmRole) return true;
        }
        return false;
    }

    private async Task<bool> IsUserAdminAsync()
    {
        if (_tenantService.IsAdmin || _tenantService.IsSuperAdmin) return true;
        if (User?.Identity?.IsAuthenticated == true &&
            (User.IsInRole("Administrator") || User.IsInRole("SuperAdmin") || User.IsInRole("Admin")))
        {
            return true;
        }
        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return false;
        var user = await _context.Users.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return false;
        if (user.Id == "usr-superadmin" ||
            (user.Email?.Contains("admin", StringComparison.OrdinalIgnoreCase) ?? false) ||
            (user.JobTitle?.Contains("admin", StringComparison.OrdinalIgnoreCase) ?? false) ||
            (user.JobTitle?.Contains("architect", StringComparison.OrdinalIgnoreCase) ?? false))
        {
            return true;
        }
        return await _context.UserRoles.AnyAsync(ur => ur.UserId == userId &&
            (ur.RoleId == "1" || ur.RoleId == "admin" || ur.RoleId == "r-admin" || ur.RoleId == "role-admin" ||
             _context.Roles.Any(r => r.Id == ur.RoleId && (r.Name == "Administrator" || r.Name == "Admin" || r.Name == "SuperAdmin"))));
    }
}
