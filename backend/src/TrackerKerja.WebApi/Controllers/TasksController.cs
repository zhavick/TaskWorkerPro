using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Domain.Enums;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;

namespace TrackerKerja.WebApi.Controllers;

[ApiController]
[Route("api/tasks")]
[Authorize]
public class TasksController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _tenantService;
    private readonly ITaskExcelImportService _excelImportService;
    private readonly IExcelExportService _excelExportService;
    private readonly INotificationService? _notificationService;

    public TasksController(
        AppDbContext context,
        ICurrentTenantService tenantService,
        ITaskExcelImportService? excelImportService = null,
        IExcelExportService? excelExportService = null,
        INotificationService? notificationService = null)
    {
        _context = context;
        _tenantService = tenantService;
        _excelImportService = excelImportService ?? new TaskExcelImportService(context);
        _excelExportService = excelExportService ?? new ClosedXmlExportService(context);
        _notificationService = notificationService;
    }

    [HttpGet]
    public async Task<IActionResult> GetTasks(
        [FromQuery] int? projectId = null,
        [FromQuery] Domain.Enums.TaskStatus? status = null,
        [FromQuery] TaskPriority? priority = null,
        [FromQuery] string? milestone = null,
        [FromQuery] string? assignedToUserId = null,
        [FromQuery] int? parentTaskId = null,
        [FromQuery] string? search = null,
        [FromQuery] string? filter = null,
        [FromQuery] DateTimeOffset? startDate = null,
        [FromQuery] DateTimeOffset? endDate = null,
        [FromQuery] bool? allHierarchies = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortOrder = null,
        [FromQuery] string? dateFilter = null,
        [FromQuery] int? page = null,
        [FromQuery] int? pageSize = null)
    {
        var query = _context.Tasks
            .Include(t => t.Project)
            .Include(t => t.Category)
            .Include(t => t.AssignedToUser)
            .Include(t => t.CreatedByUser)
            .Include(t => t.Subtasks)
            .Include(t => t.Sessions)
            .AsNoTracking()
            .AsQueryable();

        if (!_tenantService.IsSuperAdmin && _tenantService.CompanyId.HasValue)
        {
            var myCompId = _tenantService.CompanyId.Value;
            query = query.Where(t =>
                t.CompanyId == myCompId ||
                (t.Project != null && (
                    t.Project.CompanyId == myCompId ||
                    (t.Project.IsSharedWithClient && t.Project.ClientCompanyId == myCompId) ||
                    t.Project.SharedCompanies.Any(sc => sc.CompanyId == myCompId))));
        }

        // RBAC Scoping (User Requirement 4): Show all company tasks; only filter by user if filter == "mine"
        if (string.Equals(filter, "mine", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(_tenantService.UserId))
        {
            query = query.Where(t => t.AssignedToUserId == _tenantService.UserId);
        }

        if (projectId.HasValue)
        {
            if (projectId.Value <= 0)
                query = query.Where(t => t.ProjectId == null);
            else
                query = query.Where(t => t.ProjectId == projectId.Value);
        }
        if (status.HasValue) query = query.Where(t => t.Status == status.Value);
        if (priority.HasValue) query = query.Where(t => t.Priority == priority.Value);
        if (!string.IsNullOrWhiteSpace(milestone)) query = query.Where(t => t.Milestone == milestone);
        if (!string.IsNullOrWhiteSpace(assignedToUserId)) query = query.Where(t => t.AssignedToUserId == assignedToUserId);

        if (allHierarchies == true)
        {
            // Do not restrict ParentTaskId
        }
        else if (parentTaskId.HasValue)
        {
            query = query.Where(t => t.ParentTaskId == parentTaskId.Value);
        }
        else
        {
            // Default: get root tasks (ParentTaskId == null) unless specifically queried
            query = query.Where(t => t.ParentTaskId == null);
        }

        if (startDate.HasValue)
        {
            query = query.Where(t => (t.DueDate.HasValue && t.DueDate.Value >= startDate.Value) ||
                                     (t.StartDate.HasValue && t.StartDate.Value >= startDate.Value));
        }

        if (endDate.HasValue)
        {
            query = query.Where(t => (t.DueDate.HasValue && t.DueDate.Value <= endDate.Value) ||
                                     (t.StartDate.HasValue && t.StartDate.Value <= endDate.Value));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchLower = search.Trim().ToLower();
            query = query.Where(t => t.Title.ToLower().Contains(searchLower) ||
                                     (t.Description != null && t.Description.ToLower().Contains(searchLower)) ||
                                     (t.Project != null && t.Project.Name.ToLower().Contains(searchLower)));
        }

        if (!string.IsNullOrWhiteSpace(dateFilter))
        {
            var df = dateFilter.Trim().ToLower();
            var nowFilter = DateTimeOffset.UtcNow;
            var tStart = new DateTimeOffset(nowFilter.Year, nowFilter.Month, nowFilter.Day, 0, 0, 0, TimeSpan.Zero);
            var tEnd = tStart.AddDays(1).AddTicks(-1);

            if (df == "today" || df == "hari-ini")
            {
                query = query.Where(t => (t.DueDate.HasValue && t.DueDate.Value >= tStart && t.DueDate.Value <= tEnd) ||
                                         (t.StartDate.HasValue && t.StartDate.Value >= tStart && t.StartDate.Value <= tEnd) ||
                                         (t.CreatedAt >= tStart && t.CreatedAt <= tEnd));
            }
            else if (df == "this-week" || df == "minggu-ini")
            {
                var diff = (int)tStart.DayOfWeek == 0 ? 6 : (int)tStart.DayOfWeek - 1;
                var weekStart = tStart.AddDays(-diff);
                var weekEnd = weekStart.AddDays(7).AddTicks(-1);
                query = query.Where(t => (t.DueDate.HasValue && t.DueDate.Value >= weekStart && t.DueDate.Value <= weekEnd) ||
                                         (t.StartDate.HasValue && t.StartDate.Value >= weekStart && t.StartDate.Value <= weekEnd));
            }
        }

        // Column Sorting: Prioritaskan pengurutan berdasarkan tanggal hari ini / sekarang
        var nowUtc = DateTimeOffset.UtcNow;
        var todayStart = new DateTimeOffset(nowUtc.Year, nowUtc.Month, nowUtc.Day, 0, 0, 0, TimeSpan.Zero);
        var todayEnd = todayStart.AddDays(1).AddTicks(-1);

        var isAsc = string.Equals(sortOrder, "asc", StringComparison.OrdinalIgnoreCase);
        query = (sortBy?.ToLower()) switch
        {
            "title" => isAsc ? query.OrderBy(t => t.Title) : query.OrderByDescending(t => t.Title),
            "project" => isAsc ? query.OrderBy(t => t.Project != null ? t.Project.Name : "") : query.OrderByDescending(t => t.Project != null ? t.Project.Name : ""),
            "priority" => isAsc ? query.OrderBy(t => t.Priority) : query.OrderByDescending(t => t.Priority),
            "status" => isAsc ? query.OrderBy(t => t.Status) : query.OrderByDescending(t => t.Status),
            "progress" => isAsc ? query.OrderBy(t => t.Progress) : query.OrderByDescending(t => t.Progress),
            "today" or "now" or "currentdate" =>
                isAsc
                    ? query.OrderBy(t => (t.DueDate.HasValue && t.DueDate.Value >= todayStart && t.DueDate.Value <= todayEnd) ? 0 :
                                         (t.StartDate.HasValue && t.StartDate.Value >= todayStart && t.StartDate.Value <= todayEnd) ? 0 :
                                         (t.DueDate.HasValue && t.DueDate.Value > todayEnd) ? 1 :
                                         (t.DueDate.HasValue && t.DueDate.Value < todayStart) ? 2 : 3)
                           .ThenBy(t => t.DueDate ?? t.CreatedAt)
                    : query.OrderBy(t => (t.DueDate.HasValue && t.DueDate.Value >= todayStart && t.DueDate.Value <= todayEnd) ? 0 :
                                         (t.StartDate.HasValue && t.StartDate.Value >= todayStart && t.StartDate.Value <= todayEnd) ? 0 :
                                         (t.DueDate.HasValue && t.DueDate.Value > todayEnd) ? 1 :
                                         (t.DueDate.HasValue && t.DueDate.Value < todayStart) ? 2 : 3)
                           .ThenByDescending(t => t.DueDate ?? t.CreatedAt),
            "duedate" => isAsc ? query.OrderBy(t => t.DueDate) : query.OrderByDescending(t => t.DueDate),
            _ => isAsc ? query.OrderBy(t => t.CreatedAt) : query.OrderByDescending(t => t.CreatedAt)
        };

        var totalCount = await query.CountAsync();

        List<WorkTask> tasks;
        int currentPage = 1;
        int currentPageSize = totalCount;
        int totalPages = 1;

        if (page.HasValue && page.Value > 0)
        {
            currentPage = page.Value;
            currentPageSize = pageSize.HasValue && pageSize.Value > 0 ? Math.Clamp(pageSize.Value, 1, 500) : 20;
            totalPages = (int)Math.Ceiling(totalCount / (double)currentPageSize);
            tasks = await query.Skip((currentPage - 1) * currentPageSize).Take(currentPageSize).ToListAsync();
        }
        else
        {
            tasks = await query.ToListAsync();
            currentPageSize = tasks.Count > 0 ? tasks.Count : 20;
        }

        var result = tasks.Select(MapToItemDto).ToList();

        return Ok(new
        {
            success = true,
            data = result,
            totalCount,
            page = currentPage,
            pageSize = currentPageSize,
            totalPages
        });
    }

    [HttpGet("kanban")]
    public async Task<IActionResult> GetKanbanTasks(
        [FromQuery] int? companyId = null,
        [FromQuery] int? projectId = null,
        [FromQuery] TaskPriority? priority = null,
        [FromQuery] string? search = null,
        [FromQuery] string? filter = null,
        [FromQuery] string? assignedToUserId = null,
        [FromQuery] int? categoryId = null,
        [FromQuery] string? milestone = null,
        [FromQuery] int? month = null,
        [FromQuery] int? year = null,
        [FromQuery] DateTimeOffset? doneStartDate = null,
        [FromQuery] DateTimeOffset? doneEndDate = null,
        [FromQuery] DateTimeOffset? startDate = null,
        [FromQuery] DateTimeOffset? endDate = null,
        [FromQuery] bool includeSubtasks = false)
    {
        var query = _context.Tasks
            .Include(t => t.Project)
            .Include(t => t.Category)
            .Include(t => t.AssignedToUser)
            .Include(t => t.CreatedByUser)
            .Include(t => t.Subtasks)
            .Include(t => t.Sessions)
            .AsNoTracking();

        if (companyId.HasValue)
        {
            query = query.Where(t => t.CompanyId == companyId.Value);
        }

        if (!includeSubtasks)
        {
            query = query.Where(t => t.ParentTaskId == null);
        }

        if (!_tenantService.IsSuperAdmin && _tenantService.CompanyId.HasValue)
        {
            var myCompId = _tenantService.CompanyId.Value;
            query = query.Where(t =>
                t.CompanyId == myCompId ||
                (t.Project != null && (
                    t.Project.CompanyId == myCompId ||
                    (t.Project.IsSharedWithClient && t.Project.ClientCompanyId == myCompId) ||
                    t.Project.SharedCompanies.Any(sc => sc.CompanyId == myCompId))));
        }

        // RBAC Scoping (User Requirement 4): Show all company tasks; only filter by user if filter == "mine"
        if (string.Equals(filter, "mine", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(_tenantService.UserId))
        {
            query = query.Where(t => t.AssignedToUserId == _tenantService.UserId);
        }
        else if (!string.IsNullOrEmpty(assignedToUserId))
        {
            query = query.Where(t => t.AssignedToUserId == assignedToUserId);
        }

        if (projectId.HasValue)
        {
            if (projectId.Value <= 0)
                query = query.Where(t => t.ProjectId == null);
            else
                query = query.Where(t => t.ProjectId == projectId.Value);
        }
        if (priority.HasValue) query = query.Where(t => t.Priority == priority.Value);
        if (categoryId.HasValue) query = query.Where(t => t.CategoryId == categoryId.Value);
        if (!string.IsNullOrWhiteSpace(milestone)) query = query.Where(t => t.Milestone == milestone);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(t => t.Title.ToLower().Contains(s) ||
                                     (t.Description != null && t.Description.ToLower().Contains(s)) ||
                                     (t.Project != null && t.Project.Name.ToLower().Contains(s)));
        }

        // Done status filter: Only filter by date if explicitly requested (month, custom range, or dates)
        DateTimeOffset? rangeStart = doneStartDate ?? startDate;
        DateTimeOffset? rangeEnd = doneEndDate ?? endDate;

        if (month.HasValue && month.Value >= 1 && month.Value <= 12)
        {
            var targetYear = (year.HasValue && year.Value >= 2000 && year.Value <= 2100) ? year.Value : DateTime.UtcNow.Year;
            rangeStart = new DateTimeOffset(targetYear, month.Value, 1, 0, 0, 0, TimeSpan.Zero);
            rangeEnd = rangeStart.Value.AddMonths(1).AddTicks(-1);
        }

        if (rangeStart.HasValue || rangeEnd.HasValue)
        {
            var rStart = rangeStart ?? DateTimeOffset.MinValue;
            var rEnd = rangeEnd ?? DateTimeOffset.MaxValue;

            // Filter Done tasks to the selected period/range, while keeping active tasks (Todo, InProgress, Review, Overdue) visible
            query = query.Where(t =>
                t.Status != Domain.Enums.TaskStatus.Done ||
                (t.DueDate.HasValue && t.DueDate.Value >= rStart && t.DueDate.Value <= rEnd) ||
                (t.StartDate.HasValue && t.StartDate.Value >= rStart && t.StartDate.Value <= rEnd) ||
                (t.UpdatedAt >= rStart && t.UpdatedAt <= rEnd) ||
                (t.CreatedAt >= rStart && t.CreatedAt <= rEnd)
            );
        }

        var tasks = await query.OrderByDescending(t => t.CreatedAt).ToListAsync();

        var dtoList = tasks.Select(MapToItemDto).ToList();

        // Strict status grouping ("munculkan data di kanban berdasarkan status")
        var kanban = new
        {
            Todo = dtoList.Where(t => t.Status == Domain.Enums.TaskStatus.Todo).ToList(),
            InProgress = dtoList.Where(t => t.Status == Domain.Enums.TaskStatus.InProgress).ToList(),
            Review = dtoList.Where(t => t.Status == Domain.Enums.TaskStatus.Review).ToList(),
            Done = dtoList.Where(t => t.Status == Domain.Enums.TaskStatus.Done).ToList(),
            Overdue = dtoList.Where(t => t.Status == Domain.Enums.TaskStatus.Overdue).ToList()
        };

        return Ok(new { success = true, data = kanban });
    }

    [HttpGet("duplicates")]
    public async Task<IActionResult> GetDuplicateTasks(
        [FromQuery] int? projectId = null,
        [FromQuery] string? filter = null,
        [FromQuery] string? matchMode = "exact")
    {
        var summary = await BuildDuplicateTasksSummaryAsync(projectId, filter, matchMode);
        return Ok(new { success = true, data = summary });
    }

    [HttpPost("duplicates/cleanup")]
    public async Task<IActionResult> CleanupDuplicateTasks([FromBody] CleanupDuplicateTasksRequest? request = null)
    {
        var summary = await BuildDuplicateTasksSummaryAsync(null, null, "exact");
        if (summary.TotalRedundantTasks == 0)
        {
            return Ok(new
            {
                success = true,
                message = "Tidak ditemukan tugas duplikat untuk dibersihkan.",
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

        var tasksToDelete = await _context.Tasks
            .Where(t => redundantIdsToDelete.Contains(t.Id))
            .ToListAsync();

        // Pastikan izin modifikasi berlaku untuk non-admin
        var modifiableTasks = tasksToDelete.Where(CanUserModifyTask).ToList();
        if (modifiableTasks.Count == 0)
        {
            return StatusCode(403, new
            {
                success = false,
                message = "Anda tidak memiliki izin untuk menghapus tugas duplikat terpilih."
            });
        }

        var allowedIds = modifiableTasks.Select(t => t.Id).ToHashSet();

        foreach (var (dupId, primaryId) in remappingMap)
        {
            if (!allowedIds.Contains(dupId)) continue;

            var sessions = await _context.Sessions.Where(s => s.TaskId == dupId).ToListAsync();
            foreach (var s in sessions) s.TaskId = primaryId;

            var notes = await _context.Notes.Where(n => n.TaskId == dupId).ToListAsync();
            foreach (var n in notes) n.TaskId = primaryId;

            var subtasks = await _context.Tasks.Where(t => t.ParentTaskId == dupId).ToListAsync();
            foreach (var sub in subtasks) sub.ParentTaskId = primaryId;
        }

        _context.Tasks.RemoveRange(modifiableTasks);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Berhasil membersihkan {modifiableTasks.Count} tugas duplikat. Data asli dipertahankan dan sesi/catatan terkait telah dialihkan.",
            deletedCount = modifiableTasks.Count,
            cleanedTaskIds = modifiableTasks.Select(t => t.Id).ToList()
        });
    }

    private async Task<DuplicateTasksSummaryDto> BuildDuplicateTasksSummaryAsync(
        int? projectId,
        string? filter,
        string? matchMode)
    {
        var tasksQuery = _context.Tasks
            .Include(t => t.Project)
            .Include(t => t.AssignedToUser)
            .AsNoTracking()
            .Where(t => t.ParentTaskId == null)
            .AsQueryable();

        if (!_tenantService.IsSuperAdmin && _tenantService.CompanyId.HasValue)
        {
            tasksQuery = tasksQuery.Where(t => t.CompanyId == _tenantService.CompanyId.Value);
        }

        if (string.Equals(filter, "mine", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(_tenantService.UserId))
        {
            tasksQuery = tasksQuery.Where(t => t.AssignedToUserId == _tenantService.UserId);
        }

        if (projectId.HasValue)
        {
            if (projectId.Value <= 0)
                tasksQuery = tasksQuery.Where(t => t.ProjectId == null);
            else
                tasksQuery = tasksQuery.Where(t => t.ProjectId == projectId.Value);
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

        var isTitleOnly = string.Equals(matchMode, "title", StringComparison.OrdinalIgnoreCase);

        var grouped = isTitleOnly
            ? allTasks
                .Where(t => !string.IsNullOrWhiteSpace(t.Title))
                .GroupBy(t => $"{t.CompanyId ?? 0}__TITLE__{t.Title.ToLowerInvariant()}")
                .Where(g => g.Count() > 1)
                .ToList()
            : allTasks
                .Where(t => !string.IsNullOrWhiteSpace(t.Title))
                .GroupBy(t => $"{t.CompanyId ?? 0}_{t.ProjectId ?? 0}_{t.AssignedToUserId ?? string.Empty}_{t.Title.ToLowerInvariant()}")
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
                GroupKey: g.Key,
                Title: primary.Title,
                ProjectId: primary.ProjectId == 0 ? null : primary.ProjectId,
                ProjectName: isTitleOnly
                    ? string.Join(", ", ordered.Select(x => x.ProjectName).Distinct())
                    : primary.ProjectName,
                AssignedToUserId: string.IsNullOrEmpty(primary.AssignedToUserId) ? null : primary.AssignedToUserId,
                AssignedToUserName: isTitleOnly
                    ? string.Join(", ", ordered.Select(x => x.AssignedToUserName).Distinct())
                    : primary.AssignedToUserName,
                TotalCopies: ordered.Count,
                RedundantCopiesCount: duplicates.Count,
                PrimaryTask: primaryDto,
                DuplicateCopies: dupDtos
            ));
        }

        return new DuplicateTasksSummaryDto(
            TotalDuplicateGroups: groupDtos.Count,
            TotalRedundantTasks: totalRedundant,
            Groups: groupDtos.OrderByDescending(g => g.TotalCopies).ThenBy(g => g.Title).ToList()
        );
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(
        [FromQuery] int? projectId = null,
        [FromQuery] string? assignedToUserId = null)
    {
        var query = _context.Tasks.AsNoTracking().AsQueryable();

        // RBAC Scoping
        if (!_tenantService.IsAdmin && !string.IsNullOrEmpty(_tenantService.UserId))
        {
            query = query.Where(t => t.AssignedToUserId == _tenantService.UserId);
        }
        else if (!string.IsNullOrEmpty(assignedToUserId))
        {
            query = query.Where(t => t.AssignedToUserId == assignedToUserId);
        }

        if (projectId.HasValue)
        {
            if (projectId.Value <= 0)
                query = query.Where(t => t.ProjectId == null);
            else
                query = query.Where(t => t.ProjectId == projectId.Value);
        }

        var now = DateTimeOffset.UtcNow;
        var total = await query.CountAsync();
        var todo = await query.CountAsync(t => t.Status == Domain.Enums.TaskStatus.Todo);
        var inProgress = await query.CountAsync(t => t.Status == Domain.Enums.TaskStatus.InProgress);
        var review = await query.CountAsync(t => t.Status == Domain.Enums.TaskStatus.Review);
        var done = await query.CountAsync(t => t.Status == Domain.Enums.TaskStatus.Done);
        var overdue = await query.CountAsync(t => t.Status == Domain.Enums.TaskStatus.Overdue || (t.DueDate.HasValue && t.DueDate.Value < now && t.Status != Domain.Enums.TaskStatus.Done));

        return Ok(new
        {
            success = true,
            data = new
            {
                total,
                todo,
                inProgress,
                review,
                done,
                overdue
            }
        });
    }

    [HttpGet("project-chart")]
    public async Task<IActionResult> GetProjectChart([FromQuery] string? filter = null)
    {
        var query = _context.Tasks
            .Include(t => t.Project)
            .AsNoTracking()
            .AsQueryable();

        // RBAC / Multi-tenant scoping
        if (string.Equals(filter, "mine", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(_tenantService.UserId))
        {
            query = query.Where(t => t.AssignedToUserId == _tenantService.UserId);
        }
        else if (!_tenantService.IsSuperAdmin && _tenantService.CompanyId.HasValue)
        {
            var myCompId = _tenantService.CompanyId.Value;
            query = query.Where(t => t.CompanyId == myCompId ||
                                     (t.Project != null && (
                                         t.Project.CompanyId == myCompId ||
                                         (t.Project.IsSharedWithClient && t.Project.ClientCompanyId == myCompId) ||
                                         t.Project.SharedCompanies.Any(sc => sc.CompanyId == myCompId))));
        }

        var allTasks = await query.ToListAsync();
        var now = DateTimeOffset.UtcNow;

        var projectChart = allTasks
            .GroupBy(t => t.Project != null ? t.Project.Name : "Tanpa Proyek")
            .Select(g =>
            {
                var sample = g.First();
                var total = g.Count();
                var done = g.Count(t => t.Status == Domain.Enums.TaskStatus.Done);
                var inProgress = g.Count(t => t.Status == Domain.Enums.TaskStatus.InProgress);
                var todo = g.Count(t => t.Status == Domain.Enums.TaskStatus.Todo);
                var review = g.Count(t => t.Status == Domain.Enums.TaskStatus.Review);
                var overdue = g.Count(t => t.Status == Domain.Enums.TaskStatus.Overdue ||
                                           (t.DueDate.HasValue && t.DueDate.Value < now && t.Status != Domain.Enums.TaskStatus.Done));
                var completionRate = total > 0 ? Math.Round((double)done / total * 100, 1) : 0.0;

                return new
                {
                    projectId = sample.ProjectId,
                    projectName = g.Key,
                    projectColor = sample.Project?.Color ?? "#6366F1",
                    totalTasks = total,
                    doneTasks = done,
                    inProgressTasks = inProgress,
                    todoTasks = todo,
                    reviewTasks = review,
                    overdueTasks = overdue,
                    completionRate
                };
            })
            .OrderByDescending(p => p.totalTasks)
            .ToList();

        return Ok(new
        {
            success = true,
            data = projectChart,
            totalProjects = projectChart.Count,
            totalTasks = allTasks.Count
        });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetTaskById(int id)
    {
        var task = await _context.Tasks
            .Include(t => t.Project)
            .Include(t => t.Category)
            .Include(t => t.AssignedToUser)
            .Include(t => t.CreatedByUser)
            .Include(t => t.Subtasks).ThenInclude(s => s.AssignedToUser)
            .Include(t => t.Sessions).ThenInclude(s => s.User)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task == null)
        {
            return NotFound(new { success = false, message = "Tugas tidak ditemukan." });
        }

        var itemDto = MapToItemDto(task);
        var subtasks = task.Subtasks.Select(s => new SubtaskDto(
            s.Id,
            s.Title,
            s.Status,
            s.Priority,
            s.Progress,
            s.AssignedToUserId,
            s.AssignedToUser?.FullName,
            s.DueDate,
            s.CreatedAt
        )).ToList();

        var sessions = task.Sessions.OrderByDescending(s => s.StartTime).Select(s => new TaskSessionDto(
            s.Id,
            s.UserId,
            s.User?.FullName ?? "Unknown",
            s.StartTime,
            s.EndTime,
            s.Duration,
            s.Notes,
            s.CreatedAt
        )).ToList();

        var detail = new TaskDetailDto(itemDto, subtasks, sessions);

        return Ok(new { success = true, data = detail });
    }

    [HttpPost]
    public async Task<IActionResult> CreateTask([FromBody] CreateTaskRequest request)
    {
        var targetCompanyId = _tenantService.CompanyId ?? 1;
        var cleanTitle = request.Title.Trim();
        var assignedUserId = string.IsNullOrWhiteSpace(request.AssignedToUserId) ? null : request.AssignedToUserId.Trim();

        Project? selectedProject = null;
        if (request.ProjectId.HasValue)
        {
            selectedProject = await _context.Projects
                .Include(p => p.SharedCompanies)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == request.ProjectId.Value);
            if (selectedProject != null && !TrackerKerja.Infrastructure.Services.CompanyRelationshipHelper.IsProjectSharedWithCompany(selectedProject, targetCompanyId))
            {
                return BadRequest(new { success = false, message = "Proyek yang dipilih bukan bagian dari perusahaan atau proyek shared perusahaan ini." });
            }
        }

        if (!string.IsNullOrWhiteSpace(assignedUserId))
        {
            var assignedUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == assignedUserId);
            if (assignedUser != null && assignedUser.CompanyId.HasValue && assignedUser.CompanyId.Value != targetCompanyId)
            {
                bool allowedViaSharedProject = selectedProject != null &&
                    TrackerKerja.Infrastructure.Services.CompanyRelationshipHelper.IsProjectSharedWithCompany(selectedProject, assignedUser.CompanyId.Value);
                if (!allowedViaSharedProject)
                {
                    return BadRequest(new { success = false, message = "Anggota yang ditugaskan bukan bagian dari perusahaan ini." });
                }
            }
        }

        // Aturan: Judul tugas yang sama diizinkan jika member berbeda. Jika member sama, tidak diizinkan duplikasi tugas.
        var isDuplicateForSameMember = await _context.Tasks.AnyAsync(t =>
            (t.CompanyId == targetCompanyId || t.CompanyId == null) &&
            t.Title.Trim().ToLower() == cleanTitle.ToLower() &&
            t.AssignedToUserId == assignedUserId &&
            (!request.ProjectId.HasValue || t.ProjectId == request.ProjectId));

        if (isDuplicateForSameMember)
        {
            var picName = !string.IsNullOrEmpty(assignedUserId)
                ? (await _context.Users.Where(u => u.Id == assignedUserId).Select(u => u.FullName).FirstOrDefaultAsync()) ?? "anggota terpilih"
                : "status Belum Ditugaskan (Unassigned)";

            return BadRequest(new
            {
                success = false,
                message = $"Tugas dengan judul '{cleanTitle}' sudah ada untuk {picName}. Duplikasi nama tugas untuk anggota yang sama tidak diizinkan agar data tidak bertambah 2 kali lipat."
            });
        }

        var task = new WorkTask
        {
            Title = request.Title.Trim(),
            Description = !string.IsNullOrWhiteSpace(request.Description) ? request.Description.Trim() : request.Title.Trim(),
            Priority = request.Priority,
            Status = request.Status,
            Progress = Math.Clamp(request.Progress, 0, 100),
            Milestone = string.IsNullOrWhiteSpace(request.Milestone) ? null : request.Milestone.Trim(),
            Obstacle = string.IsNullOrWhiteSpace(request.Obstacle) ? null : request.Obstacle.Trim(),
            Solution = string.IsNullOrWhiteSpace(request.Solution) ? null : request.Solution.Trim(),
            ProjectId = request.ProjectId,
            CategoryId = request.CategoryId,
            AssignedToUserId = string.IsNullOrWhiteSpace(request.AssignedToUserId) ? null : request.AssignedToUserId.Trim(),
            CreatedByUserId = _tenantService.UserId,
            ParentTaskId = request.ParentTaskId,
            CompanyId = _tenantService.CompanyId ?? 1,
            StartDate = request.StartDate,
            DueDate = request.DueDate,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        // Tambahkan durasi pekerjaan awal jika diisi saat pembuatan tugas
        if ((request.DurationMinutes.HasValue && request.DurationMinutes.Value > 0) ||
            (request.WorkSessionStartTime.HasValue && request.WorkSessionEndTime.HasValue))
        {
            var sessionUserId = !string.IsNullOrEmpty(task.AssignedToUserId)
                ? task.AssignedToUserId
                : (_tenantService.UserId ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            if (!string.IsNullOrEmpty(sessionUserId))
            {
                DateTimeOffset startUtc;
                DateTimeOffset endUtc;

                if (request.WorkSessionStartTime.HasValue && request.WorkSessionEndTime.HasValue &&
                    request.WorkSessionEndTime.Value > request.WorkSessionStartTime.Value)
                {
                    startUtc = request.WorkSessionStartTime.Value.ToUniversalTime();
                    endUtc = request.WorkSessionEndTime.Value.ToUniversalTime();
                }
                else
                {
                    var targetDate = request.WorkSessionDate ??
                        (task.StartDate.HasValue
                            ? DateOnly.FromDateTime(task.StartDate.Value.ToOffset(WorkScheduleHelper.WibOffset).DateTime)
                            : (DateOnly?)null);

                    var resolved = await WorkScheduleHelper.ResolveTaskSessionWindowAsync(
                        _context,
                        sessionUserId,
                        request.DurationMinutes!.Value,
                        targetDate);
                    startUtc = resolved.StartTimeUtc;
                    endUtc = resolved.EndTimeUtc;
                }

                var durationSecs = Math.Max(1, (long)(endUtc - startUtc).TotalSeconds);
                var session = new WorkSession
                {
                    TaskId = task.Id,
                    UserId = sessionUserId,
                    StartTime = startUtc,
                    EndTime = endUtc,
                    Duration = durationSecs,
                    Notes = string.IsNullOrWhiteSpace(request.WorkSessionNotes)
                        ? "Durasi awal saat pembuatan tugas"
                        : request.WorkSessionNotes.Trim(),
                    CreatedAt = DateTimeOffset.UtcNow
                };
                _context.Sessions.Add(session);
                await _context.SaveChangesAsync();
                task.Sessions.Add(session);
            }
        }

        if (_notificationService != null && !string.IsNullOrEmpty(task.AssignedToUserId) && task.AssignedToUserId != _tenantService.UserId)
        {
            var companyId = task.CompanyId ?? _tenantService.CompanyId ?? 1;
            await _notificationService.SendNotificationAsync(
                task.AssignedToUserId,
                companyId,
                "Tugas Baru Ditugaskan",
                $"Anda ditugaskan pada tugas: {task.Title}",
                "Task",
                "/tasks",
                _tenantService.UserId
            );
        }

        return Ok(new { success = true, message = "Tugas berhasil dibuat.", data = MapToItemDto(task) });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateTask(int id, [FromBody] UpdateTaskRequest request)
    {
        var task = await _context.Tasks.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == id);
        if (task == null) return NotFound(new { success = false, message = "Tugas tidak ditemukan." });

        if (!CanUserModifyTask(task))
        {
            return StatusCode(403, new { success = false, message = "Hanya pembuat tugas, Project Manager, atau Administrator yang dapat mengubah data tugas ini." });
        }

        var previousAssignedUserId = task.AssignedToUserId;

        var allowedCompanyId = task.CompanyId ?? _tenantService.CompanyId;
        Project? selectedUpdateProject = null;
        if (request.ProjectId.HasValue)
        {
            selectedUpdateProject = await _context.Projects
                .Include(p => p.SharedCompanies)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == request.ProjectId.Value);
            if (selectedUpdateProject != null && allowedCompanyId.HasValue &&
                !TrackerKerja.Infrastructure.Services.CompanyRelationshipHelper.IsProjectSharedWithCompany(selectedUpdateProject, allowedCompanyId.Value))
            {
                return BadRequest(new { success = false, message = "Proyek yang dipilih bukan bagian dari perusahaan atau proyek shared tugas ini." });
            }
        }

        if (!string.IsNullOrWhiteSpace(request.AssignedToUserId))
        {
            var assignedUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == request.AssignedToUserId.Trim());
            if (assignedUser != null && assignedUser.CompanyId.HasValue && task.CompanyId.HasValue && assignedUser.CompanyId.Value != task.CompanyId.Value)
            {
                bool allowedViaSharedProject = selectedUpdateProject != null &&
                    TrackerKerja.Infrastructure.Services.CompanyRelationshipHelper.IsProjectSharedWithCompany(selectedUpdateProject, assignedUser.CompanyId.Value);
                if (!allowedViaSharedProject)
                {
                    return BadRequest(new { success = false, message = "Anggota yang ditugaskan bukan bagian dari perusahaan tugas ini." });
                }
            }
        }

        task.Title = request.Title.Trim();
        task.Description = !string.IsNullOrWhiteSpace(request.Description) ? request.Description.Trim() : request.Title.Trim();
        if (request.Priority.HasValue) task.Priority = request.Priority.Value;
        if (request.Status.HasValue) task.Status = request.Status.Value;
        task.Progress = Math.Clamp(request.Progress, 0, 100);
        task.Milestone = string.IsNullOrWhiteSpace(request.Milestone) ? null : request.Milestone.Trim();
        task.Obstacle = string.IsNullOrWhiteSpace(request.Obstacle) ? null : request.Obstacle.Trim();
        task.Solution = string.IsNullOrWhiteSpace(request.Solution) ? null : request.Solution.Trim();
        task.ProjectId = request.ProjectId;
        task.CategoryId = request.CategoryId;
        task.AssignedToUserId = string.IsNullOrWhiteSpace(request.AssignedToUserId) ? null : request.AssignedToUserId.Trim();
        task.StartDate = request.StartDate;
        task.DueDate = request.DueDate;
        task.UpdatedAt = DateTimeOffset.UtcNow;
        if (task.CompanyId == null && _tenantService.CompanyId.HasValue)
        {
            task.CompanyId = _tenantService.CompanyId.Value;
        }

        await _context.SaveChangesAsync();

        if (_notificationService != null && !string.IsNullOrEmpty(task.AssignedToUserId) &&
            task.AssignedToUserId != previousAssignedUserId && task.AssignedToUserId != _tenantService.UserId)
        {
            var companyId = task.CompanyId ?? _tenantService.CompanyId ?? 1;
            await _notificationService.SendNotificationAsync(
                task.AssignedToUserId,
                companyId,
                "Penugasan Tugas Diperbarui",
                $"Anda ditugaskan pada tugas: {task.Title}",
                "Task",
                "/tasks",
                _tenantService.UserId
            );
        }

        return Ok(new { success = true, message = "Tugas berhasil diperbarui.", data = MapToItemDto(task) });
    }

    [HttpPut("{id:int}/unified-save")]
    public async Task<IActionResult> UnifiedSave(int id, [FromBody] UnifiedSaveTaskRequest request)
    {
        var isRelational = _context.Database.IsRelational();
        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync<IActionResult>(async () =>
        {
            await using var transaction = isRelational ? await _context.Database.BeginTransactionAsync() : null;
            try
            {
                var task = await _context.Tasks.FirstOrDefaultAsync(t => t.Id == id);
                if (task == null) return NotFound(new { success = false, message = "Tugas tidak ditemukan." });

                if (!CanUserModifyTask(task))
                {
                    return StatusCode(403, new { success = false, message = "Hanya pembuat tugas atau Administrator yang dapat mengubah data tugas ini." });
                }

                var previousAssignedUserId = task.AssignedToUserId;

        var allowedCompanyId = task.CompanyId ?? _tenantService.CompanyId;
        Project? selectedUpdateProject = null;
        if (request.ProjectId.HasValue)
        {
            selectedUpdateProject = await _context.Projects
                .Include(p => p.SharedCompanies)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == request.ProjectId.Value);
            if (selectedUpdateProject != null && allowedCompanyId.HasValue &&
                !TrackerKerja.Infrastructure.Services.CompanyRelationshipHelper.IsProjectSharedWithCompany(selectedUpdateProject, allowedCompanyId.Value))
            {
                return BadRequest(new { success = false, message = "Proyek yang dipilih bukan bagian dari perusahaan atau proyek shared tugas ini." });
            }
        }

        if (!string.IsNullOrWhiteSpace(request.AssignedToUserId))
        {
            var assignedUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == request.AssignedToUserId.Trim());
            if (assignedUser != null && assignedUser.CompanyId.HasValue && task.CompanyId.HasValue && assignedUser.CompanyId.Value != task.CompanyId.Value)
            {
                bool allowedViaSharedProject = selectedUpdateProject != null &&
                    TrackerKerja.Infrastructure.Services.CompanyRelationshipHelper.IsProjectSharedWithCompany(selectedUpdateProject, assignedUser.CompanyId.Value);
                if (!allowedViaSharedProject)
                {
                    return BadRequest(new { success = false, message = "Anggota yang ditugaskan bukan bagian dari perusahaan tugas ini." });
                }
            }
        }
                var previousStatus = task.Status;

                // 1. Update task properties
                task.Title = request.Title.Trim();
                task.Description = !string.IsNullOrWhiteSpace(request.Description) ? request.Description.Trim() : request.Title.Trim();
                if (request.Priority.HasValue) task.Priority = request.Priority.Value;
                if (request.Status.HasValue) task.Status = request.Status.Value;
                task.Progress = Math.Clamp(request.Progress, 0, 100);
                task.Milestone = string.IsNullOrWhiteSpace(request.Milestone) ? null : request.Milestone.Trim();
                task.Obstacle = string.IsNullOrWhiteSpace(request.Obstacle) ? null : request.Obstacle.Trim();
                task.Solution = string.IsNullOrWhiteSpace(request.Solution) ? null : request.Solution.Trim();
                task.ProjectId = request.ProjectId;
                task.CategoryId = request.CategoryId;
                task.AssignedToUserId = string.IsNullOrWhiteSpace(request.AssignedToUserId) ? null : request.AssignedToUserId.Trim();
                task.StartDate = request.StartDate;
                task.DueDate = request.DueDate;
                task.UpdatedAt = DateTimeOffset.UtcNow;
                if (task.CompanyId == null && _tenantService.CompanyId.HasValue)
                {
                    task.CompanyId = _tenantService.CompanyId.Value;
                }

                // 2. Add manual work session atomically if requested
                if (request.LogManualSession)
                {
                    var sessionUserId = !string.IsNullOrEmpty(task.AssignedToUserId)
                        ? task.AssignedToUserId
                        : (!string.IsNullOrEmpty(task.CreatedByUserId) ? task.CreatedByUserId : (_tenantService.UserId ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value));

                    if (!string.IsNullOrEmpty(sessionUserId))
                    {
                        DateTimeOffset? startUtc = null;
                        DateTimeOffset? endUtc = null;

                        if (request.ManualSessionStartTime.HasValue && request.ManualSessionEndTime.HasValue &&
                            request.ManualSessionEndTime.Value > request.ManualSessionStartTime.Value)
                        {
                            startUtc = request.ManualSessionStartTime.Value.ToUniversalTime();
                            endUtc = request.ManualSessionEndTime.Value.ToUniversalTime();
                        }
                        else if (request.ManualSessionDurationMinutes.HasValue && request.ManualSessionDurationMinutes.Value > 0)
                        {
                            var resolved = await WorkScheduleHelper.ResolveTaskSessionWindowAsync(
                                _context,
                                sessionUserId,
                                request.ManualSessionDurationMinutes.Value,
                                request.ManualSessionDate);
                            startUtc = resolved.StartTimeUtc;
                            endUtc = resolved.EndTimeUtc;
                        }

                        if (startUtc.HasValue && endUtc.HasValue)
                        {
                            var duration = (long)(endUtc.Value - startUtc.Value).TotalSeconds;
                            if (duration > 0)
                            {
                                var session = new WorkSession
                                {
                                    TaskId = task.Id,
                                    UserId = sessionUserId,
                                    StartTime = startUtc.Value,
                                    EndTime = endUtc.Value,
                                    Duration = duration,
                                    Notes = string.IsNullOrWhiteSpace(request.ManualSessionNotes) ? "Dicatat via Unified Save Form" : request.ManualSessionNotes.Trim(),
                                    CreatedAt = DateTimeOffset.UtcNow
                                };

                                _context.Sessions.Add(session);
                            }
                        }
                    }
                }

                await _context.SaveChangesAsync();
                if (transaction != null) await transaction.CommitAsync();

                // 3. Send notifications if relevant
                if (_notificationService != null)
                {
                    var companyId = task.CompanyId ?? _tenantService.CompanyId ?? 1;
                    if (!string.IsNullOrEmpty(task.AssignedToUserId) &&
                        task.AssignedToUserId != previousAssignedUserId && task.AssignedToUserId != _tenantService.UserId)
                    {
                        await _notificationService.SendNotificationAsync(
                            task.AssignedToUserId,
                            companyId,
                            "Penugasan Tugas Diperbarui",
                            $"Anda ditugaskan pada tugas: {task.Title}",
                            "Task",
                            "/tasks",
                            _tenantService.UserId
                        );
                    }

                    if ((request.Status ?? task.Status) == Domain.Enums.TaskStatus.Done && previousStatus != Domain.Enums.TaskStatus.Done &&
                        !string.IsNullOrEmpty(task.AssignedToUserId) && task.AssignedToUserId != _tenantService.UserId)
                    {
                        await _notificationService.SendNotificationAsync(
                            task.AssignedToUserId,
                            companyId,
                            "Tugas Selesai",
                            $"Tugas '{task.Title}' telah diselesaikan.",
                            "Task",
                            "/tasks",
                            _tenantService.UserId
                        );
                    }
                }

                return Ok(new { success = true, message = "Tugas dan sesi jam kerja berhasil disimpan." });
            }
            catch (Exception ex)
            {
                if (transaction != null) await transaction.RollbackAsync();
                var innerMsg = ex.InnerException != null ? $" ({ex.InnerException.Message})" : "";
                return StatusCode(500, new { success = false, message = "Gagal menyimpan perubahan: " + ex.Message + innerMsg });
            }
        });
    }

    [HttpGet("duration-preview")]
    public async Task<IActionResult> PreviewTaskDuration(
        [FromQuery] int durationMinutes = 60,
        [FromQuery] DateOnly? workDate = null,
        [FromQuery] string? userId = null)
    {
        var currentUserId = _tenantService.UserId ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        var targetUserId = !string.IsNullOrWhiteSpace(userId) && (_tenantService.IsAdmin || _tenantService.IsProjectManager)
            ? userId.Trim()
            : currentUserId;

        var safeMinutes = Math.Clamp(durationMinutes, 1, 24 * 60);
        var resolved = await WorkScheduleHelper.ResolveTaskSessionWindowAsync(
            _context,
            targetUserId,
            safeMinutes,
            workDate);

        return Ok(new
        {
            success = true,
            data = new
            {
                durationMinutes = safeMinutes,
                startTime = resolved.StartTimeUtc,
                endTime = resolved.EndTimeUtc,
                startTimeLocal = resolved.StartTimeUtc.ToOffset(WorkScheduleHelper.WibOffset).ToString("yyyy-MM-ddTHH:mm"),
                endTimeLocal = resolved.EndTimeUtc.ToOffset(WorkScheduleHelper.WibOffset).ToString("yyyy-MM-ddTHH:mm"),
                alignedWithWorkingHours = resolved.AlignedWithWorkingHours,
                workStartTime = resolved.WorkStartTime,
                workEndTime = resolved.WorkEndTime
            }
        });
    }

    [HttpPost("{id:int}/duration")]
    public async Task<IActionResult> AddTaskDuration(int id, [FromBody] AddTaskDurationRequest request)
    {
        var currentUserId = _tenantService.UserId ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        if (request.DurationMinutes <= 0 && (!request.StartTime.HasValue || !request.EndTime.HasValue))
        {
            return BadRequest(new { success = false, message = "Durasi pekerjaan harus lebih besar dari 0 menit." });
        }

        var task = await _context.Tasks.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == id);
        if (task == null) return NotFound(new { success = false, message = "Tugas tidak ditemukan." });

        // Izinkan pembuat tugas, penerima tugas (assignee), PM perusahaan sama, atau Admin untuk mencatat durasi
        var isAssignee = !string.IsNullOrEmpty(task.AssignedToUserId) && task.AssignedToUserId == currentUserId;
        if (!CanUserModifyTask(task) && !isAssignee)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak memiliki izin untuk menambahkan durasi pada tugas ini." });
        }

        var sessionUserId = !string.IsNullOrEmpty(task.AssignedToUserId)
            ? task.AssignedToUserId
            : currentUserId;

        DateTimeOffset startUtc;
        DateTimeOffset endUtc;
        bool alignedWithWorkingHours;
        string workStartTime;
        string workEndTime;

        if (request.StartTime.HasValue && request.EndTime.HasValue && request.EndTime.Value > request.StartTime.Value)
        {
            var schedule = await WorkScheduleHelper.GetUserWorkScheduleAsync(_context, sessionUserId);
            startUtc = request.StartTime.Value.ToUniversalTime();
            endUtc = request.EndTime.Value.ToUniversalTime();
            alignedWithWorkingHours = schedule.AlignTaskDurationWithWorkingHours;
            workStartTime = schedule.WorkStartTime;
            workEndTime = schedule.WorkEndTime;
        }
        else
        {
            var resolved = await WorkScheduleHelper.ResolveTaskSessionWindowAsync(
                _context,
                sessionUserId,
                request.DurationMinutes,
                request.WorkDate);
            startUtc = resolved.StartTimeUtc;
            endUtc = resolved.EndTimeUtc;
            alignedWithWorkingHours = resolved.AlignedWithWorkingHours;
            workStartTime = resolved.WorkStartTime;
            workEndTime = resolved.WorkEndTime;
        }

        var durationSeconds = Math.Max(1, (long)(endUtc - startUtc).TotalSeconds);
        var session = new WorkSession
        {
            TaskId = task.Id,
            UserId = sessionUserId,
            StartTime = startUtc,
            EndTime = endUtc,
            Duration = durationSeconds,
            Notes = string.IsNullOrWhiteSpace(request.Notes)
                ? (alignedWithWorkingHours
                    ? $"Durasi kerja ({workStartTime}-{workEndTime})"
                    : "Durasi kerja (mulai saat ini)")
                : request.Notes.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };

        _context.Sessions.Add(session);
        task.UpdatedAt = DateTimeOffset.UtcNow;
        await _context.SaveChangesAsync();

        var startWib = startUtc.ToOffset(WorkScheduleHelper.WibOffset);
        var endWib = endUtc.ToOffset(WorkScheduleHelper.WibOffset);

        return Ok(new
        {
            success = true,
            message = alignedWithWorkingHours
                ? $"Durasi pekerjaan berhasil ditambahkan sesuai jam kerja ({startWib:HH:mm} - {endWib:HH:mm})."
                : $"Durasi pekerjaan berhasil ditambahkan mulai saat ini ({startWib:HH:mm} - {endWib:HH:mm}).",
            data = new
            {
                sessionId = session.Id,
                taskId = task.Id,
                userId = session.UserId,
                startTime = session.StartTime,
                endTime = session.EndTime,
                duration = session.Duration,
                durationHours = Math.Round(session.Duration / 3600.0, 2),
                notes = session.Notes,
                alignedWithWorkingHours,
                workStartTime,
                workEndTime
            }
        });
    }

    [HttpPut("{id:int}/status")]
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateTaskStatusRequest request)
    {
        var task = await _context.Tasks.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == id);
        if (task == null) return NotFound(new { success = false, message = "Tugas tidak ditemukan." });

        if (!CanUserModifyTask(task))
        {
            return StatusCode(403, new { success = false, message = "Hanya pembuat tugas, Project Manager, atau Administrator yang dapat mengubah data tugas ini." });
        }

        task.Status = request.Status;
        if (request.Status == Domain.Enums.TaskStatus.Done && task.Progress < 100)
        {
            task.Progress = 100;
        }
        task.UpdatedAt = DateTimeOffset.UtcNow;

        await _context.SaveChangesAsync();

        if (_notificationService != null && request.Status == Domain.Enums.TaskStatus.Done)
        {
            var companyId = task.CompanyId ?? _tenantService.CompanyId ?? 1;
            if (!string.IsNullOrEmpty(task.AssignedToUserId) && task.AssignedToUserId != _tenantService.UserId)
            {
                await _notificationService.SendNotificationAsync(
                    task.AssignedToUserId,
                    companyId,
                    "Tugas Selesai",
                    $"Tugas '{task.Title}' telah diselesaikan.",
                    "Task",
                    "/tasks",
                    _tenantService.UserId
                );
            }
        }

        return Ok(new { success = true, message = "Status tugas berhasil diperbarui.", status = task.Status, progress = task.Progress });
    }

    [HttpPut("{id:int}/progress")]
    [HttpPatch("{id:int}/progress")]
    public async Task<IActionResult> UpdateProgress(int id, [FromBody] UpdateTaskProgressRequest request)
    {
        var task = await _context.Tasks.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == id);
        if (task == null) return NotFound(new { success = false, message = "Tugas tidak ditemukan." });

        if (!CanUserModifyTask(task))
        {
            return StatusCode(403, new { success = false, message = "Hanya pembuat tugas, Project Manager, atau Administrator yang dapat mengubah data tugas ini." });
        }

        task.Progress = Math.Clamp(request.Progress, 0, 100);
        if (task.Progress == 100)
        {
            task.Status = Domain.Enums.TaskStatus.Done;
        }
        task.UpdatedAt = DateTimeOffset.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Progres tugas berhasil diperbarui.", progress = task.Progress, status = task.Status });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteTask(int id)
    {
        var task = await _context.Tasks
            .IgnoreQueryFilters()
            .Include(t => t.Subtasks)
            .Include(t => t.Sessions)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task == null) return NotFound(new { success = false, message = "Tugas tidak ditemukan." });

        // Item 5: Protect Done tasks from past months from being deleted
        if (IsProtectedDoneTaskFromPastMonth(task))
        {
            return BadRequest(new { success = false, message = "Tugas yang sudah selesai pada bulan-bulan sebelumnya telah diarsipkan secara permanen dan tidak boleh dihapus." });
        }

        // Item 4: Only creator, PM (same company), or admin can delete task
        if (!CanUserModifyTask(task))
        {
            return StatusCode(403, new { success = false, message = "Hanya pembuat tugas, Project Manager, atau Administrator yang dapat menghapus tugas ini." });
        }

        _context.Tasks.Remove(task);
        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Tugas berhasil dihapus." });
    }

    [HttpPost("bulk-status")]
    public async Task<IActionResult> BulkUpdateStatus([FromBody] BulkUpdateTaskStatusRequest request)
    {
        if (request.TaskIds == null || request.TaskIds.Count == 0)
        {
            return BadRequest(new { success = false, message = "Tidak ada tugas yang dipilih." });
        }

        var tasks = await _context.Tasks
            .Where(t => request.TaskIds.Contains(t.Id))
            .ToListAsync();

        if (tasks.Count == 0)
        {
            return NotFound(new { success = false, message = "Tugas yang dipilih tidak ditemukan." });
        }

        if (!_tenantService.IsSuperAdmin)
        {
            var nonModifiable = tasks.Where(t => !CanUserModifyTask(t)).ToList();
            if (nonModifiable.Any())
            {
                return StatusCode(403, new { success = false, message = "Anda hanya dapat mengubah status tugas yang Anda buat sendiri, milik sesama perusahaan (Project Manager), atau Administrator." });
            }
        }

        foreach (var task in tasks)
        {
            task.Status = request.Status;
            if (request.Status == Domain.Enums.TaskStatus.Done && task.Progress < 100)
            {
                task.Progress = 100;
            }
            task.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"{tasks.Count} tugas berhasil diperbarui statusnya.",
            updatedCount = tasks.Count
        });
    }

    [HttpPost("bulk-priority")]
    public async Task<IActionResult> BulkUpdatePriority([FromBody] BulkUpdateTaskPriorityRequest request)
    {
        if (request.TaskIds == null || request.TaskIds.Count == 0)
        {
            return BadRequest(new { success = false, message = "Tidak ada tugas yang dipilih." });
        }

        var tasks = await _context.Tasks
            .Where(t => request.TaskIds.Contains(t.Id))
            .ToListAsync();

        if (tasks.Count == 0)
        {
            return NotFound(new { success = false, message = "Tugas yang dipilih tidak ditemukan." });
        }

        if (!_tenantService.IsSuperAdmin)
        {
            var nonModifiable = tasks.Where(t => !CanUserModifyTask(t)).ToList();
            if (nonModifiable.Any())
            {
                return StatusCode(403, new { success = false, message = "Anda hanya dapat mengubah prioritas tugas yang Anda buat sendiri, milik sesama perusahaan (Project Manager), atau Administrator." });
            }
        }

        foreach (var task in tasks)
        {
            task.Priority = request.Priority;
            task.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"{tasks.Count} tugas berhasil diperbarui prioritasnya.",
            updatedCount = tasks.Count
        });
    }

    [HttpPost("bulk-delete")]
    public async Task<IActionResult> BulkDeleteTasks([FromBody] BulkDeleteTasksRequest request)
    {
        if (request.TaskIds == null || request.TaskIds.Count == 0)
        {
            return BadRequest(new { success = false, message = "Tidak ada tugas yang dipilih." });
        }

        var tasks = await _context.Tasks
            .Include(t => t.Subtasks)
            .Include(t => t.Sessions)
            .Where(t => request.TaskIds.Contains(t.Id))
            .ToListAsync();

        if (tasks.Count == 0)
        {
            return NotFound(new { success = false, message = "Tugas yang dipilih tidak ditemukan." });
        }

        // Item 5: Check if any tasks are protected past-month done tasks
        var protectedTasks = tasks.Where(IsProtectedDoneTaskFromPastMonth).ToList();
        if (protectedTasks.Any())
        {
            return BadRequest(new
            {
                success = false,
                message = $"Terdapat {protectedTasks.Count} tugas yang sudah selesai pada bulan-bulan sebelumnya dan tidak boleh dihapus."
            });
        }

        // Item 4: Check if non-admin is trying to delete others' tasks
        if (!_tenantService.IsSuperAdmin)
        {
            var nonModifiable = tasks.Where(t => !CanUserModifyTask(t)).ToList();
            if (nonModifiable.Any())
            {
                return StatusCode(403, new { success = false, message = "Anda hanya dapat menghapus tugas yang Anda buat sendiri, milik sesama perusahaan (Project Manager), atau Administrator." });
            }
        }

        _context.Tasks.RemoveRange(tasks);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"{tasks.Count} tugas berhasil dihapus.",
            deletedCount = tasks.Count
        });
    }

    [HttpGet("{id:int}/subtasks")]
    public async Task<IActionResult> GetSubtasks(int id)
    {
        var subtasks = await _context.Tasks
            .Include(s => s.AssignedToUser)
            .AsNoTracking()
            .Where(s => s.ParentTaskId == id)
            .OrderBy(s => s.CreatedAt)
            .Select(s => new SubtaskDto(
                s.Id,
                s.Title,
                s.Status,
                s.Priority,
                s.Progress,
                s.AssignedToUserId,
                s.AssignedToUser != null ? s.AssignedToUser.FullName : null,
                s.DueDate,
                s.CreatedAt
            ))
            .ToListAsync();

        return Ok(new { success = true, data = subtasks });
    }

    [HttpPost("{id:int}/subtasks")]
    public async Task<IActionResult> CreateSubtask(int id, [FromBody] CreateSubtaskRequest request)
    {
        var parentTask = await _context.Tasks.FirstOrDefaultAsync(t => t.Id == id);
        if (parentTask == null) return NotFound(new { success = false, message = "Tugas induk tidak ditemukan." });

        var subtask = new WorkTask
        {
            Title = request.Title.Trim(),
            ParentTaskId = parentTask.Id,
            ProjectId = parentTask.ProjectId,
            CompanyId = parentTask.CompanyId,
            Priority = request.Priority,
            Status = Domain.Enums.TaskStatus.Todo,
            Progress = 0,
            AssignedToUserId = string.IsNullOrWhiteSpace(request.AssignedToUserId) ? null : request.AssignedToUserId.Trim(),
            DueDate = request.DueDate,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _context.Tasks.Add(subtask);
        await _context.SaveChangesAsync();

        var subtaskDto = new SubtaskDto(
            subtask.Id,
            subtask.Title,
            subtask.Status,
            subtask.Priority,
            subtask.Progress,
            subtask.AssignedToUserId,
            null,
            subtask.DueDate,
            subtask.CreatedAt
        );

        return Ok(new { success = true, message = "Sub-tugas berhasil ditambahkan.", data = subtaskDto });
    }

    [HttpGet("import/template")]
    [HttpGet("export/template")]
    [Authorize]
    public IActionResult DownloadTemplate([FromQuery] string format = "standard")
    {
        var bytes = _excelImportService.GenerateTemplate(format);
        var fileName = format.ToLowerInvariant() == "arms"
            ? $"task_tracker_company_export_Start_{DateTime.UtcNow:yyyy-MM-dd}.xlsx"
            : "Template_Import_Tugas_Standar.xlsx";
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    [HttpGet("export/arms-template")]
    [Authorize]
    public IActionResult DownloadArmsTemplate()
    {
        return DownloadTemplate("arms");
    }

    [HttpPost("import/preview")]
    [Consumes("multipart/form-data")]
    [Authorize]
    public async Task<IActionResult> PreviewImport(
        IFormFile? file,
        [FromQuery] int? companyId = null,
        CancellationToken cancellationToken = default)
    {
        var uploadFile = file ?? (Request.HasFormContentType && Request.Form.Files.Count > 0
            ? Request.Form.Files["file"] ?? Request.Form.Files.FirstOrDefault()
            : null);

        if (uploadFile == null || uploadFile.Length == 0)
        {
            return BadRequest(new { success = false, message = "File Excel wajib diunggah." });
        }

        var ext = Path.GetExtension(uploadFile.FileName).ToLowerInvariant();
        if (ext != ".xlsx" && ext != ".xls")
        {
            return BadRequest(new { success = false, message = "Hanya file format Excel (.xlsx / .xls) yang diperbolehkan." });
        }

        var targetCompanyId = companyId;
        if (!targetCompanyId.HasValue && Request.HasFormContentType && int.TryParse(Request.Form["companyId"], out var formCid))
        {
            targetCompanyId = formCid;
        }
        if (!targetCompanyId.HasValue)
        {
            targetCompanyId = _tenantService.CompanyId;
        }

        try
        {
            await using var stream = uploadFile.OpenReadStream();
            var preview = await _excelImportService.PreviewImportAsync(
                stream,
                uploadFile.FileName,
                targetCompanyId,
                cancellationToken
            );

            return Ok(new
            {
                success = true,
                message = $"Berhasil membaca {preview.TotalRows} baris dari file Excel.",
                data = preview
            });
        }
        catch (Exception ex)
        {
            var msg = ex.GetBaseException()?.Message ?? ex.Message;
            return BadRequest(new
            {
                success = false,
                message = $"Gagal memproses pratinjau file Excel: {msg}"
            });
        }
    }

    [HttpPost("import/commit")]
    [Authorize]
    public async Task<IActionResult> CommitImport(
        [FromBody] TaskImportCommitRequest request,
        [FromQuery] int? companyId = null,
        CancellationToken cancellationToken = default)
    {
        if (request == null || request.Rows == null || request.Rows.Count == 0)
        {
            return BadRequest(new { success = false, message = "Data baris tugas untuk diimpor tidak boleh kosong." });
        }

        var targetCompanyId = request.CompanyId ?? companyId ?? _tenantService.CompanyId;
        if (!targetCompanyId.HasValue || targetCompanyId.Value <= 0)
        {
            return BadRequest(new { success = false, message = "Perusahaan tujuan wajib dipilih untuk proses impor tugas." });
        }

        var companyExists = await _context.Companies.AnyAsync(c => c.Id == targetCompanyId.Value, cancellationToken);
        if (!companyExists)
        {
            return BadRequest(new { success = false, message = $"Perusahaan dengan ID {targetCompanyId.Value} tidak ditemukan." });
        }

        try
        {
            var result = await _excelImportService.CommitImportAsync(
                request,
                targetCompanyId.Value,
                cancellationToken
            );

            var successMessage = result.TotalUsersCreated > 0
                ? $"Berhasil mengimpor {result.TotalImported} tugas ({result.TotalUpdated} diperbarui, {result.TotalProjectsCreated} proyek baru, {result.TotalUsersCreated} akun personil baru dibuat)."
                : result.TotalUpdated > 0
                ? $"Berhasil mengimpor {result.TotalImported} tugas ({result.TotalUpdated} diperbarui, {result.TotalProjectsCreated} proyek baru dibuat)."
                : $"Berhasil mengimpor {result.TotalImported} tugas ({result.TotalProjectsCreated} proyek baru dibuat).";


            return Ok(new
            {
                success = true,
                message = successMessage,
                data = result
            });
        }
        catch (Exception ex)
        {
            var msg = ex.GetBaseException()?.Message ?? ex.Message;
            return BadRequest(new
            {
                success = false,
                message = $"Gagal menyimpan data impor: {msg}"
            });
        }
    }

    [HttpPost("import-excel")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> ImportExcel(
        IFormFile? file,
        [FromQuery] int? companyId = null,
        CancellationToken cancellationToken = default)
    {
        var uploadFile = file ?? (Request.HasFormContentType && Request.Form.Files.Count > 0
            ? Request.Form.Files["file"] ?? Request.Form.Files.FirstOrDefault()
            : null);

        if (uploadFile == null || uploadFile.Length == 0)
        {
            return BadRequest(new { success = false, message = "File Excel wajib diunggah." });
        }

        var ext = Path.GetExtension(uploadFile.FileName).ToLowerInvariant();
        if (ext != ".xlsx" && ext != ".xls")
        {
            return BadRequest(new { success = false, message = "Hanya file format Excel (.xlsx / .xls) yang diperbolehkan." });
        }

        var targetCompanyId = companyId;
        if (!targetCompanyId.HasValue && Request.HasFormContentType && int.TryParse(Request.Form["companyId"], out var formCid))
        {
            targetCompanyId = formCid;
        }
        if (!targetCompanyId.HasValue)
        {
            targetCompanyId = _tenantService.CompanyId;
        }

        if (!targetCompanyId.HasValue || targetCompanyId.Value <= 0)
        {
            return BadRequest(new { success = false, message = "Perusahaan tujuan wajib dipilih untuk proses impor tugas." });
        }

        try
        {
            await using var stream = uploadFile.OpenReadStream();
            var result = await _excelImportService.ImportTasksFromExcelAsync(
                stream,
                targetCompanyId.Value,
                cancellationToken
            );

            return Ok(new
            {
                success = true,
                message = $"Berhasil mengimpor {result.TotalImported} tugas dari file Excel ({result.TotalProjectsCreated} proyek baru dibuat).",
                data = result
            });
        }
        catch (Exception ex)
        {
            var msg = ex.InnerException != null ? $"{ex.Message} ({ex.InnerException.Message})" : ex.Message;
            return BadRequest(new
            {
                success = false,
                message = $"Gagal memproses file Excel: {msg}"
            });
        }
    }

    [HttpGet("export")]
    public async Task<IActionResult> ExportTasks([FromQuery] TaskExportFilterDto filter, CancellationToken cancellationToken)
    {
        var currentUserId = _tenantService.UserId ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var isSuperAdmin = _tenantService.IsSuperAdmin;
        var isAdmin = _tenantService.IsAdmin || isSuperAdmin || User.IsInRole("Administrator") || User.IsInRole("SuperAdmin");
        var isPm = !isAdmin && (_tenantService.IsProjectManager || User.IsInRole("Project Manager") || User.IsInRole("ProjectManager") || User.IsInRole("PM"));

        if (_context != null && !string.IsNullOrEmpty(currentUserId) && !isAdmin)
        {
            var dbUser = await _context.Users.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(u => u.Id == currentUserId, cancellationToken);
            if (dbUser != null)
            {
                if (dbUser.Id == "usr-superadmin" ||
                    dbUser.Email?.Equals("admin@trackerkerja.local", StringComparison.OrdinalIgnoreCase) == true ||
                    dbUser.Email?.Equals("admin@trackerkerja.com", StringComparison.OrdinalIgnoreCase) == true ||
                    dbUser.JobTitle.Contains("Admin", StringComparison.OrdinalIgnoreCase))
                {
                    isAdmin = true;
                    isPm = false;
                }
                else if (!isPm && (dbUser.JobTitle.Contains("Project Manager", StringComparison.OrdinalIgnoreCase) || dbUser.JobTitle.Equals("PM", StringComparison.OrdinalIgnoreCase)))
                {
                    isPm = true;
                }
            }
        }

        int? targetCompanyId;
        if (isAdmin)
        {
            // Administrator memiliki full akses keseluruhan perusahaan dan proyek.
            // Filter per perusahaan hanya jika administrator secara eksplisit memilihnya.
            targetCompanyId = filter.CompanyId;
        }
        else
        {
            // Project Manager dan staf hanya dapat mengekspor data untuk perusahaannya sendiri
            targetCompanyId = _tenantService.CompanyId;
            if (!targetCompanyId.HasValue && _context != null && !string.IsNullOrEmpty(currentUserId))
            {
                var dbUser = await _context.Users.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(u => u.Id == currentUserId, cancellationToken);
                targetCompanyId = dbUser?.CompanyId;
            }

            if (filter.CompanyId.HasValue && targetCompanyId.HasValue && filter.CompanyId.Value != targetCompanyId.Value)
            {
                return StatusCode(403, new { success = false, message = "Anda hanya dapat mengekspor data tugas untuk perusahaan Anda sendiri." });
            }

            if (isPm && filter.ProjectId.HasValue && _context != null)
            {
                var proj = await _context.Projects.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(p => p.Id == filter.ProjectId.Value, cancellationToken);
                if (proj == null || (targetCompanyId.HasValue && proj.CompanyId != targetCompanyId.Value) ||
                    (!string.IsNullOrEmpty(proj.ProjectManagerId) && proj.ProjectManagerId != currentUserId))
                {
                    return StatusCode(403, new { success = false, message = "Project Manager hanya dapat mengekspor data tugas khusus untuk proyek dan perusahaannya sendiri." });
                }
            }
        }

        var bytes = await _excelExportService.GenerateTasksExcelAsync(
            filter,
            targetCompanyId,
            currentUserId,
            isAdmin,
            isPm,
            cancellationToken);

        string fileName;
        if (filter.Format?.ToLowerInvariant() == "arms")
        {
            var dateStr = filter.StartDate.HasValue
                ? filter.StartDate.Value.ToString("yyyy-MM-dd")
                : DateTime.UtcNow.ToString("yyyy-MM-dd");
            fileName = $"task_tracker_company_export_Start_{dateStr}.xlsx";
        }
        else
        {
            fileName = $"Laporan_Tugas_{DateTime.UtcNow:yyyyMMdd_HHmmss}.xlsx";
        }


        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    private static bool IsProtectedDoneTaskFromPastMonth(WorkTask task)
    {
        if (task.Status != Domain.Enums.TaskStatus.Done) return false;

        var now = DateTimeOffset.UtcNow;
        var startOfCurrentMonth = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var taskDate = task.DueDate ?? task.CreatedAt;
        return taskDate < startOfCurrentMonth;
    }

    private int? ResolveTaskCompanyId(WorkTask task)
    {
        if (task.CompanyId.HasValue) return task.CompanyId.Value;
        if (task.ProjectId.HasValue)
        {
            var project = _context.Projects.IgnoreQueryFilters().AsNoTracking().FirstOrDefault(p => p.Id == task.ProjectId.Value);
            if (project?.CompanyId.HasValue == true) return project.CompanyId.Value;
        }
        if (!string.IsNullOrEmpty(task.CreatedByUserId))
        {
            var creator = _context.Users.IgnoreQueryFilters().AsNoTracking().FirstOrDefault(u => u.Id == task.CreatedByUserId);
            if (creator?.CompanyId.HasValue == true) return creator.CompanyId.Value;
        }
        if (!string.IsNullOrEmpty(task.AssignedToUserId))
        {
            var assignee = _context.Users.IgnoreQueryFilters().AsNoTracking().FirstOrDefault(u => u.Id == task.AssignedToUserId);
            if (assignee?.CompanyId.HasValue == true) return assignee.CompanyId.Value;
        }
        return null;
    }

    private bool CanUserModifyTask(WorkTask task)
    {
        var taskCompanyId = task.CompanyId ?? ResolveTaskCompanyId(task);

        if (!_tenantService.IsSuperAdmin && _tenantService.CompanyId.HasValue && taskCompanyId.HasValue && taskCompanyId.Value != _tenantService.CompanyId.Value)
        {
            bool allowedSharedTask = false;
            if (task.ProjectId.HasValue)
            {
                var proj = _context.Projects
                    .IgnoreQueryFilters()
                    .Include(p => p.SharedCompanies)
                    .AsNoTracking()
                    .FirstOrDefault(p => p.Id == task.ProjectId.Value);
                if (proj != null && TrackerKerja.Infrastructure.Services.CompanyRelationshipHelper.IsProjectSharedWithCompany(proj, _tenantService.CompanyId.Value))
                {
                    allowedSharedTask = _tenantService.IsAdmin ||
                                        _tenantService.IsProjectManager ||
                                        task.CreatedByUserId == _tenantService.UserId ||
                                        task.AssignedToUserId == _tenantService.UserId;
                }
            }
            if (!allowedSharedTask) return false;
            return true;
        }

        if (_tenantService.IsAdmin) return true;

        if (_tenantService.IsProjectManager)
        {
            // Project Manager berhak mengedit data task milik anggota perusahaan sesama perusahaannya
            if (_tenantService.IsSuperAdmin || !_tenantService.CompanyId.HasValue) return true;
            if (!taskCompanyId.HasValue || taskCompanyId.Value == _tenantService.CompanyId.Value) return true;
            return false;
        }

        if (!string.IsNullOrEmpty(task.CreatedByUserId))
        {
            return task.CreatedByUserId == _tenantService.UserId;
        }
        // Fallback for legacy tasks
        return task.AssignedToUserId == _tenantService.UserId;
    }

    private static TaskItemDto MapToItemDto(WorkTask t)
    {
        var totalSecs = t.Sessions.Sum(s => s.Duration);
        var subCount = t.Subtasks.Count;
        var compSubCount = t.Subtasks.Count(s => s.Status == Domain.Enums.TaskStatus.Done);

        return new TaskItemDto(
            t.Id,
            t.Title,
            t.Description,
            t.Priority,
            t.Status,
            t.Progress,
            t.Milestone,
            t.Obstacle,
            t.Solution,
            t.ProjectId,
            t.Project?.Name,
            t.Project?.Color,
            t.CategoryId,
            t.Category?.Name,
            t.AssignedToUserId,
            t.AssignedToUser?.FullName,
            t.AssignedToUser?.ProfilePictureUrl,
            t.ParentTaskId,
            subCount,
            compSubCount,
            totalSecs,
            t.StartDate,
            t.DueDate,
            t.CreatedAt,
            t.UpdatedAt,
            t.CreatedByUserId,
            t.CreatedByUser?.FullName
        );
    }
}
