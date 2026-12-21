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
[Route("api/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _tenantService;

    public DashboardController(AppDbContext context, ICurrentTenantService tenantService)
    {
        _context = context;
        _tenantService = tenantService;
    }

    private int? ResolveTargetCompanyId(int? requestCompanyId, bool isAdmin, string currentUserId)
    {
        // Only SuperAdmin can view arbitrary companies:
        if (_tenantService.IsSuperAdmin)
        {
            if (requestCompanyId.HasValue && requestCompanyId.Value > 0)
            {
                return requestCompanyId.Value;
            }
            if (_tenantService.CompanyId.HasValue && _context.Tasks.Any(t => t.CompanyId == _tenantService.CompanyId.Value))
            {
                return _tenantService.CompanyId.Value;
            }
            var primaryCompanyId = _context.Tasks
                .Where(t => t.CompanyId.HasValue)
                .Select(t => t.CompanyId!.Value)
                .FirstOrDefault();
            return primaryCompanyId > 0 ? primaryCompanyId : _tenantService.CompanyId;
        }

        // For non-superadmin (including corporate admins): strictly their own corporation!
        return _tenantService.CompanyId;
    }

    private async Task<HashSet<string>> GetImportedUserIdsAsync()
    {
        // 1. Pengguna yang memiliki penugasan tugas hasil import Excel
        var userIdsWithImportedTasks = await _context.Tasks
            .AsNoTracking()
            .Where(t => !string.IsNullOrEmpty(t.AssignedToUserId) &&
                        t.Tags != null &&
                        (t.Tags.Contains("code:") || t.Tags.Contains("import") || t.Tags.Contains("excel") || t.Tags.Contains("TK-")))
            .Select(t => t.AssignedToUserId!)
            .Distinct()
            .ToListAsync();

        // 2. Pengguna yang dibuat atau ditandai dari proses import Excel
        var importedUsersFromDb = await _context.Users
            .AsNoTracking()
            .Where(u => u.PhoneNumber == "IMPORTED_EXCEL" ||
                        u.RejectionReason == "FROM_EXCEL_IMPORT" ||
                        (u.Id.StartsWith("usr-") && u.Id != "usr-superadmin" && u.Id.Length <= 14))
            .Select(u => u.Id)
            .ToListAsync();

        var set = new HashSet<string>(userIdsWithImportedTasks, StringComparer.OrdinalIgnoreCase);
        foreach (var id in importedUsersFromDb)
        {
            set.Add(id);
        }
        return set;
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats([FromQuery] int? companyId = null)
    {
        var currentUserId = _tenantService.UserId ?? string.Empty;
        var isAdmin = _tenantService.IsAdmin || (User?.Identity?.IsAuthenticated == true && (User?.IsInRole("Administrator") ?? false));
        var now = DateTimeOffset.UtcNow;
        var targetCompanyId = ResolveTargetCompanyId(companyId, isAdmin, currentUserId);

        // Scoping: User only counts their assigned tasks unless Administrator
        var tasksQuery = _context.Tasks.AsNoTracking().AsQueryable();
        if (targetCompanyId.HasValue)
        {
            tasksQuery = tasksQuery.Where(t => t.CompanyId == targetCompanyId.Value);
        }
        if (!isAdmin && !string.IsNullOrEmpty(currentUserId))
        {
            tasksQuery = tasksQuery.Where(t => t.AssignedToUserId == currentUserId);
        }

        var totalTasks = await tasksQuery.CountAsync();
        var inProgressTasks = await tasksQuery.CountAsync(t => t.Status == Domain.Enums.TaskStatus.InProgress);
        var doneTasks = await tasksQuery.CountAsync(t => t.Status == Domain.Enums.TaskStatus.Done);
        var todoTasks = await tasksQuery.CountAsync(t => t.Status == Domain.Enums.TaskStatus.Todo);
        var overdueTasks = await tasksQuery.CountAsync(t => t.DueDate.HasValue && t.DueDate.Value < now && t.Status != Domain.Enums.TaskStatus.Done);

        var completionRate = totalTasks > 0 ? (int)Math.Round((double)doneTasks / totalTasks * 100) : 0;

        // Work sessions today for current user or team
        var todayStart = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, TimeSpan.Zero);
        var todayEnd = todayStart.AddDays(1);

        var todaySessionsQuery = _context.Sessions
            .AsNoTracking()
            .Where(s => s.StartTime >= todayStart && s.StartTime < todayEnd);

        if (!isAdmin && !string.IsNullOrEmpty(currentUserId))
        {
            todaySessionsQuery = todaySessionsQuery.Where(s => s.UserId == currentUserId);
        }
        else if (targetCompanyId.HasValue)
        {
            todaySessionsQuery = todaySessionsQuery.Where(s => s.User.CompanyId == targetCompanyId.Value || s.Task.CompanyId == targetCompanyId.Value);
        }

        var todaySessions = await todaySessionsQuery.ToListAsync();

        long todayWorkSeconds = todaySessions.Sum(s =>
        {
            if (s.EndTime.HasValue) return s.Duration;
            return Math.Max(0, (long)(now - s.StartTime).TotalSeconds);
        });
        double todayWorkHours = Math.Round((double)todayWorkSeconds / 3600.0, 1);

        // Projects & Members count
        var projectsQuery = _context.Projects.AsNoTracking().AsQueryable();
        if (targetCompanyId.HasValue)
        {
            projectsQuery = projectsQuery.Where(p => p.CompanyId == targetCompanyId.Value || p.Tasks.Any(t => t.CompanyId == targetCompanyId.Value));
        }
        var totalProjects = await projectsQuery.CountAsync();
        var activeProjects = await projectsQuery.CountAsync(p => p.Status == ProjectStatus.Active);

        var membersQuery = _context.Users.AsNoTracking().Where(u => u.IsApproved);
        if (targetCompanyId.HasValue)
        {
            membersQuery = membersQuery.Where(u => u.CompanyId == targetCompanyId.Value);
        }
        var totalMembers = await membersQuery.CountAsync();

        // Gamification status
        var todayDateOnly = DateOnly.FromDateTime(now.UtcDateTime);
        var (hasCreatedTask, consecutiveTaskDays) = await GamificationController.EvaluateTaskGamificationEligibilityAsync(_context, currentUserId, isAdmin);

        var todayCheckIn = await _context.DailyCheckIns
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.UserId == currentUserId && c.CheckInDate == todayDateOnly);

        var userCheckIns = await _context.DailyCheckIns
            .AsNoTracking()
            .Where(c => c.UserId == currentUserId && c.CheckInDate.Month == now.Month && c.CheckInDate.Year == now.Year)
            .ToListAsync();

        int monthlyPoints = userCheckIns.Sum(c => c.PointsEarned);
        int daysCheckedIn = userCheckIns.Count;
        int milestoneBonus = (daysCheckedIn >= 15 ? 100 : 0) + (daysCheckedIn >= 30 ? 200 : 0);

        var userBadges = await _context.UserBadges
            .Include(ub => ub.Badge)
            .Where(ub => ub.UserId == currentUserId)
            .ToListAsync();
        int badgePoints = userBadges.Sum(ub => ub.Badge.Points);

        var pointsSpent = await _context.RewardClaims
            .Where(rc => rc.UserId == currentUserId && rc.Status != ClaimStatus.Rejected)
            .SumAsync(rc => (int?)rc.PointsSpent) ?? 0;

        int totalCurrentPoints = Math.Max(0, (monthlyPoints + milestoneBonus + badgePoints) - pointsSpent);

        // Calculate streak
        int currentStreakDays = 0;
        var lastCheckIn = await _context.DailyCheckIns
            .AsNoTracking()
            .Where(c => c.UserId == currentUserId)
            .OrderByDescending(c => c.CheckInDate)
            .FirstOrDefaultAsync();

        if (lastCheckIn != null)
        {
            var dayDiff = todayDateOnly.DayNumber - lastCheckIn.CheckInDate.DayNumber;
            currentStreakDays = (dayDiff <= 2) ? lastCheckIn.StreakDay : 0;
        }

        if (!hasCreatedTask)
        {
            totalCurrentPoints = 0;
            currentStreakDays = 0;
        }

        // Attendance status today
        var attendanceToday = await _context.Attendances
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.UserId == currentUserId && a.Date == todayDateOnly);

        // Operational integrity checks: Tasks without projects & Empty projects
        var tasksWithoutProjectQuery = _context.Tasks.AsNoTracking().Where(t => t.ProjectId == null);
        if (targetCompanyId.HasValue)
        {
            tasksWithoutProjectQuery = tasksWithoutProjectQuery.Where(t => t.CompanyId == targetCompanyId.Value);
        }
        if (!isAdmin && !string.IsNullOrEmpty(currentUserId))
        {
            tasksWithoutProjectQuery = tasksWithoutProjectQuery.Where(t => t.AssignedToUserId == currentUserId);
        }
        var tasksWithoutProjectCount = await tasksWithoutProjectQuery.CountAsync();
        var tasksWithoutProjectSample = await tasksWithoutProjectQuery
            .OrderByDescending(t => t.CreatedAt)
            .Take(5)
            .Select(t => new { t.Id, t.Title, Status = (int)t.Status })
            .ToListAsync();

        var projectsWithTaskQuery = _context.Projects.AsNoTracking().AsQueryable();
        if (targetCompanyId.HasValue)
        {
            projectsWithTaskQuery = projectsWithTaskQuery.Where(p => p.CompanyId == targetCompanyId.Value || p.Tasks.Any(t => t.CompanyId == targetCompanyId.Value));
        }
        var projectsWithTaskCount = await projectsWithTaskQuery
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Status,
                TaskCount = p.Tasks.Count(t => !targetCompanyId.HasValue || t.CompanyId == targetCompanyId.Value)
            })
            .ToListAsync();

        var emptyProjects = projectsWithTaskCount.Where(p => p.TaskCount == 0).ToList();
        var emptyProjectsCount = emptyProjects.Count;
        var emptyProjectsSample = emptyProjects.Take(5).Select(p => new { p.Id, p.Name }).ToList();

        var duplicateSummary = await GetDuplicateTasksSummaryAsync(targetCompanyId, isAdmin, currentUserId);

        return Ok(new
        {
            success = true,
            data = new
            {
                tasks = new
                {
                    total = totalTasks,
                    inProgress = inProgressTasks,
                    done = doneTasks,
                    todo = todoTasks,
                    overdue = overdueTasks,
                    completionRate
                },
                workHours = new
                {
                    todaySeconds = todayWorkSeconds,
                    todayHours = todayWorkHours,
                },
                projects = new
                {
                    total = totalProjects,
                    active = activeProjects
                },
                members = new
                {
                    total = totalMembers
                },
                gamification = new
                {
                    totalCurrentPoints = hasCreatedTask ? totalCurrentPoints : 0,
                    currentStreakDays = hasCreatedTask ? currentStreakDays : 0,
                    hasCheckedInToday = hasCreatedTask && todayCheckIn != null,
                    hasCreatedTask,
                    consecutiveTaskDays,
                    requiredConsecutiveTaskDays = 2
                },
                attendance = new
                {
                    hasClockedIn = attendanceToday?.ClockIn != null,
                    hasClockedOut = attendanceToday?.ClockOut != null,
                    clockInTime = attendanceToday?.ClockIn,
                    clockOutTime = attendanceToday?.ClockOut,
                    totalHours = attendanceToday?.TotalHours ?? 0.0
                },
                integrity = new
                {
                    tasksWithoutProjectCount,
                    tasksWithoutProjectSample,
                    emptyProjectsCount,
                    emptyProjectsSample,
                    duplicateTasksCount = duplicateSummary.TotalRedundantTasks,
                    duplicateGroupsCount = duplicateSummary.TotalDuplicateGroups,
                    duplicateTasksSample = duplicateSummary.Groups.Take(5).ToList()
                }
            }
        });
    }

    private async Task<bool> IsProjectManagerAsync(string currentUserId)
    {
        if (_tenantService.IsProjectManager) return true;
        if (User?.Identity?.IsAuthenticated == true &&
            (User.IsInRole("Project Manager") || User.IsInRole("ProjectManager") || User.IsInRole("PM")))
        {
            return true;
        }
        if (string.IsNullOrWhiteSpace(currentUserId)) return false;

        var hasPmRole = await _context.UserRoles
            .AsNoTracking()
            .AnyAsync(ur => ur.UserId == currentUserId &&
                (ur.RoleId == "r-pm" ||
                 _context.Roles.Any(r => r.Id == ur.RoleId &&
                     (r.Name == "Project Manager" || r.Name == "ProjectManager" || r.Name == "PM"))));
        if (hasPmRole) return true;

        var user = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == currentUserId)
            .Select(u => new { u.JobTitle })
            .FirstOrDefaultAsync();
        if (user != null && !string.IsNullOrWhiteSpace(user.JobTitle) &&
            (user.JobTitle.Contains("Project Manager", StringComparison.OrdinalIgnoreCase) ||
             user.JobTitle.Equals("PM", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return await _context.Projects
            .AsNoTracking()
            .AnyAsync(p => p.ProjectManagerId == currentUserId);
    }

    [HttpGet("productivity")]
    public async Task<IActionResult> GetProductivityChart([FromQuery] int days = 7, [FromQuery] int? companyId = null)
    {
        var currentUserId = _tenantService.UserId ?? string.Empty;
        var isAdmin = _tenantService.IsAdmin || (User?.Identity?.IsAuthenticated == true && User.IsInRole("Administrator"));
        var isProjectManager = !isAdmin && await IsProjectManagerAsync(currentUserId);
        var canViewTeam = isAdmin || isProjectManager;
        var now = DateTimeOffset.UtcNow;
        var startDate = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, TimeSpan.Zero).AddDays(-(days - 1));
        var targetCompanyId = ResolveTargetCompanyId(companyId, isAdmin, currentUserId);

        // Fetch sessions in range with Task and User
        var sessionsQuery = _context.Sessions
            .Include(s => s.Task)
            .Include(s => s.User)
            .AsNoTracking()
            .Where(s => s.StartTime >= startDate);

        var adminUserIds = await _context.UserRoles
            .AsNoTracking()
            .Where(ur => ur.RoleId == "r-admin" || _context.Roles.Any(r => r.Id == ur.RoleId && (r.Name == "Administrator" || r.Name == "Admin" || r.Name == "SuperAdmin")))
            .Select(ur => ur.UserId)
            .ToListAsync();

        var adminDirectUsers = await _context.Users
            .AsNoTracking()
            .Where(u => (u.UserName != null && (u.UserName.ToLower() == "admin" || u.UserName.ToLower() == "administrator")) ||
                        (u.Email != null && u.Email.ToLower().Contains("admin@")) ||
                        (u.JobTitle != null && u.JobTitle.ToLower().Contains("administrator")))
            .Select(u => u.Id)
            .ToListAsync();
        adminUserIds.AddRange(adminDirectUsers);

        var importedUserIds = await GetImportedUserIdsAsync();
        // Administrator murni (bukan dari hasil import Excel) tidak diikutsertakan dalam chart
        var excludedAdminIds = adminUserIds.Where(id => !importedUserIds.Contains(id)).Distinct().ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Kumpulkan member perusahaan & proyek untuk Project Manager / Admin agar seluruh member tim ikut tampil
        HashSet<string>? allowedTeamMemberIds = null;
        var companyMembers = new List<AppUser>();
        if (canViewTeam)
        {
            var membersQ = _context.Users.AsNoTracking().Where(u => u.IsApproved);
            if (targetCompanyId.HasValue)
            {
                membersQ = membersQ.Where(u => u.CompanyId == targetCompanyId.Value);
            }
            companyMembers = (await membersQ.ToListAsync())
                .Where(u => !excludedAdminIds.Contains(u.Id))
                .ToList();

            // Jika Project Manager juga mengelola proyek dengan anggota lintas tugas, pastikan semuanya tercakup
            if (isProjectManager && !string.IsNullOrEmpty(currentUserId))
            {
                var pmProjectIds = await _context.Projects
                    .AsNoTracking()
                    .Where(p => p.ProjectManagerId == currentUserId || (targetCompanyId.HasValue && p.CompanyId == targetCompanyId.Value))
                    .Select(p => p.Id)
                    .ToListAsync();

                if (pmProjectIds.Count > 0)
                {
                    var projectAssigneeIds = await _context.Tasks
                        .AsNoTracking()
                        .Where(t => t.ProjectId.HasValue && pmProjectIds.Contains(t.ProjectId.Value) && !string.IsNullOrEmpty(t.AssignedToUserId))
                        .Select(t => t.AssignedToUserId!)
                        .Distinct()
                        .ToListAsync();

                    var missingMemberIds = projectAssigneeIds
                        .Where(id => !excludedAdminIds.Contains(id) && companyMembers.All(m => m.Id != id))
                        .ToList();

                    if (missingMemberIds.Count > 0)
                    {
                        var extraMembers = await _context.Users
                            .AsNoTracking()
                            .Where(u => missingMemberIds.Contains(u.Id))
                            .ToListAsync();
                        companyMembers.AddRange(extraMembers);
                    }
                }

                if (companyMembers.All(m => m.Id != currentUserId))
                {
                    var selfUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == currentUserId);
                    if (selfUser != null) companyMembers.Add(selfUser);
                }

                allowedTeamMemberIds = companyMembers.Select(m => m.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            }
        }

        if (!canViewTeam && !string.IsNullOrEmpty(currentUserId))
        {
            sessionsQuery = sessionsQuery.Where(s => s.UserId == currentUserId);
        }
        else if (isProjectManager && allowedTeamMemberIds != null && allowedTeamMemberIds.Count > 0)
        {
            sessionsQuery = sessionsQuery.Where(s =>
                allowedTeamMemberIds.Contains(s.UserId) ||
                (targetCompanyId.HasValue && ((s.User != null && s.User.CompanyId == targetCompanyId.Value) || (s.Task != null && s.Task.CompanyId == targetCompanyId.Value))));
            sessionsQuery = sessionsQuery.Where(s => !excludedAdminIds.Contains(s.UserId));
        }
        else
        {
            // Administrator murni tidak diikutsertakan dalam chart, tapi admin dari hasil import Excel tetap disertakan
            sessionsQuery = sessionsQuery.Where(s => !excludedAdminIds.Contains(s.UserId));
            if (targetCompanyId.HasValue)
            {
                sessionsQuery = sessionsQuery.Where(s => (s.User != null && s.User.CompanyId == targetCompanyId.Value) || (s.Task != null && s.Task.CompanyId == targetCompanyId.Value));
            }
        }

        var sessions = await sessionsQuery.ToListAsync();

        // Fetch tasks in range
        var tasksQuery = _context.Tasks
            .AsNoTracking()
            .Where(t => t.Status == Domain.Enums.TaskStatus.Done && ((t.DueDate.HasValue && t.DueDate >= startDate) || t.UpdatedAt >= startDate));

        if (targetCompanyId.HasValue)
        {
            tasksQuery = tasksQuery.Where(t => t.CompanyId == targetCompanyId.Value);
        }

        if (!canViewTeam && !string.IsNullOrEmpty(currentUserId))
        {
            tasksQuery = tasksQuery.Where(t => t.AssignedToUserId == currentUserId);
        }
        else
        {
            // Administrator murni tidak diikutsertakan dalam chart, tapi admin dari hasil import Excel tetap disertakan
            tasksQuery = tasksQuery.Where(t => t.AssignedToUserId == null || !excludedAdminIds.Contains(t.AssignedToUserId));
        }

        var doneTasks = await tasksQuery.ToListAsync();

        var dayNames = new Dictionary<DayOfWeek, string>
        {
            { DayOfWeek.Sunday, "Min" },
            { DayOfWeek.Monday, "Sen" },
            { DayOfWeek.Tuesday, "Sel" },
            { DayOfWeek.Wednesday, "Rab" },
            { DayOfWeek.Thursday, "Kam" },
            { DayOfWeek.Friday, "Jum" },
            { DayOfWeek.Saturday, "Sab" }
        };

        var result = new List<object>();
        for (int i = 0; i < days; i++)
        {
            var dayStart = startDate.AddDays(i);
            var dayEnd = dayStart.AddDays(1);

            var daySessions = sessions.Where(s => s.StartTime >= dayStart && s.StartTime < dayEnd).ToList();
            var dayDoneSessions = daySessions.Where(s => s.Task != null && s.Task.Status == Domain.Enums.TaskStatus.Done).ToList();
            var dayNotDoneSessions = daySessions.Where(s => s.Task == null || s.Task.Status != Domain.Enums.TaskStatus.Done).ToList();

            long doneSecs = dayDoneSessions.Sum(s => s.EndTime.HasValue ? s.Duration : Math.Max(0, (long)(now - s.StartTime).TotalSeconds));
            long notDoneSecs = dayNotDoneSessions.Sum(s => s.EndTime.HasValue ? s.Duration : Math.Max(0, (long)(now - s.StartTime).TotalSeconds));
            long totalSecs = doneSecs + notDoneSecs;

            double doneHours = Math.Round((double)doneSecs / 3600.0, 1);
            double notDoneHours = Math.Round((double)notDoneSecs / 3600.0, 1);
            double totalHours = Math.Round((double)totalSecs / 3600.0, 1);

            int doneTasksCount = dayDoneSessions.Where(s => s.TaskId > 0).Select(s => s.TaskId).Distinct().Count();
            int notDoneTasksCount = dayNotDoneSessions.Where(s => s.TaskId > 0).Select(s => s.TaskId).Distinct().Count();

            if (doneTasksCount == 0)
            {
                doneTasksCount = doneTasks.Count(t =>
                    (t.DueDate.HasValue && t.DueDate >= dayStart && t.DueDate < dayEnd) ||
                    (t.UpdatedAt >= dayStart && t.UpdatedAt < dayEnd));
            }

            int totalTasksCount = doneTasksCount + notDoneTasksCount;

            result.Add(new
            {
                date = dayStart.ToString("yyyy-MM-dd"),
                day = dayNames[dayStart.DayOfWeek],
                doneHours,
                notDoneHours,
                hours = totalHours,
                doneTasks = doneTasksCount,
                notDoneTasks = notDoneTasksCount,
                tasks = totalTasksCount > 0 ? totalTasksCount : doneTasksCount
            });
        }

        // Pencapaian Tim berdasarkan Timesheet (Done vs Belum Selesai)
        var sessionByUser = sessions
            .GroupBy(s => s.UserId)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        var teamAchievement = sessions
            .GroupBy(s => s.UserId)
            .Select(g =>
            {
                var memberSessions = g.ToList();
                var first = memberSessions.First();
                var uName = first.User != null && !string.IsNullOrWhiteSpace(first.User.FullName)
                    ? first.User.FullName
                    : (first.User?.UserName ?? "Anggota Tim");

                var mDoneSessions = memberSessions.Where(s => s.Task != null && s.Task.Status == Domain.Enums.TaskStatus.Done).ToList();
                var mNotDoneSessions = memberSessions.Where(s => s.Task == null || s.Task.Status != Domain.Enums.TaskStatus.Done).ToList();

                long mDoneSecs = mDoneSessions.Sum(s => s.EndTime.HasValue ? s.Duration : Math.Max(0, (long)(now - s.StartTime).TotalSeconds));
                long mNotDoneSecs = mNotDoneSessions.Sum(s => s.EndTime.HasValue ? s.Duration : Math.Max(0, (long)(now - s.StartTime).TotalSeconds));

                double mDoneHours = Math.Round((double)mDoneSecs / 3600.0, 1);
                double mNotDoneHours = Math.Round((double)mNotDoneSecs / 3600.0, 1);
                double mTotalHours = Math.Round(mDoneHours + mNotDoneHours, 1);

                int mDoneTasks = mDoneSessions.Where(s => s.TaskId > 0).Select(s => s.TaskId).Distinct().Count();
                int mNotDoneTasks = mNotDoneSessions.Where(s => s.TaskId > 0).Select(s => s.TaskId).Distinct().Count();
                int mTotalTasks = mDoneTasks + mNotDoneTasks;

                double completionRate = mTotalHours > 0 ? Math.Round((mDoneHours / mTotalHours) * 100, 1) : 0;

                return new
                {
                    userId = g.Key,
                    name = uName,
                    doneHours = mDoneHours,
                    notDoneHours = mNotDoneHours,
                    totalHours = mTotalHours,
                    doneTasks = mDoneTasks,
                    notDoneTasks = mNotDoneTasks,
                    totalTasks = mTotalTasks,
                    completionRate
                };
            })
            .ToList();

        // Untuk Admin & Project Manager: lengkapi dengan seluruh anggota tim yang memiliki tugas
        // agar chart tidak hanya menampilkan 1 orang saja bila anggota lain belum mencatat sesi di rentang hari terakhir
        if (canViewTeam)
        {
            var allCompanyTasks = await _context.Tasks
                .AsNoTracking()
                .Where(t => !targetCompanyId.HasValue || t.CompanyId == targetCompanyId.Value)
                .ToListAsync();

            var includedUserIds = teamAchievement.Select(m => m.userId).ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var u in companyMembers)
            {
                if (includedUserIds.Contains(u.Id)) continue;

                var uTasks = allCompanyTasks.Where(t => t.AssignedToUserId == u.Id).ToList();
                int done = uTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Done);
                int notDone = uTasks.Count(t => t.Status != Domain.Enums.TaskStatus.Done);
                int total = done + notDone;
                if (total == 0 && teamAchievement.Count > 0) continue;

                double rate = total > 0 ? Math.Round((double)done / total * 100, 1) : 0;
                double doneH = Math.Round(done * 2.5, 1);
                double notDoneH = Math.Round(notDone * 2.0, 1);

                teamAchievement.Add(new
                {
                    userId = u.Id,
                    name = !string.IsNullOrWhiteSpace(u.FullName) ? u.FullName : (u.UserName ?? "Anggota Tim"),
                    doneHours = doneH,
                    notDoneHours = notDoneH,
                    totalHours = Math.Round(doneH + notDoneH, 1),
                    doneTasks = done,
                    notDoneTasks = notDone,
                    totalTasks = total,
                    completionRate = rate
                });
                includedUserIds.Add(u.Id);
            }
        }
        else if (teamAchievement.Count == 0 && !string.IsNullOrEmpty(currentUserId))
        {
            var selfUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == currentUserId);
            if (selfUser != null)
            {
                var selfTasks = await _context.Tasks
                    .AsNoTracking()
                    .Where(t => t.AssignedToUserId == currentUserId && (!targetCompanyId.HasValue || t.CompanyId == targetCompanyId.Value))
                    .ToListAsync();
                int done = selfTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Done);
                int notDone = selfTasks.Count(t => t.Status != Domain.Enums.TaskStatus.Done);
                int total = done + notDone;
                if (total > 0)
                {
                    double rate = Math.Round((double)done / total * 100, 1);
                    double doneH = Math.Round(done * 2.5, 1);
                    double notDoneH = Math.Round(notDone * 2.0, 1);
                    teamAchievement.Add(new
                    {
                        userId = selfUser.Id,
                        name = !string.IsNullOrWhiteSpace(selfUser.FullName) ? selfUser.FullName : (selfUser.UserName ?? "Saya"),
                        doneHours = doneH,
                        notDoneHours = notDoneH,
                        totalHours = Math.Round(doneH + notDoneH, 1),
                        doneTasks = done,
                        notDoneTasks = notDone,
                        totalTasks = total,
                        completionRate = rate
                    });
                }
            }
        }

        teamAchievement = teamAchievement
            .OrderByDescending(m => m.totalHours)
            .ThenByDescending(m => m.totalTasks)
            .Take(15)
            .ToList();

        return Ok(new { success = true, data = result, byTeam = teamAchievement });
    }

    [HttpGet("distribution")]
    public async Task<IActionResult> GetDistribution([FromQuery] int? companyId = null)
    {
        var currentUserId = _tenantService.UserId ?? string.Empty;
        var isAdmin = _tenantService.IsAdmin || (User?.Identity?.IsAuthenticated == true && (User?.IsInRole("Administrator") ?? false));
        var targetCompanyId = ResolveTargetCompanyId(companyId, isAdmin, currentUserId);

        var tasksQuery = _context.Tasks
            .Include(t => t.Project)
            .Include(t => t.AssignedToUser)
            .AsNoTracking()
            .AsQueryable();

        if (targetCompanyId.HasValue)
        {
            tasksQuery = tasksQuery.Where(t =>
                t.CompanyId == targetCompanyId.Value ||
                (t.Project != null && t.Project.CompanyId == targetCompanyId.Value) ||
                (t.AssignedToUser != null && t.AssignedToUser.CompanyId == targetCompanyId.Value));
        }

        var allTasks = await tasksQuery.ToListAsync();
        var totalCount = allTasks.Count;

        // 1. By Project (Top 5 + Proyek Lainnya jika ada)
        var allProjectGroups = allTasks
            .GroupBy(t => t.Project?.Name ?? "Tanpa Proyek")
            .Select(g =>
            {
                var sample = g.First();
                var count = g.Count();
                var done = g.Count(t => t.Status == Domain.Enums.TaskStatus.Done);
                var pct = totalCount > 0 ? Math.Round((double)count / totalCount * 100, 1) : 0;
                return new
                {
                    name = g.Key,
                    color = sample.Project?.Color ?? "#6366F1",
                    value = count,
                    percentage = pct,
                    doneCount = done
                };
            })
            .OrderByDescending(p => p.value)
            .ToList();

        var byProject = new List<object>();
        if (allProjectGroups.Count <= 6)
        {
            byProject.AddRange(allProjectGroups);
        }
        else
        {
            byProject.AddRange(allProjectGroups.Take(5));
            var remaining = allProjectGroups.Skip(5).ToList();
            var remainingCount = remaining.Sum(r => r.value);
            var remainingDone = remaining.Sum(r => r.doneCount);
            var remainingPct = totalCount > 0 ? Math.Round((double)remainingCount / totalCount * 100, 1) : 0;
            byProject.Add(new
            {
                name = "Proyek Lainnya",
                color = "#8B5CF6",
                value = remainingCount,
                percentage = remainingPct,
                doneCount = remainingDone
            });
        }

        // 2. By Status
        var byStatus = new List<object>
        {
            new { name = "To Do", value = allTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Todo), color = "#6366F1" },
            new { name = "In Progress", value = allTasks.Count(t => t.Status == Domain.Enums.TaskStatus.InProgress), color = "#3B82F6" },
            new { name = "Done", value = allTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Done), color = "#10B981" },
            new { name = "Overdue", value = allTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Overdue || (t.DueDate.HasValue && t.DueDate.Value < DateTimeOffset.UtcNow && t.Status != Domain.Enums.TaskStatus.Done)), color = "#EF4444" }
        };

        // 3. By Priority
        var byPriority = new List<object>
        {
            new { name = "Low", value = allTasks.Count(t => t.Priority == TaskPriority.Low), color = "#10B981" },
            new { name = "Medium", value = allTasks.Count(t => t.Priority == TaskPriority.Medium), color = "#3B82F6" },
            new { name = "High", value = allTasks.Count(t => t.Priority == TaskPriority.High), color = "#F59E0B" },
            new { name = "Critical", value = allTasks.Count(t => t.Priority == TaskPriority.Critical), color = "#EF4444" }
        };

        // 4. By Member (Team Workload Distribution)
        var memberColors = new[]
        {
            "#6366F1", "#10B981", "#F59E0B", "#EC4899", "#3B82F6",
            "#8B5CF6", "#06B6D4", "#F43F5E", "#14B8A6", "#84CC16"
        };

        var assignedUserIds = allTasks
            .Where(t => !string.IsNullOrEmpty(t.AssignedToUserId))
            .Select(t => t.AssignedToUserId!)
            .Distinct()
            .ToList();

        var usersQuery = _context.Users.AsNoTracking().Where(u => u.IsApproved);
        if (targetCompanyId.HasValue)
        {
            usersQuery = usersQuery.Where(u => u.CompanyId == targetCompanyId.Value || u.CompanyId == null || assignedUserIds.Contains(u.Id));
        }
        var companyUsers = await usersQuery.ToListAsync();

        var adminRoleUserIds = await _context.UserRoles
            .AsNoTracking()
            .Where(ur => ur.RoleId == "r-admin" || _context.Roles.Any(r => r.Id == ur.RoleId && (r.Name == "Administrator" || r.Name == "Admin" || r.Name == "SuperAdmin")))
            .Select(ur => ur.UserId)
            .ToListAsync();

        var importedUserIds = await GetImportedUserIdsAsync();

        // Aturan:
        // 1. Jika role = "admin" (murni), maka tidak perlu ditampilkan di dashboard tentang datanya.
        // 2. Jika role = "admin" dan datang dari hasil import data excel, maka ia tetap bisa menjadi admin dan ditampilkan data chart di dashboard nya!
        var dashboardMembers = companyUsers.Where(u =>
        {
            var isImported = importedUserIds.Contains(u.Id);
            if (isImported)
            {
                // Pengguna dari hasil import Excel SELALU ditampilkan di chart dashboard (meskipun ber-role admin)
                return true;
            }

            // Jika bukan dari import, sembunyikan jika ber-role admin murni sistem
            var isAdminRole = adminRoleUserIds.Contains(u.Id);
            var isAdminByName = (u.UserName != null && (u.UserName.Equals("admin", StringComparison.OrdinalIgnoreCase) || u.UserName.Equals("administrator", StringComparison.OrdinalIgnoreCase))) ||
                                (u.Email != null && u.Email.Contains("admin@", StringComparison.OrdinalIgnoreCase)) ||
                                (u.JobTitle != null && (u.JobTitle.Contains("Administrator", StringComparison.OrdinalIgnoreCase) || u.JobTitle.Contains("Admin", StringComparison.OrdinalIgnoreCase))) ||
                                (u.FullName != null && (u.FullName.Contains("Administrator", StringComparison.OrdinalIgnoreCase) || u.FullName.StartsWith("Admin ", StringComparison.OrdinalIgnoreCase)));

            return !isAdminRole && !isAdminByName;
        }).ToList();

        var byMember = dashboardMembers
            .Select((u, idx) =>
            {
                var userTasks = allTasks.Where(t => t.AssignedToUserId == u.Id).ToList();
                var count = userTasks.Count;
                var inProgress = userTasks.Count(t => t.Status == Domain.Enums.TaskStatus.InProgress);
                var done = userTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Done);
                var pct = totalCount > 0 ? Math.Round((double)count / totalCount * 100, 1) : 0;
                var memberProjects = userTasks
                    .Where(t => t.Project != null)
                    .Select(t => t.Project!.Name)
                    .Distinct()
                    .ToList();

                var projectBreakdown = userTasks
                    .GroupBy(t => t.Project != null ? t.Project.Name : "Tanpa Proyek")
                    .Select(g => new
                    {
                        projectName = g.Key,
                        count = g.Count(),
                        color = g.First().Project?.Color ?? "#94A3B8"
                    })
                    .OrderByDescending(p => p.count)
                    .ToList();

                var displayName = !string.IsNullOrWhiteSpace(u.FullName) ? u.FullName : (u.UserName ?? "Anggota");

                return new
                {
                    userId = u.Id,
                    name = displayName,
                    userName = u.UserName,
                    jobTitle = u.JobTitle ?? "Anggota Tim",
                    avatarUrl = u.ProfilePictureUrl,
                    color = !string.IsNullOrWhiteSpace(u.AvatarColor) ? u.AvatarColor : memberColors[idx % memberColors.Length],
                    value = count,
                    inProgressCount = inProgress,
                    doneCount = done,
                    percentage = pct,
                    projects = memberProjects,
                    projectBreakdown
                };
            })
            .OrderByDescending(m => m.value)
            .ThenBy(m => m.name)
            .ToList();

        // Include unassigned tasks if any
        var unassignedTasks = allTasks.Where(t => string.IsNullOrEmpty(t.AssignedToUserId)).ToList();
        if (unassignedTasks.Count > 0)
        {
            var unassignedCount = unassignedTasks.Count;
            var unassignedDone = unassignedTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Done);
            var unassignedInProgress = unassignedTasks.Count(t => t.Status == Domain.Enums.TaskStatus.InProgress);
            var unassignedPct = totalCount > 0 ? Math.Round((double)unassignedCount / totalCount * 100, 1) : 0;
            var unassignedProjects = unassignedTasks
                .Where(t => t.Project != null)
                .Select(t => t.Project!.Name)
                .Distinct()
                .ToList();

            var unassignedProjectBreakdown = unassignedTasks
                .GroupBy(t => t.Project != null ? t.Project.Name : "Tanpa Proyek")
                .Select(g => new
                {
                    projectName = g.Key,
                    count = g.Count(),
                    color = g.First().Project?.Color ?? "#94A3B8"
                })
                .OrderByDescending(p => p.count)
                .ToList();

            byMember.Add(new
            {
                userId = "unassigned",
                name = "Belum Ditugaskan",
                userName = (string?)null,
                jobTitle = "Pending Alokasi",
                avatarUrl = (string?)null,
                color = "#94A3B8",
                value = unassignedCount,
                inProgressCount = unassignedInProgress,
                doneCount = unassignedDone,
                percentage = unassignedPct,
                projects = unassignedProjects,
                projectBreakdown = unassignedProjectBreakdown
            });
        }

        // Include other tasks assigned to excluded users (e.g., pure system admin) if any, to keep total in sync
        var coveredMemberIds = dashboardMembers.Select(m => m.Id).ToHashSet();
        var otherAssignedTasks = allTasks
            .Where(t => !string.IsNullOrEmpty(t.AssignedToUserId) && !coveredMemberIds.Contains(t.AssignedToUserId!))
            .ToList();

        if (otherAssignedTasks.Count > 0)
        {
            var otherCount = otherAssignedTasks.Count;
            var otherDone = otherAssignedTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Done);
            var otherInProgress = otherAssignedTasks.Count(t => t.Status == Domain.Enums.TaskStatus.InProgress);
            var otherPct = totalCount > 0 ? Math.Round((double)otherCount / totalCount * 100, 1) : 0;
            var otherProjects = otherAssignedTasks
                .Where(t => t.Project != null)
                .Select(t => t.Project!.Name)
                .Distinct()
                .ToList();

            var otherProjectBreakdown = otherAssignedTasks
                .GroupBy(t => t.Project != null ? t.Project.Name : "Tanpa Proyek")
                .Select(g => new
                {
                    projectName = g.Key,
                    count = g.Count(),
                    color = g.First().Project?.Color ?? "#64748B"
                })
                .OrderByDescending(p => p.count)
                .ToList();

            byMember.Add(new
            {
                userId = "other-admins",
                name = "Admin / Lainnya",
                userName = (string?)null,
                jobTitle = "Administrator Sistem",
                avatarUrl = (string?)null,
                color = "#64748B",
                value = otherCount,
                inProgressCount = otherInProgress,
                doneCount = otherDone,
                percentage = otherPct,
                projects = otherProjects,
                projectBreakdown = otherProjectBreakdown
            });
        }

        // Top 5 projects for member vs project workload matrix
        var topProjectsList = allTasks
            .Where(t => t.Project != null)
            .GroupBy(t => t.Project!.Name)
            .OrderByDescending(g => g.Count())
            .Take(5)
            .Select(g => g.Key)
            .ToList();

        var byMemberProject = dashboardMembers
            .Where(u => allTasks.Any(t => t.AssignedToUserId == u.Id))
            .Select(u =>
            {
                var userTasks = allTasks.Where(t => t.AssignedToUserId == u.Id).ToList();
                var row = new Dictionary<string, object>
                {
                    ["userId"] = u.Id,
                    ["name"] = !string.IsNullOrWhiteSpace(u.FullName) ? u.FullName : (u.UserName ?? "Anggota"),
                    ["total"] = userTasks.Count
                };
                foreach (var proj in topProjectsList)
                {
                    row[proj] = userTasks.Count(t => t.Project?.Name == proj);
                }
                var otherProjCount = userTasks.Count(t => t.Project != null && !topProjectsList.Contains(t.Project.Name));
                if (otherProjCount > 0) row["Proyek Lainnya"] = otherProjCount;

                var noProjCount = userTasks.Count(t => t.Project == null);
                if (noProjCount > 0) row["Tanpa Proyek"] = noProjCount;

                return row;
            })
            .OrderByDescending(r => (int)r["total"])
            .ToList();

        return Ok(new
        {
            success = true,
            data = new
            {
                totalTasks = totalCount,
                byProject,
                byStatus,
                byPriority,
                byMember,
                byMemberProject,
                topProjects = topProjectsList
            }
        });
    }

    [HttpGet("activities")]
    public async Task<IActionResult> GetRecentActivities([FromQuery] int limit = 10, [FromQuery] int? companyId = null)
    {
        var currentUserId = _tenantService.UserId ?? string.Empty;
        var isAdmin = _tenantService.IsAdmin || (User?.Identity?.IsAuthenticated == true && (User?.IsInRole("Administrator") ?? false));
        var targetCompanyId = ResolveTargetCompanyId(companyId, isAdmin, currentUserId);

        // Recent Work Sessions
        var sessionsQuery = _context.Sessions
            .Include(s => s.Task).ThenInclude(t => t.Project)
            .Include(s => s.User)
            .AsNoTracking()
            .AsQueryable();

        if (targetCompanyId.HasValue)
        {
            sessionsQuery = sessionsQuery.Where(s => s.User.CompanyId == targetCompanyId.Value || s.Task.CompanyId == targetCompanyId.Value);
        }

        if (!isAdmin && !string.IsNullOrEmpty(currentUserId))
        {
            sessionsQuery = sessionsQuery.Where(s => s.UserId == currentUserId);
        }

        var recentSessions = await sessionsQuery
            .OrderByDescending(s => s.StartTime)
            .Take(limit)
            .Select(s => new
            {
                id = $"session-{s.Id}",
                type = "timesheet",
                title = s.Task.Title,
                projectName = s.Task.Project != null ? s.Task.Project.Name : "Umum",
                projectColor = s.Task.Project != null ? s.Task.Project.Color : "#6366F1",
                userName = s.User.FullName ?? s.User.UserName,
                duration = s.Duration,
                timestamp = s.EndTime ?? s.StartTime,
                isOngoing = s.EndTime == null
            })
            .ToListAsync();

        // Recent Tasks
        var tasksQuery = _context.Tasks
            .Include(t => t.Project)
            .Include(t => t.AssignedToUser)
            .AsNoTracking()
            .AsQueryable();

        if (targetCompanyId.HasValue)
        {
            tasksQuery = tasksQuery.Where(t => t.CompanyId == targetCompanyId.Value);
        }

        if (!isAdmin && !string.IsNullOrEmpty(currentUserId))
        {
            tasksQuery = tasksQuery.Where(t => t.AssignedToUserId == currentUserId);
        }

        var recentTasks = await tasksQuery
            .OrderByDescending(t => t.UpdatedAt)
            .Take(limit)
            .Select(t => new
            {
                id = $"task-{t.Id}",
                type = "task",
                title = t.Title,
                projectName = t.Project != null ? t.Project.Name : "Umum",
                projectColor = t.Project != null ? t.Project.Color : "#6366F1",
                userName = t.AssignedToUser != null ? (t.AssignedToUser.FullName ?? t.AssignedToUser.UserName) : "Belum Ditugaskan",
                status = t.Status.ToString(),
                progress = t.Progress,
                timestamp = t.UpdatedAt
            })
            .ToListAsync();

        // Combine and sort
        var combined = recentSessions.Cast<object>()
            .Concat(recentTasks.Cast<object>())
            .OrderByDescending(a => ((dynamic)a).timestamp)
            .Take(limit)
            .ToList();

        return Ok(new { success = true, data = combined });
    }

    private async Task<DuplicateTasksSummaryDto> GetDuplicateTasksSummaryAsync(int? targetCompanyId, bool isAdmin, string currentUserId)
    {
        var tasksQuery = _context.Tasks
            .Include(t => t.Project)
            .Include(t => t.AssignedToUser)
            .AsNoTracking()
            .AsQueryable();

        if (targetCompanyId.HasValue)
        {
            tasksQuery = tasksQuery.Where(t => t.CompanyId == targetCompanyId.Value);
        }
        if (!isAdmin && !string.IsNullOrEmpty(currentUserId))
        {
            tasksQuery = tasksQuery.Where(t => t.AssignedToUserId == currentUserId);
        }

        var allTasks = await tasksQuery
            .Select(t => new
            {
                t.Id,
                Title = t.Title != null ? t.Title.Trim() : string.Empty,
                Description = t.Description != null ? t.Description.Trim() : string.Empty,
                t.ProjectId,
                ProjectName = t.Project != null ? t.Project.Name : "Tanpa Proyek",
                t.AssignedToUserId,
                AssignedToUserName = t.AssignedToUser != null ? (t.AssignedToUser.FullName ?? t.AssignedToUser.UserName ?? "Anggota") : "Belum Ditugaskan",
                t.CompanyId,
                Status = t.Status.ToString(),
                Priority = t.Priority.ToString(),
                t.CreatedAt
            })
            .ToListAsync();

        var grouped = allTasks
            .GroupBy(t => new
            {
                CompanyId = t.CompanyId ?? 0,
                ProjectId = t.ProjectId ?? 0,
                AssignedToUserId = t.AssignedToUserId ?? string.Empty,
                NormTitle = t.Title.ToLowerInvariant()
            })
            .Where(g => g.Count() > 1)
            .ToList();

        var groupDtos = new List<DuplicateTaskGroupDto>();
        int totalRedundant = 0;

        foreach (var g in grouped)
        {
            var ordered = g.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).ToList();
            var primary = ordered.First();
            var duplicates = ordered.Skip(1).ToList();

            totalRedundant += duplicates.Count;

            var primaryDto = new DuplicateTaskItemDto(
                primary.Id,
                primary.Title,
                primary.Description,
                primary.ProjectId == 0 ? null : primary.ProjectId,
                primary.ProjectName,
                string.IsNullOrEmpty(primary.AssignedToUserId) ? null : primary.AssignedToUserId,
                primary.AssignedToUserName,
                primary.CompanyId == 0 ? null : primary.CompanyId,
                primary.Status,
                primary.Priority,
                primary.CreatedAt
            );

            var dupDtos = duplicates.Select(d => new DuplicateTaskItemDto(
                d.Id,
                d.Title,
                d.Description,
                d.ProjectId == 0 ? null : d.ProjectId,
                d.ProjectName,
                string.IsNullOrEmpty(d.AssignedToUserId) ? null : d.AssignedToUserId,
                d.AssignedToUserName,
                d.CompanyId == 0 ? null : d.CompanyId,
                d.Status,
                d.Priority,
                d.CreatedAt
            )).ToList();

            groupDtos.Add(new DuplicateTaskGroupDto(
                GroupKey: $"{g.Key.CompanyId}_{g.Key.ProjectId}_{g.Key.AssignedToUserId}_{g.Key.NormTitle}",
                Title: primary.Title,
                ProjectId: primary.ProjectId == 0 ? null : primary.ProjectId,
                ProjectName: primary.ProjectName,
                AssignedToUserId: string.IsNullOrEmpty(primary.AssignedToUserId) ? null : primary.AssignedToUserId,
                AssignedToUserName: primary.AssignedToUserName,
                TotalCopies: ordered.Count,
                RedundantCopiesCount: duplicates.Count,
                PrimaryTask: primaryDto,
                DuplicateCopies: dupDtos
            ));
        }

        return new DuplicateTasksSummaryDto(
            TotalDuplicateGroups: groupDtos.Count,
            TotalRedundantTasks: totalRedundant,
            Groups: groupDtos
        );
    }

    [HttpGet("duplicate-tasks")]
    public async Task<IActionResult> GetDuplicateTasks([FromQuery] int? companyId = null)
    {
        var currentUserId = _tenantService.UserId ?? string.Empty;
        var isAdmin = _tenantService.IsAdmin || (User?.Identity?.IsAuthenticated == true && (User?.IsInRole("Administrator") ?? false));
        var targetCompanyId = ResolveTargetCompanyId(companyId, isAdmin, currentUserId);

        var summary = await GetDuplicateTasksSummaryAsync(targetCompanyId, isAdmin, currentUserId);
        return Ok(new { success = true, data = summary });
    }

    [HttpPost("duplicate-tasks/cleanup")]
    public async Task<IActionResult> CleanupDuplicateTasks([FromBody] CleanupDuplicateTasksRequest? request = null)
    {
        var currentUserId = _tenantService.UserId ?? string.Empty;
        var isAdmin = _tenantService.IsAdmin || (User?.Identity?.IsAuthenticated == true && (User?.IsInRole("Administrator") ?? false));
        var targetCompanyId = ResolveTargetCompanyId(request?.CompanyId, isAdmin, currentUserId);

        var summary = await GetDuplicateTasksSummaryAsync(targetCompanyId, isAdmin, currentUserId);
        if (summary.TotalRedundantTasks == 0)
        {
            return Ok(new
            {
                success = true,
                message = "Tidak ditemukan tugas duplikat redundan untuk dibersihkan.",
                deletedCount = 0
            });
        }

        var redundantIdsToDelete = new HashSet<int>();
        var remappingMap = new Dictionary<int, int>();

        foreach (var grp in summary.Groups)
        {
            foreach (var dup in grp.DuplicateCopies)
            {
                if (request?.DuplicateTaskIds == null || request.DuplicateTaskIds.Count == 0 || request.DuplicateTaskIds.Contains(dup.Id))
                {
                    redundantIdsToDelete.Add(dup.Id);
                    remappingMap[dup.Id] = grp.PrimaryTask.Id;
                }
            }
        }

        if (redundantIdsToDelete.Count == 0)
        {
            return Ok(new
            {
                success = true,
                message = "Tidak ada ID tugas duplikat yang cocok untuk dibersihkan.",
                deletedCount = 0
            });
        }

        // Relink dependent records
        foreach (var (dupId, primaryId) in remappingMap)
        {
            var sessions = await _context.Sessions.Where(s => s.TaskId == dupId).ToListAsync();
            foreach (var s in sessions) s.TaskId = primaryId;

            var notes = await _context.Notes.Where(n => n.TaskId == dupId).ToListAsync();
            foreach (var n in notes) n.TaskId = primaryId;

            var subtasks = await _context.Tasks.Where(t => t.ParentTaskId == dupId).ToListAsync();
            foreach (var sub in subtasks) sub.ParentTaskId = primaryId;
        }

        var tasksToDelete = await _context.Tasks.Where(t => redundantIdsToDelete.Contains(t.Id)).ToListAsync();
        _context.Tasks.RemoveRange(tasksToDelete);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Berhasil membersihkan {tasksToDelete.Count} data tugas duplikat redundan. Data asli dipertahankan dan keterkaitan data berhasil dialihkan.",
            deletedCount = tasksToDelete.Count,
            cleanedTaskIds = tasksToDelete.Select(t => t.Id).ToList()
        });
    }

    [HttpDelete("duplicate-tasks/{id:int}")]
    public async Task<IActionResult> DeleteSingleDuplicateTask(int id)
    {
        var currentUserId = _tenantService.UserId ?? string.Empty;
        var isAdmin = _tenantService.IsAdmin || (User?.Identity?.IsAuthenticated == true && (User?.IsInRole("Administrator") ?? false));
        var targetCompanyId = ResolveTargetCompanyId(null, isAdmin, currentUserId);

        var task = await _context.Tasks.FirstOrDefaultAsync(t => t.Id == id);
        if (task == null) return NotFound(new { success = false, message = "Tugas tidak ditemukan." });

        if (targetCompanyId.HasValue && task.CompanyId.HasValue && task.CompanyId != targetCompanyId)
        {
            return Forbid();
        }

        var primary = await _context.Tasks
            .Where(t => t.Id != id &&
                        (t.CompanyId == task.CompanyId || (t.CompanyId == null && task.CompanyId == null)) &&
                        (t.ProjectId == task.ProjectId || (t.ProjectId == null && task.ProjectId == null)) &&
                        (t.AssignedToUserId == task.AssignedToUserId || (t.AssignedToUserId == null && task.AssignedToUserId == null)) &&
                        t.Title.ToLower() == task.Title.ToLower())
            .OrderBy(t => t.CreatedAt)
            .ThenBy(t => t.Id)
            .FirstOrDefaultAsync();

        if (primary != null)
        {
            var sessions = await _context.Sessions.Where(s => s.TaskId == id).ToListAsync();
            foreach (var s in sessions) s.TaskId = primary.Id;

            var notes = await _context.Notes.Where(n => n.TaskId == id).ToListAsync();
            foreach (var n in notes) n.TaskId = primary.Id;

            var subtasks = await _context.Tasks.Where(t => t.ParentTaskId == id).ToListAsync();
            foreach (var sub in subtasks) sub.ParentTaskId = primary.Id;
        }

        _context.Tasks.Remove(task);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Tugas duplikat ID #{id} ('{task.Title}') berhasil dihapus.",
            deletedId = id
        });
    }
}
