using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;

namespace TrackerKerja.WebApi.Controllers;

[ApiController]
[Route("api/workload-planner")]
[Route("api/api/workload-planner")]
[Authorize]
public class WorkloadPlannerController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _tenantService;
    private static bool _schemaChecked = false;
    private static readonly SemaphoreSlim _schemaLock = new(1, 1);

    private static readonly HashSet<string> ValidDependencyTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "FinishToStart", "StartToStart", "FinishToFinish", "Blocker"
    };

    public WorkloadPlannerController(AppDbContext context, ICurrentTenantService tenantService)
    {
        _context = context;
        _tenantService = tenantService;
    }

    private async Task EnsureSchemaAsync()
    {
        if (_schemaChecked) return;
        await _schemaLock.WaitAsync();
        try
        {
            if (_schemaChecked) return;
            if (_context.Database.IsRelational())
            {
                await _context.Database.ExecuteSqlRawAsync(@"
                    DO $$
                    BEGIN
                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'companies') THEN
                            ALTER TABLE companies ADD COLUMN IF NOT EXISTS enable_workload BOOLEAN NOT NULL DEFAULT TRUE;
                            ALTER TABLE companies ADD COLUMN IF NOT EXISTS enable_sign_off BOOLEAN NOT NULL DEFAULT TRUE;
                        END IF;
                    END $$;

                    CREATE TABLE IF NOT EXISTS task_dependencies (
                        id SERIAL PRIMARY KEY,
                        company_id INTEGER NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                        project_id INTEGER REFERENCES projects(id) ON DELETE SET NULL,
                        predecessor_task_id INTEGER NOT NULL REFERENCES tasks(id) ON DELETE CASCADE,
                        successor_task_id INTEGER NOT NULL REFERENCES tasks(id) ON DELETE CASCADE,
                        dependency_type VARCHAR(40) NOT NULL DEFAULT 'FinishToStart',
                        lag_days INTEGER NOT NULL DEFAULT 0,
                        notes VARCHAR(500),
                        created_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
                        created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        CONSTRAINT uq_task_dependency_pair UNIQUE (predecessor_task_id, successor_task_id)
                    );
                    CREATE INDEX IF NOT EXISTS ix_task_dependencies_company_id ON task_dependencies(company_id);
                    CREATE INDEX IF NOT EXISTS ix_task_dependencies_project_id ON task_dependencies(project_id);
                ");
            }
            _schemaChecked = true;
        }
        catch
        {
            // Ignore for non-relational providers
        }
        finally
        {
            _schemaLock.Release();
        }
    }

    private async Task<int?> ResolveCompanyIdAsync()
    {
        if (_tenantService.CompanyId.HasValue) return _tenantService.CompanyId.Value;
        if (!string.IsNullOrEmpty(_tenantService.UserId))
        {
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == _tenantService.UserId);
            return user?.CompanyId;
        }
        return null;
    }

    private async Task<(bool allowed, int? companyId, IActionResult? errorResult)> CheckModuleEnabledAsync()
    {
        var companyId = await ResolveCompanyIdAsync();
        if (_tenantService.IsSuperAdmin || _tenantService.IsAdmin)
        {
            return (true, companyId, null);
        }

        if (companyId.HasValue)
        {
            var company = await _context.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == companyId.Value);
            if (company != null && !company.EnableWorkload)
            {
                return (false, companyId, StatusCode(403, new
                {
                    success = false,
                    message = "Modul Gantt Chart & Workload Planner dinonaktifkan untuk perusahaan Anda."
                }));
            }
        }
        return (true, companyId, null);
    }

    private static string NormalizeDependencyType(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "FinishToStart";
        var trimmed = raw.Trim();
        foreach (var valid in ValidDependencyTypes)
        {
            if (string.Equals(valid, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return valid;
            }
        }
        return trimmed switch
        {
            "FS" or "fs" => "FinishToStart",
            "SS" or "ss" => "StartToStart",
            "FF" or "ff" => "FinishToFinish",
            _ => "FinishToStart"
        };
    }

    private static bool WouldCreateCycle(int predId, int succId, IEnumerable<(int PredecessorId, int SuccessorId)> existingEdges)
    {
        if (predId == succId) return true;
        var adjacency = new Dictionary<int, List<int>>();
        foreach (var (u, v) in existingEdges)
        {
            if (!adjacency.TryGetValue(u, out var list))
            {
                list = new List<int>();
                adjacency[u] = list;
            }
            list.Add(v);
        }

        // Check if there is already a path from succId -> ... -> predId
        var visited = new HashSet<int>();
        var queue = new Queue<int>();
        queue.Enqueue(succId);
        visited.Add(succId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (current == predId) return true;
            if (adjacency.TryGetValue(current, out var neighbors))
            {
                foreach (var next in neighbors)
                {
                    if (visited.Add(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }
        }
        return false;
    }

    [HttpGet("gantt")]
    public async Task<IActionResult> GetGanttData(
        [FromQuery] int? projectId = null,
        [FromQuery] string? assigneeId = null,
        [FromQuery] string? status = null,
        [FromQuery] string? search = null)
    {
        await EnsureSchemaAsync();
        var (allowed, _, errorResult) = await CheckModuleEnabledAsync();
        if (!allowed) return errorResult!;

        var projects = await _context.Projects
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new
            {
                id = p.Id,
                name = p.Name,
                color = p.Color,
                status = p.Status.ToString(),
                deadline = p.Deadline
            })
            .ToListAsync();

        var tasksQuery = _context.Tasks
            .Include(t => t.Project)
            .Include(t => t.AssignedToUser)
            .AsNoTracking()
            .AsQueryable();

        if (projectId.HasValue)
        {
            tasksQuery = tasksQuery.Where(t => t.ProjectId == projectId.Value);
        }
        if (!string.IsNullOrWhiteSpace(assigneeId))
        {
            tasksQuery = tasksQuery.Where(t => t.AssignedToUserId == assigneeId);
        }
        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            if (Enum.TryParse<Domain.Enums.TaskStatus>(status, true, out var parsedStatus))
            {
                tasksQuery = tasksQuery.Where(t => t.Status == parsedStatus);
            }
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var lower = search.Trim().ToLower();
            tasksQuery = tasksQuery.Where(t =>
                t.Title.ToLower().Contains(lower) ||
                (t.Project != null && t.Project.Name.ToLower().Contains(lower)) ||
                (t.AssignedToUser != null && t.AssignedToUser.FullName.ToLower().Contains(lower)));
        }

        var rawTasks = await tasksQuery
            .OrderBy(t => t.StartDate ?? t.CreatedAt)
            .ThenBy(t => t.Id)
            .ToListAsync();

        var taskIds = rawTasks.Select(t => t.Id).ToHashSet();

        var rawDeps = await _context.TaskDependencies
            .Include(d => d.PredecessorTask)
            .Include(d => d.SuccessorTask)
            .AsNoTracking()
            .Where(d => taskIds.Contains(d.PredecessorTaskId) || taskIds.Contains(d.SuccessorTaskId))
            .OrderBy(d => d.Id)
            .ToListAsync();

        var taskLookup = rawTasks.ToDictionary(t => t.Id);

        var dependencies = rawDeps.Select(d =>
        {
            var pred = d.PredecessorTask;
            var succ = d.SuccessorTask;
            var predStart = pred != null ? (pred.StartDate ?? pred.CreatedAt) : DateTimeOffset.UtcNow;
            var predEnd = pred != null ? (pred.DueDate ?? predStart.AddDays(2)) : predStart.AddDays(2);
            var succStart = succ != null ? (succ.StartDate ?? succ.CreatedAt) : DateTimeOffset.UtcNow;

            var isPredIncomplete = pred != null && pred.Status != Domain.Enums.TaskStatus.Done;
            var hasConflict = (d.DependencyType == "FinishToStart" || d.DependencyType == "Blocker") &&
                              succStart.Date < predEnd.AddDays(d.LagDays).Date;

            return new
            {
                id = d.Id,
                companyId = d.CompanyId,
                projectId = d.ProjectId,
                predecessorTaskId = d.PredecessorTaskId,
                predecessorTitle = pred?.Title ?? $"Task #{d.PredecessorTaskId}",
                predecessorStatus = pred?.Status.ToString() ?? "Todo",
                successorTaskId = d.SuccessorTaskId,
                successorTitle = succ?.Title ?? $"Task #{d.SuccessorTaskId}",
                successorStatus = succ?.Status.ToString() ?? "Todo",
                dependencyType = d.DependencyType,
                lagDays = d.LagDays,
                notes = d.Notes,
                isBlockingActive = isPredIncomplete,
                hasScheduleConflict = hasConflict,
                createdAt = d.CreatedAt
            };
        }).ToList();

        var blockedSuccessorIds = dependencies
            .Where(d => d.isBlockingActive)
            .Select(d => d.successorTaskId)
            .ToHashSet();

        var conflictTaskIds = dependencies
            .Where(d => d.hasScheduleConflict)
            .SelectMany(d => new[] { d.predecessorTaskId, d.successorTaskId })
            .ToHashSet();

        var ganttTasks = rawTasks.Select(t =>
        {
            var effStart = t.StartDate ?? t.CreatedAt;
            var effEnd = t.DueDate.HasValue && t.DueDate.Value >= effStart
                ? t.DueDate.Value
                : effStart.AddDays(2);
            var durationDays = Math.Max(1, (int)Math.Ceiling((effEnd.Date - effStart.Date).TotalDays) + 1);

            return new
            {
                id = t.Id,
                title = t.Title,
                status = t.Status.ToString(),
                priority = t.Priority.ToString(),
                progress = t.Progress,
                milestone = t.Milestone,
                projectId = t.ProjectId,
                projectName = t.Project?.Name ?? "Tanpa Proyek",
                projectColor = t.Project?.Color ?? "#6366F1",
                assignedToUserId = t.AssignedToUserId,
                assignedToName = t.AssignedToUser?.FullName ?? "Belum Ditugaskan",
                assignedToAvatarColor = t.AssignedToUser?.AvatarColor ?? "#64748B",
                assignedToPictureUrl = t.AssignedToUser?.ProfilePictureUrl,
                startDate = effStart,
                dueDate = effEnd,
                durationDays,
                isBlocked = blockedSuccessorIds.Contains(t.Id) && t.Status != Domain.Enums.TaskStatus.Done,
                hasScheduleConflict = conflictTaskIds.Contains(t.Id),
                predecessorIds = dependencies.Where(d => d.successorTaskId == t.Id).Select(d => d.predecessorTaskId).ToList(),
                successorIds = dependencies.Where(d => d.predecessorTaskId == t.Id).Select(d => d.successorTaskId).ToList()
            };
        }).ToList();

        var timelineStart = ganttTasks.Count > 0
            ? ganttTasks.Min(t => t.startDate).AddDays(-2)
            : DateTimeOffset.UtcNow.AddDays(-3);
        var timelineEnd = ganttTasks.Count > 0
            ? ganttTasks.Max(t => t.dueDate).AddDays(4)
            : DateTimeOffset.UtcNow.AddDays(14);

        return Ok(new
        {
            success = true,
            data = new
            {
                timelineStart,
                timelineEnd,
                projects,
                tasks = ganttTasks,
                dependencies,
                summary = new
                {
                    totalTasks = ganttTasks.Count,
                    completedTasks = ganttTasks.Count(t => t.status == "Done"),
                    totalDependencies = dependencies.Count,
                    blockedTasksCount = ganttTasks.Count(t => t.isBlocked),
                    conflictCount = dependencies.Count(d => d.hasScheduleConflict)
                }
            }
        });
    }

    [HttpPost("dependencies")]
    public async Task<IActionResult> CreateDependency([FromBody] CreateTaskDependencyRequest request)
    {
        await EnsureSchemaAsync();
        var (allowed, userCompanyId, errorResult) = await CheckModuleEnabledAsync();
        if (!allowed) return errorResult!;

        if (request.PredecessorTaskId <= 0 || request.SuccessorTaskId <= 0)
        {
            return BadRequest(new { success = false, message = "Tugas pendahulu dan tugas penerus wajib dipilih." });
        }
        if (request.PredecessorTaskId == request.SuccessorTaskId)
        {
            return BadRequest(new { success = false, message = "Tugas tidak dapat bergantung pada dirinya sendiri." });
        }

        var predTask = await _context.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == request.PredecessorTaskId);
        var succTask = await _context.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == request.SuccessorTaskId);
        if (predTask == null || succTask == null)
        {
            return NotFound(new { success = false, message = "Salah satu tugas tidak ditemukan atau di luar akses perusahaan Anda." });
        }

        var duplicate = await _context.TaskDependencies.AnyAsync(d =>
            d.PredecessorTaskId == request.PredecessorTaskId && d.SuccessorTaskId == request.SuccessorTaskId);
        if (duplicate)
        {
            return BadRequest(new { success = false, message = "Relasi ketergantungan antara kedua tugas ini sudah terdaftar." });
        }

        var targetCompanyId = succTask.CompanyId ?? predTask.CompanyId ?? userCompanyId ?? 4;
        var existingEdges = await _context.TaskDependencies
            .AsNoTracking()
            .Where(d => d.CompanyId == targetCompanyId)
            .Select(d => new ValueTuple<int, int>(d.PredecessorTaskId, d.SuccessorTaskId))
            .ToListAsync();

        if (WouldCreateCycle(request.PredecessorTaskId, request.SuccessorTaskId, existingEdges))
        {
            return BadRequest(new
            {
                success = false,
                message = "Ketergantungan melingkar (circular dependency) terdeteksi. Tugas penerus sudah menjadi pendahulu secara langsung maupun bertingkat."
            });
        }

        var dep = new TaskDependency
        {
            CompanyId = targetCompanyId,
            ProjectId = succTask.ProjectId ?? predTask.ProjectId,
            PredecessorTaskId = request.PredecessorTaskId,
            SuccessorTaskId = request.SuccessorTaskId,
            DependencyType = NormalizeDependencyType(request.DependencyType),
            LagDays = request.LagDays,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            CreatedByUserId = _tenantService.UserId,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _context.TaskDependencies.Add(dep);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Ketergantungan tugas berhasil ditambahkan.",
            data = new
            {
                id = dep.Id,
                dep.PredecessorTaskId,
                dep.SuccessorTaskId,
                dep.DependencyType,
                dep.LagDays,
                dep.Notes
            }
        });
    }

    [HttpPut("dependencies/{id:int}")]
    public async Task<IActionResult> UpdateDependency(int id, [FromBody] UpdateTaskDependencyRequest request)
    {
        await EnsureSchemaAsync();
        var (allowed, _, errorResult) = await CheckModuleEnabledAsync();
        if (!allowed) return errorResult!;

        var dep = await _context.TaskDependencies.FirstOrDefaultAsync(d => d.Id == id);
        if (dep == null)
        {
            return NotFound(new { success = false, message = "Data ketergantungan tugas tidak ditemukan." });
        }

        dep.DependencyType = NormalizeDependencyType(request.DependencyType);
        dep.LagDays = request.LagDays;
        dep.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Ketergantungan tugas berhasil diperbarui." });
    }

    [HttpDelete("dependencies/{id:int}")]
    public async Task<IActionResult> DeleteDependency(int id)
    {
        await EnsureSchemaAsync();
        var (allowed, _, errorResult) = await CheckModuleEnabledAsync();
        if (!allowed) return errorResult!;

        var dep = await _context.TaskDependencies.FirstOrDefaultAsync(d => d.Id == id);
        if (dep == null)
        {
            return NotFound(new { success = false, message = "Data ketergantungan tugas tidak ditemukan." });
        }

        _context.TaskDependencies.Remove(dep);
        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Ketergantungan tugas berhasil dihapus." });
    }

    [HttpPut("tasks/{taskId:int}/schedule")]
    public async Task<IActionResult> UpdateTaskScheduleAndAssignee(int taskId, [FromBody] UpdateGanttTaskScheduleRequest request)
    {
        await EnsureSchemaAsync();
        var (allowed, _, errorResult) = await CheckModuleEnabledAsync();
        if (!allowed) return errorResult!;

        var task = await _context.Tasks.FirstOrDefaultAsync(t => t.Id == taskId);
        if (task == null)
        {
            return NotFound(new { success = false, message = "Tugas tidak ditemukan." });
        }

        if (request.StartDate.HasValue) task.StartDate = request.StartDate.Value;
        if (request.DueDate.HasValue) task.DueDate = request.DueDate.Value;
        if (task.StartDate.HasValue && task.DueDate.HasValue && task.DueDate.Value < task.StartDate.Value)
        {
            return BadRequest(new { success = false, message = "Tanggal selesai (Due Date) tidak boleh lebih awal dari tanggal mulai." });
        }
        if (request.Progress.HasValue)
        {
            task.Progress = Math.Clamp(request.Progress.Value, 0, 100);
        }
        if (request.AssignedToUserId != null)
        {
            task.AssignedToUserId = string.IsNullOrWhiteSpace(request.AssignedToUserId) ? null : request.AssignedToUserId.Trim();
        }
        task.UpdatedAt = DateTimeOffset.UtcNow;

        await _context.SaveChangesAsync();
        return Ok(new { success = true, message = "Jadwal / alokasi tugas berhasil diperbarui." });
    }

    [HttpGet("capacity")]
    public async Task<IActionResult> GetTeamCapacity(
        [FromQuery] int? projectId = null,
        [FromQuery] string? skill = null,
        [FromQuery] DateTimeOffset? weekStart = null)
    {
        await EnsureSchemaAsync();
        var (allowed, viewerCompanyId, errorResult) = await CheckModuleEnabledAsync();
        if (!allowed) return errorResult!;

        var anchor = (weekStart ?? DateTimeOffset.UtcNow).UtcDateTime.Date;
        var diffToMonday = ((int)anchor.DayOfWeek + 6) % 7;
        var monday = new DateTimeOffset(anchor.AddDays(-diffToMonday), TimeSpan.Zero);
        var sundayEnd = monday.AddDays(7).AddTicks(-1);
        const double weeklyStandardCapacityHours = 40.0;

        var usersQuery = _context.Users
            .Include(u => u.Company)
            .Include(u => u.Skills)
            .Where(u => u.IsApproved && u.IsActive)
            .AsNoTracking()
            .AsQueryable();

        if (!_tenantService.IsSuperAdmin && viewerCompanyId.HasValue)
        {
            var relSummary = await CompanyRelationshipHelper.GetRelatedCompaniesAsync(_context, viewerCompanyId);
            if (projectId.HasValue)
            {
                var connected = relSummary.AllConnectedCompanyIds;
                usersQuery = usersQuery.Where(u =>
                    u.CompanyId == viewerCompanyId.Value ||
                    (u.CompanyId.HasValue && connected.Contains(u.CompanyId.Value)));
            }
            else
            {
                usersQuery = usersQuery.Where(u => u.CompanyId == viewerCompanyId.Value);
            }
        }

        if (!string.IsNullOrWhiteSpace(skill))
        {
            var skillLower = skill.Trim().ToLower();
            usersQuery = usersQuery.Where(u => u.Skills.Any(s => s.Name.ToLower().Contains(skillLower)));
        }

        var users = await usersQuery.OrderBy(u => u.FullName).ToListAsync();
        var userIds = users.Select(u => u.Id).ToHashSet();

        var tasksQuery = _context.Tasks
            .Include(t => t.Project)
            .AsNoTracking()
            .AsQueryable();

        if (projectId.HasValue)
        {
            tasksQuery = tasksQuery.Where(t => t.ProjectId == projectId.Value);
        }

        var allTasks = await tasksQuery.ToListAsync();
        var weekSessions = await _context.Sessions
            .AsNoTracking()
            .Where(s => userIds.Contains(s.UserId) && s.EndTime != null && s.StartTime >= monday && s.StartTime <= sundayEnd)
            .ToListAsync();

        var memberCapacities = users.Select(u =>
        {
            var memberTasks = allTasks.Where(t => t.AssignedToUserId == u.Id).ToList();
            var activeTasks = memberTasks.Where(t => t.Status != Domain.Enums.TaskStatus.Done).ToList();
            var completedTasks = memberTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Done);

            // Estimate weekly task workload: count overlapping workdays in Mon..Fri (5 days * 8h = 40h)
            double estimatedWeekHours = 0;
            foreach (var t in activeTasks)
            {
                var tStart = (t.StartDate ?? t.CreatedAt).UtcDateTime.Date;
                var tEnd = (t.DueDate ?? (t.StartDate ?? t.CreatedAt).AddDays(2)).UtcDateTime.Date;
                if (tEnd < tStart) tEnd = tStart;

                var totalTaskSpanDays = Math.Max(1, (tEnd - tStart).Days + 1);
                var remainingEffortRatio = Math.Max(0.2, (100 - t.Progress) / 100.0);
                // Baseline 8h per task if single-day, or up to 4h/day across multi-day task
                var baseHoursPerDay = totalTaskSpanDays == 1 ? 8.0 : Math.Min(6.0, Math.Max(2.5, 16.0 / totalTaskSpanDays));

                for (var day = 0; day < 5; day++)
                {
                    var curDay = monday.UtcDateTime.Date.AddDays(day);
                    if (curDay >= tStart && curDay <= tEnd)
                    {
                        estimatedWeekHours += baseHoursPerDay * remainingEffortRatio;
                    }
                }
            }

            // If user has active tasks without overlap in current week (e.g. overdue or open queue), allocate minimum 2h per open active task
            var nonOverlappingActive = activeTasks.Count(t =>
            {
                var tStart = (t.StartDate ?? t.CreatedAt).UtcDateTime.Date;
                var tEnd = (t.DueDate ?? (t.StartDate ?? t.CreatedAt).AddDays(2)).UtcDateTime.Date;
                return tEnd < monday.UtcDateTime.Date;
            });
            estimatedWeekHours += nonOverlappingActive * 2.5;
            estimatedWeekHours = Math.Round(estimatedWeekHours, 1);

            var loggedWeekHours = Math.Round(
                weekSessions.Where(s => s.UserId == u.Id).Sum(s => s.Duration) / 3600.0,
                1);

            var effectiveLoadHours = Math.Max(estimatedWeekHours, loggedWeekHours);
            var utilizationPercent = (int)Math.Round((effectiveLoadHours / weeklyStandardCapacityHours) * 100.0);
            var capacityStatus = utilizationPercent > 100
                ? "Overloaded"
                : utilizationPercent >= 70
                    ? "Optimal"
                    : "Available";

            return new
            {
                userId = u.Id,
                fullName = u.FullName,
                jobTitle = u.JobTitle,
                avatarColor = u.AvatarColor,
                profilePictureUrl = u.ProfilePictureUrl,
                companyName = u.Company?.Name,
                skills = u.Skills
                    .OrderByDescending(s => s.Percentage)
                    .Select(s => new { name = s.Name, percentage = s.Percentage })
                    .ToList(),
                activeTasksCount = activeTasks.Count,
                completedTasksCount = completedTasks,
                overdueTasksCount = activeTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Overdue || (t.DueDate.HasValue && t.DueDate.Value < DateTimeOffset.UtcNow)),
                estimatedWeekHours,
                loggedWeekHours,
                capacityHours = weeklyStandardCapacityHours,
                availableHours = Math.Round(Math.Max(0, weeklyStandardCapacityHours - effectiveLoadHours), 1),
                utilizationPercent,
                capacityStatus,
                activeTasks = activeTasks
                    .OrderBy(t => t.DueDate ?? DateTimeOffset.MaxValue)
                    .Take(8)
                    .Select(t => new
                    {
                        id = t.Id,
                        title = t.Title,
                        projectName = t.Project?.Name,
                        projectColor = t.Project?.Color ?? "#6366F1",
                        priority = t.Priority.ToString(),
                        status = t.Status.ToString(),
                        progress = t.Progress,
                        dueDate = t.DueDate
                    })
                    .ToList()
            };
        }).ToList();

        var unassignedTasks = allTasks
            .Where(t => string.IsNullOrEmpty(t.AssignedToUserId) && t.Status != Domain.Enums.TaskStatus.Done)
            .OrderByDescending(t => t.Priority)
            .ThenBy(t => t.DueDate ?? DateTimeOffset.MaxValue)
            .Select(t => new
            {
                id = t.Id,
                title = t.Title,
                projectId = t.ProjectId,
                projectName = t.Project?.Name ?? "Tanpa Proyek",
                projectColor = t.Project?.Color ?? "#6366F1",
                priority = t.Priority.ToString(),
                status = t.Status.ToString(),
                startDate = t.StartDate ?? t.CreatedAt,
                dueDate = t.DueDate
            })
            .ToList();

        var allDistinctSkills = users
            .SelectMany(u => u.Skills.Select(s => s.Name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(s => s)
            .ToList();

        return Ok(new
        {
            success = true,
            data = new
            {
                weekStart = monday,
                weekEnd = sundayEnd,
                weeklyStandardCapacityHours,
                availableSkills = allDistinctSkills,
                members = memberCapacities,
                unassignedTasks,
                summary = new
                {
                    totalMembers = memberCapacities.Count,
                    overloadedCount = memberCapacities.Count(m => m.capacityStatus == "Overloaded"),
                    optimalCount = memberCapacities.Count(m => m.capacityStatus == "Optimal"),
                    availableCount = memberCapacities.Count(m => m.capacityStatus == "Available"),
                    unassignedTasksCount = unassignedTasks.Count,
                    averageUtilization = memberCapacities.Count > 0
                        ? (int)Math.Round(memberCapacities.Average(m => m.utilizationPercent))
                        : 0
                }
            }
        });
    }

    [HttpGet("export-excel")]
    public async Task<IActionResult> ExportExcel([FromQuery] int? projectId = null)
    {
        await EnsureSchemaAsync();
        var (allowed, viewerCompanyId, errorResult) = await CheckModuleEnabledAsync();
        if (!allowed) return errorResult!;

        var tasksQuery = _context.Tasks
            .Include(t => t.Project)
            .Include(t => t.AssignedToUser)
            .AsNoTracking()
            .AsQueryable();

        if (projectId.HasValue)
        {
            tasksQuery = tasksQuery.Where(t => t.ProjectId == projectId.Value);
        }

        var tasks = await tasksQuery.OrderBy(t => t.StartDate ?? t.CreatedAt).ToListAsync();
        var taskIds = tasks.Select(t => t.Id).ToHashSet();

        var deps = await _context.TaskDependencies
            .Include(d => d.PredecessorTask)
            .Include(d => d.SuccessorTask)
            .AsNoTracking()
            .Where(d => taskIds.Contains(d.PredecessorTaskId) || taskIds.Contains(d.SuccessorTaskId))
            .OrderBy(d => d.Id)
            .ToListAsync();

        var usersQuery = _context.Users
            .Include(u => u.Skills)
            .Where(u => u.IsApproved && u.IsActive)
            .AsNoTracking();
        if (!_tenantService.IsSuperAdmin && viewerCompanyId.HasValue)
        {
            usersQuery = usersQuery.Where(u => u.CompanyId == viewerCompanyId.Value);
        }
        var users = await usersQuery.OrderBy(u => u.FullName).ToListAsync();

        using var wb = new XLWorkbook();

        // Sheet 1: Gantt Schedule
        var wsGantt = wb.Worksheets.Add("Jadwal_Gantt");
        var ganttHeaders = new[] { "Task ID", "Judul Tugas", "Proyek", "Penanggung Jawab", "Status", "Prioritas", "Progress (%)", "Tanggal Mulai", "Tanggal Selesai" };
        for (int i = 0; i < ganttHeaders.Length; i++)
        {
            var cell = wsGantt.Cell(1, i + 1);
            cell.Value = ganttHeaders[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#4F46E5");
            cell.Style.Font.FontColor = XLColor.White;
        }
        for (int r = 0; r < tasks.Count; r++)
        {
            var t = tasks[r];
            var row = r + 2;
            var start = t.StartDate ?? t.CreatedAt;
            var end = t.DueDate ?? start.AddDays(2);
            wsGantt.Cell(row, 1).Value = t.Id;
            wsGantt.Cell(row, 2).Value = t.Title;
            wsGantt.Cell(row, 3).Value = t.Project?.Name ?? "-";
            wsGantt.Cell(row, 4).Value = t.AssignedToUser?.FullName ?? "Belum Ditugaskan";
            wsGantt.Cell(row, 5).Value = t.Status.ToString();
            wsGantt.Cell(row, 6).Value = t.Priority.ToString();
            wsGantt.Cell(row, 7).Value = t.Progress;
            wsGantt.Cell(row, 8).Value = start.ToString("yyyy-MM-dd");
            wsGantt.Cell(row, 9).Value = end.ToString("yyyy-MM-dd");
        }
        wsGantt.Columns().AdjustToContents();

        // Sheet 2: Task Dependencies (Compatible with Import!)
        var wsDeps = wb.Worksheets.Add("Task_Dependencies");
        var depHeaders = new[] { "PredecessorTaskId", "PredecessorTitle", "SuccessorTaskId", "SuccessorTitle", "DependencyType", "LagDays", "Notes" };
        for (int i = 0; i < depHeaders.Length; i++)
        {
            var cell = wsDeps.Cell(1, i + 1);
            cell.Value = depHeaders[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0EA5E9");
            cell.Style.Font.FontColor = XLColor.White;
        }
        for (int r = 0; r < deps.Count; r++)
        {
            var d = deps[r];
            var row = r + 2;
            wsDeps.Cell(row, 1).Value = d.PredecessorTaskId;
            wsDeps.Cell(row, 2).Value = d.PredecessorTask?.Title ?? "";
            wsDeps.Cell(row, 3).Value = d.SuccessorTaskId;
            wsDeps.Cell(row, 4).Value = d.SuccessorTask?.Title ?? "";
            wsDeps.Cell(row, 5).Value = d.DependencyType;
            wsDeps.Cell(row, 6).Value = d.LagDays;
            wsDeps.Cell(row, 7).Value = d.Notes ?? "";
        }
        wsDeps.Columns().AdjustToContents();

        // Sheet 3: Team Workload Summary
        var wsCap = wb.Worksheets.Add("Kapasitas_Tim");
        var capHeaders = new[] { "Nama Anggota", "Jabatan", "Skill Utama", "Tugas Aktif", "Tugas Selesai", "Kapasitas Mingguan (Jam)" };
        for (int i = 0; i < capHeaders.Length; i++)
        {
            var cell = wsCap.Cell(1, i + 1);
            cell.Value = capHeaders[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#10B981");
            cell.Style.Font.FontColor = XLColor.White;
        }
        for (int r = 0; r < users.Count; r++)
        {
            var u = users[r];
            var row = r + 2;
            var uTasks = tasks.Where(t => t.AssignedToUserId == u.Id).ToList();
            wsCap.Cell(row, 1).Value = u.FullName;
            wsCap.Cell(row, 2).Value = u.JobTitle;
            wsCap.Cell(row, 3).Value = string.Join(", ", u.Skills.OrderByDescending(s => s.Percentage).Select(s => $"{s.Name} ({s.Percentage}%)"));
            wsCap.Cell(row, 4).Value = uTasks.Count(t => t.Status != Domain.Enums.TaskStatus.Done);
            wsCap.Cell(row, 5).Value = uTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Done);
            wsCap.Cell(row, 6).Value = 40;
        }
        wsCap.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        var fileName = $"Gantt_Workload_Planner_{DateTimeOffset.UtcNow:yyyyMMdd_HHmm}.xlsx";
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    [HttpGet("import-template")]
    public async Task<IActionResult> DownloadImportTemplate()
    {
        await EnsureSchemaAsync();
        var (allowed, _, errorResult) = await CheckModuleEnabledAsync();
        if (!allowed) return errorResult!;

        var sampleTasks = await _context.Tasks
            .Include(t => t.Project)
            .AsNoTracking()
            .OrderByDescending(t => t.Id)
            .Take(50)
            .ToListAsync();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Task_Dependencies");
        var headers = new[] { "PredecessorTaskId", "PredecessorTitle", "SuccessorTaskId", "SuccessorTitle", "DependencyType", "LagDays", "Notes" };
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#4F46E5");
            cell.Style.Font.FontColor = XLColor.White;
        }

        if (sampleTasks.Count >= 2)
        {
            ws.Cell(2, 1).Value = sampleTasks[1].Id;
            ws.Cell(2, 2).Value = sampleTasks[1].Title;
            ws.Cell(2, 3).Value = sampleTasks[0].Id;
            ws.Cell(2, 4).Value = sampleTasks[0].Title;
            ws.Cell(2, 5).Value = "FinishToStart";
            ws.Cell(2, 6).Value = 0;
            ws.Cell(2, 7).Value = "Contoh ketergantungan tugas (FS)";
        }
        ws.Columns().AdjustToContents();

        var wsRef = wb.Worksheets.Add("Referensi_Task_ID");
        wsRef.Cell(1, 1).Value = "Task ID";
        wsRef.Cell(1, 2).Value = "Judul Tugas";
        wsRef.Cell(1, 3).Value = "Proyek";
        wsRef.Row(1).Style.Font.Bold = true;
        for (int i = 0; i < sampleTasks.Count; i++)
        {
            wsRef.Cell(i + 2, 1).Value = sampleTasks[i].Id;
            wsRef.Cell(i + 2, 2).Value = sampleTasks[i].Title;
            wsRef.Cell(i + 2, 3).Value = sampleTasks[i].Project?.Name ?? "-";
        }
        wsRef.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Template_Import_Task_Dependencies.xlsx");
    }

    [HttpPost("import-excel")]
    public async Task<IActionResult> ImportExcel(IFormFile? file)
    {
        await EnsureSchemaAsync();
        var (allowed, viewerCompanyId, errorResult) = await CheckModuleEnabledAsync();
        if (!allowed) return errorResult!;

        if (file == null || file.Length == 0)
        {
            return BadRequest(new { success = false, message = "Berkas Excel (.xlsx) wajib diunggah." });
        }

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream);
        stream.Position = 0;

        using var wb = new XLWorkbook(stream);
        var ws = wb.Worksheets.FirstOrDefault(w => w.Name.Contains("Dependenc", StringComparison.OrdinalIgnoreCase))
                 ?? wb.Worksheets.First();

        var accessibleTasks = await _context.Tasks.AsNoTracking().ToListAsync();
        var taskById = accessibleTasks.ToDictionary(t => t.Id);
        var taskByTitle = accessibleTasks
            .GroupBy(t => t.Title.Trim().ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.First());

        var existingDeps = await _context.TaskDependencies.AsNoTracking().ToListAsync();
        var edgeSet = existingDeps.Select(d => (d.PredecessorTaskId, d.SuccessorTaskId)).ToList();

        int totalRows = 0;
        int successRows = 0;
        int failedRows = 0;
        var errors = new List<string>();

        var lastRow = ws.LastRowUsed()?.RowNumber() ?? 1;
        for (int r = 2; r <= lastRow; r++)
        {
            var row = ws.Row(r);
            if (row.IsEmpty()) continue;
            totalRows++;

            WorkTask? pred = null;
            WorkTask? succ = null;

            if (int.TryParse(row.Cell(1).GetString().Trim(), out var predId) && taskById.TryGetValue(predId, out var pById))
            {
                pred = pById;
            }
            else
            {
                var pTitle = row.Cell(2).GetString().Trim().ToLowerInvariant();
                if (!string.IsNullOrEmpty(pTitle) && taskByTitle.TryGetValue(pTitle, out var pByTitle)) pred = pByTitle;
            }

            if (int.TryParse(row.Cell(3).GetString().Trim(), out var succId) && taskById.TryGetValue(succId, out var sById))
            {
                succ = sById;
            }
            else
            {
                var sTitle = row.Cell(4).GetString().Trim().ToLowerInvariant();
                if (!string.IsNullOrEmpty(sTitle) && taskByTitle.TryGetValue(sTitle, out var sByTitle)) succ = sByTitle;
            }

            if (pred == null || succ == null)
            {
                failedRows++;
                errors.Add($"Baris {r}: Tugas pendahulu atau penerus tidak ditemukan.");
                continue;
            }

            if (pred.Id == succ.Id)
            {
                failedRows++;
                errors.Add($"Baris {r}: Tugas #{pred.Id} tidak dapat bergantung pada dirinya sendiri.");
                continue;
            }

            if (edgeSet.Any(e => e.PredecessorTaskId == pred.Id && e.SuccessorTaskId == succ.Id))
            {
                // Skip duplicate silently as idempotent update
                successRows++;
                continue;
            }

            if (WouldCreateCycle(pred.Id, succ.Id, edgeSet))
            {
                failedRows++;
                errors.Add($"Baris {r}: Terdeteksi circular dependency antara #{pred.Id} dan #{succ.Id}.");
                continue;
            }

            var depType = NormalizeDependencyType(row.Cell(5).GetString());
            int.TryParse(row.Cell(6).GetString().Trim(), out var lagDays);
            var notes = row.Cell(7).GetString().Trim();

            var dep = new TaskDependency
            {
                CompanyId = succ.CompanyId ?? pred.CompanyId ?? viewerCompanyId ?? 4,
                ProjectId = succ.ProjectId ?? pred.ProjectId,
                PredecessorTaskId = pred.Id,
                SuccessorTaskId = succ.Id,
                DependencyType = depType,
                LagDays = lagDays,
                Notes = string.IsNullOrWhiteSpace(notes) ? null : notes,
                CreatedByUserId = _tenantService.UserId,
                CreatedAt = DateTimeOffset.UtcNow
            };

            _context.TaskDependencies.Add(dep);
            edgeSet.Add((pred.Id, succ.Id));
            successRows++;
        }

        _context.ImportLogs.Add(new ImportLog
        {
            FileName = file.FileName,
            TotalRows = totalRows,
            SuccessRows = successRows,
            FailedRows = failedRows,
            Errors = errors.Count > 0 ? string.Join("; ", errors.Take(15)) : null,
            ImportedAt = DateTimeOffset.UtcNow,
            ImportedBy = _tenantService.UserId
        });

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Impor ketergantungan selesai: {successRows} berhasil, {failedRows} gagal dari {totalRows} baris.",
            data = new { totalRows, successRows, failedRows, errors }
        });
    }
}
