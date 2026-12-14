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
[Route("api/projects")]
[Authorize]
public class ProjectsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _tenantService;
    private readonly INotificationService? _notificationService;

    public ProjectsController(
        AppDbContext context,
        ICurrentTenantService tenantService,
        INotificationService? notificationService = null)
    {
        _context = context;
        _tenantService = tenantService;
        _notificationService = notificationService;
    }

    private async Task<int?> ResolveCurrentUserCompanyIdAsync()
    {
        if (_tenantService.CompanyId.HasValue) return _tenantService.CompanyId.Value;
        if (!string.IsNullOrEmpty(_tenantService.UserId))
        {
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == _tenantService.UserId);
            return user?.CompanyId;
        }
        return null;
    }

    [HttpGet("share-targets")]
    public async Task<IActionResult> GetShareTargets([FromQuery] int? excludeCompanyId = null)
    {
        var userCompanyId = await ResolveCurrentUserCompanyIdAsync();
        CompanyRelationshipSummary? rel = userCompanyId.HasValue
            ? await CompanyRelationshipHelper.GetRelatedCompaniesAsync(_context, userCompanyId.Value)
            : null;

        var companiesQuery = _context.Companies
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AsQueryable();

        if (excludeCompanyId.HasValue && excludeCompanyId.Value > 0)
        {
            companiesQuery = companiesQuery.Where(c => c.Id != excludeCompanyId.Value);
        }

        var companies = await companiesQuery
            .OrderBy(c => c.Name)
            .ToListAsync();

        var companyIds = companies.Select(c => c.Id).ToList();
        var usersByCompany = await _context.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(u => u.CompanyId.HasValue && companyIds.Contains(u.CompanyId.Value))
            .OrderByDescending(u => u.IsApproved && u.IsActive)
            .ThenBy(u => u.FullName)
            .Select(u => new
            {
                u.Id,
                CompanyId = u.CompanyId!.Value,
                u.FullName,
                Email = u.Email ?? u.UserName ?? string.Empty,
                u.JobTitle,
                u.IsApproved,
                u.IsActive,
                HasPassword = !string.IsNullOrEmpty(u.PasswordHash)
            })
            .ToListAsync();

        var groupedUsers = usersByCompany
            .GroupBy(u => u.CompanyId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(u => new ShareTargetUserDto(
                    u.Id,
                    u.FullName,
                    u.Email,
                    u.JobTitle,
                    u.IsApproved,
                    u.IsActive,
                    u.IsApproved && u.IsActive && u.HasPassword
                )).ToList()
            );

        var result = companies.Select(c => new ShareTargetCompanyDto(
            c.Id,
            c.Name,
            c.Code,
            c.ContactEmail,
            userCompanyId.HasValue
                ? (c.Id == userCompanyId.Value ? "Own" : CompanyRelationshipHelper.GetRelationshipLabel(userCompanyId, c.Id, rel))
                : "Lintas Perusahaan",
            groupedUsers.TryGetValue(c.Id, out var users) ? users : new List<ShareTargetUserDto>()
        )).ToList();

        return Ok(new { success = true, data = result });
    }

    [HttpGet("unassigned-tasks-summary")]
    public async Task<IActionResult> GetUnassignedTasksSummary()
    {
        var query = _context.Tasks.AsNoTracking().Where(t => t.ProjectId == null);
        if (!_tenantService.IsSuperAdmin && !_tenantService.IsAdmin && _tenantService.CompanyId.HasValue)
        {
            query = query.Where(t => t.CompanyId == _tenantService.CompanyId.Value);
        }

        var count = await query.CountAsync();
        var recentTasks = await query
            .OrderByDescending(t => t.CreatedAt)
            .Take(10)
            .Select(t => new { t.Id, t.Title, t.Priority, t.Status, t.CompanyId, t.DueDate })
            .ToListAsync();

        return Ok(new
        {
            success = true,
            count,
            hasUnassignedTasks = count > 0,
            tasks = recentTasks
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetProjects(
        [FromQuery] int? companyId = null,
        [FromQuery] ProjectStatus? status = null,
        [FromQuery] string? search = null)
    {
        var query = _context.Projects
            .IgnoreQueryFilters()
            .Include(p => p.Company)
            .Include(p => p.ClientCompany)
            .Include(p => p.SharedCompanies)
                .ThenInclude(sc => sc.Company)
            .Include(p => p.ProjectManager)
            .Include(p => p.Tasks)
            .AsNoTracking()
            .AsQueryable();

        var userCompanyId = await ResolveCurrentUserCompanyIdAsync();

        if (_tenantService.IsSuperAdmin)
        {
            if (companyId.HasValue)
            {
                var filterCompId = companyId.Value;
                query = query.Where(p =>
                    p.CompanyId == filterCompId ||
                    (p.IsSharedWithClient && p.ClientCompanyId == filterCompId) ||
                    p.SharedCompanies.Any(sc => sc.CompanyId == filterCompId));
            }
        }
        else if (userCompanyId.HasValue)
        {
            var myCompId = userCompanyId.Value;
            query = query.Where(p =>
                p.CompanyId == myCompId ||
                (p.IsSharedWithClient && p.ClientCompanyId == myCompId) ||
                p.SharedCompanies.Any(sc => sc.CompanyId == myCompId));
        }

        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchLower = search.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(searchLower) ||
                                     (p.ClientName != null && p.ClientName.ToLower().Contains(searchLower)));
        }

        var projects = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();

        var result = projects.Select(p =>
        {
            var totalTasks = p.Tasks.Count;
            var completedTasks = p.Tasks.Count(t => t.Status == Domain.Enums.TaskStatus.Done);
            var progress = totalTasks > 0 ? (int)Math.Round((double)completedTasks / totalTasks * 100) : 0;

            double burnRate = 0.0;
            if (p.Budget > 0)
            {
                burnRate = Math.Round((double)(p.ActualCost / p.Budget) * 100.0, 1);
            }

            var burnStatus = burnRate > 100 ? "Overbudget" : burnRate >= 80 ? "Warning" : "Safe";

            var sharedList = p.SharedCompanies
                .Where(sc => sc.Company != null)
                .Select(sc => new SharedCompanyInfoDto(sc.CompanyId, sc.Company!.Name, sc.Company!.Code))
                .ToList();
            if (p.IsSharedWithClient && p.ClientCompanyId.HasValue && p.ClientCompany != null &&
                !sharedList.Any(s => s.CompanyId == p.ClientCompanyId.Value))
            {
                sharedList.Insert(0, new SharedCompanyInfoDto(p.ClientCompanyId.Value, p.ClientCompany.Name, p.ClientCompany.Code));
            }
            var sharedIds = sharedList.Select(s => s.CompanyId).Distinct().ToList();
            bool isSharedToCurrentUser = userCompanyId.HasValue &&
                                         p.CompanyId != userCompanyId.Value &&
                                         CompanyRelationshipHelper.IsProjectSharedWithCompany(p, userCompanyId.Value);

            return new ProjectListDto(
                p.Id,
                p.Name,
                p.Description,
                p.Color,
                p.Status,
                p.ClientName ?? p.ClientCompany?.Name,
                p.ProjectManagerId,
                p.ProjectManager?.FullName,
                p.Budget,
                p.ActualCost,
                burnRate,
                burnStatus,
                totalTasks,
                completedTasks,
                progress,
                p.Deadline,
                p.CreatedAt,
                p.CompanyId,
                p.Company?.Name,
                p.Company?.Code,
                p.ClientCompanyId,
                p.ClientCompany?.Name,
                p.IsSharedWithClient || sharedIds.Count > 0,
                sharedIds,
                sharedList,
                isSharedToCurrentUser
            );
        }).ToList();

        return Ok(new { success = true, data = result });
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary([FromQuery] int? companyId = null)
    {
        var query = _context.Projects
            .IgnoreQueryFilters()
            .Include(p => p.Tasks)
            .AsNoTracking()
            .AsQueryable();

        var userCompanyId = await ResolveCurrentUserCompanyIdAsync();

        if (_tenantService.IsSuperAdmin)
        {
            if (companyId.HasValue)
            {
                var filterCompId = companyId.Value;
                query = query.Where(p =>
                    p.CompanyId == filterCompId ||
                    (p.IsSharedWithClient && p.ClientCompanyId == filterCompId) ||
                    p.SharedCompanies.Any(sc => sc.CompanyId == filterCompId));
            }
        }
        else if (userCompanyId.HasValue)
        {
            var myCompId = userCompanyId.Value;
            query = query.Where(p =>
                p.CompanyId == myCompId ||
                (p.IsSharedWithClient && p.ClientCompanyId == myCompId) ||
                p.SharedCompanies.Any(sc => sc.CompanyId == myCompId));
        }

        var projects = await query.ToListAsync();
        var totalProjects = projects.Count;
        var activeProjects = projects.Count(p => p.Status == ProjectStatus.Active);
        var completedProjects = projects.Count(p => p.Status == ProjectStatus.Completed);
        var totalBudget = projects.Sum(p => p.Budget);
        var totalActualCost = projects.Sum(p => p.ActualCost);

        var taskIds = projects.SelectMany(p => p.Tasks).Select(t => t.Id).ToList();
        var totalTasks = taskIds.Count;
        var completedTasks = projects.SelectMany(p => p.Tasks).Count(t => t.Status == Domain.Enums.TaskStatus.Done);
        var averageProgress = totalTasks > 0 ? (int)Math.Round((double)completedTasks / totalTasks * 100) : 0;

        var totalDurationSeconds = await _context.Sessions
            .AsNoTracking()
            .Where(s => taskIds.Contains(s.TaskId) && s.EndTime != null)
            .SumAsync(s => s.Duration);

        var totalHours = Math.Round(totalDurationSeconds / 3600.0, 1);

        return Ok(new
        {
            success = true,
            data = new
            {
                totalProjects,
                activeProjects,
                completedProjects,
                totalBudget,
                totalActualCost,
                totalTasks,
                completedTasks,
                averageProgress,
                totalDurationSeconds,
                totalHours
            }
        });
    }

    [HttpGet("{id:int}/tasks")]
    public async Task<IActionResult> GetProjectTasks(int id)
    {
        var project = await _context.Projects
            .IgnoreQueryFilters()
            .Include(p => p.SharedCompanies)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null)
        {
            return NotFound(new { success = false, message = "Proyek tidak ditemukan." });
        }

        var userCompanyId = await ResolveCurrentUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && project.CompanyId.HasValue &&
            !CompanyRelationshipHelper.IsProjectSharedWithCompany(project, userCompanyId.Value))
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mengakses proyek perusahaan lain." });
        }

        var tasks = await _context.Tasks
            .IgnoreQueryFilters()
            .Include(t => t.AssignedToUser)
                .ThenInclude(u => u.Company)
            .Include(t => t.Category)
            .Include(t => t.Sessions)
            .AsNoTracking()
            .Where(t => t.ProjectId == id)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        var dtos = tasks.Select(t =>
        {
            var taskDuration = t.Sessions.Where(s => s.EndTime != null).Sum(s => s.Duration);
            return new ProjectTaskItemDto(
                t.Id,
                $"TK-{t.Id:D4}",
                t.Title,
                t.Description,
                t.Status,
                t.Priority,
                t.Progress,
                t.Milestone,
                t.Category?.Name,
                t.AssignedToUserId,
                t.AssignedToUser?.FullName,
                t.AssignedToUser?.AvatarColor,
                t.DueDate,
                taskDuration,
                t.AssignedToUser?.Company?.Name
            );
        }).ToList();

        return Ok(new { success = true, data = dtos });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetProjectById(int id)
    {
        var project = await _context.Projects
            .IgnoreQueryFilters()
            .Include(p => p.Company)
            .Include(p => p.ClientCompany)
            .Include(p => p.SharedCompanies)
                .ThenInclude(sc => sc.Company)
            .Include(p => p.ProjectManager)
            .Include(p => p.Tasks)
                .ThenInclude(t => t.AssignedToUser)
                    .ThenInclude(u => u.Company)
            .Include(p => p.Tasks)
                .ThenInclude(t => t.Category)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null)
        {
            return NotFound(new { success = false, message = "Proyek tidak ditemukan." });
        }

        var userCompanyId = await ResolveCurrentUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && project.CompanyId.HasValue &&
            !CompanyRelationshipHelper.IsProjectSharedWithCompany(project, userCompanyId.Value))
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mengakses proyek perusahaan lain." });
        }

        var totalTasks = project.Tasks.Count;
        var completedTasks = project.Tasks.Count(t => t.Status == Domain.Enums.TaskStatus.Done);
        var progress = totalTasks > 0 ? (int)Math.Round((double)completedTasks / totalTasks * 100) : 0;

        double burnRate = project.Budget > 0 ? Math.Round((double)(project.ActualCost / project.Budget) * 100.0, 1) : 0.0;
        var burnStatus = burnRate > 100 ? "Overbudget" : burnRate >= 80 ? "Warning" : "Safe";

        // Query sessions for tasks in this project
        var taskIds = project.Tasks.Select(t => t.Id).ToList();
        var sessions = await _context.Sessions
            .AsNoTracking()
            .Where(s => taskIds.Contains(s.TaskId) && s.EndTime != null)
            .Select(s => new { s.TaskId, s.Duration })
            .ToListAsync();

        long totalDurationSeconds = sessions.Sum(s => s.Duration);

        var taskItems = project.Tasks
            .OrderBy(t => t.Status == Domain.Enums.TaskStatus.Done)
            .ThenByDescending(t => t.Priority)
            .Select(t =>
            {
                var taskDuration = sessions.Where(s => s.TaskId == t.Id).Sum(s => s.Duration);
                return new ProjectTaskItemDto(
                    t.Id,
                    $"TK-{t.Id:D4}",
                    t.Title,
                    t.Description,
                    t.Status,
                    t.Priority,
                    t.Progress,
                    t.Milestone,
                    t.Category?.Name,
                    t.AssignedToUserId,
                    t.AssignedToUser?.FullName,
                    t.AssignedToUser?.AvatarColor,
                    t.DueDate,
                    taskDuration,
                    t.AssignedToUser?.Company?.Name
                );
            }).ToList();

        var sharedList = project.SharedCompanies
            .Where(sc => sc.Company != null)
            .Select(sc => new SharedCompanyInfoDto(sc.CompanyId, sc.Company!.Name, sc.Company!.Code))
            .ToList();
        if (project.IsSharedWithClient && project.ClientCompanyId.HasValue && project.ClientCompany != null &&
            !sharedList.Any(s => s.CompanyId == project.ClientCompanyId.Value))
        {
            sharedList.Insert(0, new SharedCompanyInfoDto(project.ClientCompanyId.Value, project.ClientCompany.Name, project.ClientCompany.Code));
        }
        var sharedIds = sharedList.Select(s => s.CompanyId).Distinct().ToList();
        bool isSharedToCurrentUser = userCompanyId.HasValue &&
                                     project.CompanyId != userCompanyId.Value &&
                                     CompanyRelationshipHelper.IsProjectSharedWithCompany(project, userCompanyId.Value);

        var dto = new ProjectDetailDto(
            project.Id,
            project.Name,
            project.Description,
            project.Color,
            project.Status,
            project.ClientName ?? project.ClientCompany?.Name,
            project.ProjectManagerId,
            project.ProjectManager?.FullName,
            project.ProjectManager?.Email,
            project.ProjectManager?.AvatarColor,
            project.Budget,
            project.ActualCost,
            burnRate,
            burnStatus,
            totalTasks,
            completedTasks,
            progress,
            totalDurationSeconds,
            project.Deadline,
            project.CreatedAt,
            taskItems,
            project.CompanyId,
            project.Company?.Name,
            project.Company?.Code,
            project.ClientCompanyId,
            project.ClientCompany?.Name,
            project.IsSharedWithClient || sharedIds.Count > 0,
            sharedIds,
            sharedList,
            isSharedToCurrentUser
        );

        return Ok(new { success = true, data = dto });
    }

    private async Task<bool> IsUserProjectManagerAsync(string? userId)
    {
        if (_tenantService.IsProjectManager) return true;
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

    private async Task<bool> IsUserSystemAdminAsync(string? userId)
    {
        if (_tenantService.IsAdmin) return true;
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

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> CreateProject([FromBody] CreateProjectRequest request)
    {
        var currentUserId = _tenantService.UserId;
        var isPm = await IsUserProjectManagerAsync(currentUserId);
        var isSystemAdmin = await IsUserSystemAdminAsync(currentUserId);

        // Aturan 2: Admin sistem yang berfokus pada perawatan aplikasi tidak dapat membuat proyek
        if (isSystemAdmin && !isPm)
        {
            return StatusCode(403, new { success = false, message = "Administrator sistem berfokus pada perawatan aplikasi dan tidak dapat membuat proyek. Pembuatan proyek didelegasikan kepada Project Manager perusahaan." });
        }

        if (!isPm)
        {
            return StatusCode(403, new { success = false, message = "Hanya Project Manager perusahaan yang berwenang menambahkan proyek baru." });
        }

        // Tentukan target CompanyId
        int? targetCompanyId;
        if (!_tenantService.IsSuperAdmin)
        {
            var myComp = _tenantService.CompanyId;
            if (!myComp.HasValue && !string.IsNullOrEmpty(currentUserId))
            {
                var currentUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == currentUserId);
                myComp = currentUser?.CompanyId;
            }
            if (!myComp.HasValue)
            {
                return BadRequest(new { success = false, message = "Pengguna tidak terhubung dengan perusahaan manapun." });
            }
            if (request.CompanyId.HasValue && request.CompanyId.Value != myComp.Value)
            {
                return StatusCode(403, new { success = false, message = "Anda tidak diizinkan membuat proyek untuk perusahaan lain." });
            }
            targetCompanyId = myComp.Value;
        }
        else
        {
            targetCompanyId = request.CompanyId ?? _tenantService.CompanyId;
        }

        if (!targetCompanyId.HasValue)
        {
            return BadRequest(new { success = false, message = "Perusahaan wajib dipilih untuk membuat proyek." });
        }

        var companyExists = await _context.Companies.AnyAsync(c => c.Id == targetCompanyId.Value);
        if (!companyExists)
        {
            return BadRequest(new { success = false, message = "Perusahaan yang dipilih tidak valid." });
        }

        // Validasi ProjectManagerId: harus member dari perusahaan tersebut
        string? projectManagerId = request.ProjectManagerId;
        if (!string.IsNullOrEmpty(projectManagerId))
        {
            var pmUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == projectManagerId);
            if (pmUser == null)
            {
                return BadRequest(new { success = false, message = "Project Manager yang dipilih tidak ditemukan." });
            }
            if (pmUser.CompanyId != targetCompanyId.Value)
            {
                return BadRequest(new { success = false, message = "Project Manager harus merupakan anggota dari perusahaan proyek tersebut." });
            }
        }
        else
        {
            projectManagerId = currentUserId;
        }

        // Validasi ClientCompanyId jika disertakan
        string? resolvedClientName = request.ClientName;
        if (request.ClientCompanyId.HasValue)
        {
            var clientComp = await _context.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.ClientCompanyId.Value);
            if (clientComp == null)
            {
                return BadRequest(new { success = false, message = "Perusahaan client yang dipilih tidak ditemukan." });
            }
            if (string.IsNullOrWhiteSpace(resolvedClientName))
            {
                resolvedClientName = clientComp.Name;
            }
        }

        var project = new Project
        {
            Name = request.Name.Trim(),
            Description = request.Description,
            Color = request.Color,
            Status = request.Status,
            CompanyId = targetCompanyId,
            ClientCompanyId = request.ClientCompanyId,
            IsSharedWithClient = request.IsSharedWithClient || (request.SharedCompanyIds != null && request.SharedCompanyIds.Count > 0),
            ClientName = resolvedClientName,
            ProjectManagerId = projectManagerId,
            Budget = request.Budget,
            ActualCost = request.ActualCost,
            Deadline = request.Deadline,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        await SyncProjectSharedCompaniesAsync(
            project,
            request.ClientCompanyId,
            request.IsSharedWithClient,
            request.SharedCompanyIds,
            currentUserId);

        return Ok(new { success = true, message = "Proyek berhasil dibuat.", data = project });
    }

    [HttpPut("{id}")]
    [Authorize]
    public async Task<IActionResult> UpdateProject(int id, [FromBody] UpdateProjectRequest request)
    {
        var currentUserId = _tenantService.UserId;
        var project = await _context.Projects
            .Include(p => p.SharedCompanies)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (project == null) return NotFound(new { success = false, message = "Proyek tidak ditemukan." });

        var isPm = await IsUserProjectManagerAsync(currentUserId);
        var isAdmin = await IsUserSystemAdminAsync(currentUserId);
        var isAuthorized = _tenantService.IsSuperAdmin || isAdmin || isPm || (currentUserId != null && project.ProjectManagerId == currentUserId);
        if (!isAuthorized)
        {
            return StatusCode(403, new { success = false, message = "Hanya Project Manager yang berwenang mengubah data proyek." });
        }

        var userCompanyId = await ResolveCurrentUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && project.CompanyId.HasValue && project.CompanyId != userCompanyId.Value)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mengubah proyek perusahaan lain." });
        }

        if (!_tenantService.IsSuperAdmin && request.CompanyId.HasValue && request.CompanyId.Value != project.CompanyId)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak diizinkan memindahkan proyek ke perusahaan lain." });
        }

        int? targetCompanyId = request.CompanyId ?? project.CompanyId ?? _tenantService.CompanyId;
        if (targetCompanyId.HasValue)
        {
            var companyExists = await _context.Companies.AnyAsync(c => c.Id == targetCompanyId.Value);
            if (!companyExists)
            {
                return BadRequest(new { success = false, message = "Perusahaan yang dipilih tidak valid." });
            }
            project.CompanyId = targetCompanyId.Value;
        }

        // Validasi ProjectManagerId jika diubah
        if (!string.IsNullOrEmpty(request.ProjectManagerId))
        {
            var pmUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == request.ProjectManagerId);
            if (pmUser == null)
            {
                return BadRequest(new { success = false, message = "Project Manager yang dipilih tidak ditemukan." });
            }
            if (project.CompanyId.HasValue && pmUser.CompanyId != project.CompanyId.Value)
            {
                return BadRequest(new { success = false, message = "Project Manager harus merupakan anggota dari perusahaan proyek tersebut." });
            }
            project.ProjectManagerId = request.ProjectManagerId;
        }
        else
        {
            project.ProjectManagerId = null;
        }

        string? updatedClientName = request.ClientName;
        if (request.ClientCompanyId.HasValue)
        {
            var clientComp = await _context.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.ClientCompanyId.Value);
            if (clientComp == null)
            {
                return BadRequest(new { success = false, message = "Perusahaan client yang dipilih tidak ditemukan." });
            }
            if (string.IsNullOrWhiteSpace(updatedClientName))
            {
                updatedClientName = clientComp.Name;
            }
        }

        project.Name = request.Name.Trim();
        project.Description = request.Description;
        project.Color = request.Color;
        project.Status = request.Status;
        project.ClientCompanyId = request.ClientCompanyId;
        project.IsSharedWithClient = request.IsSharedWithClient || (request.SharedCompanyIds != null && request.SharedCompanyIds.Count > 0);
        project.ClientName = updatedClientName;
        project.Budget = request.Budget;
        project.ActualCost = request.ActualCost;
        project.Deadline = request.Deadline;

        await _context.SaveChangesAsync();

        await SyncProjectSharedCompaniesAsync(
            project,
            request.ClientCompanyId,
            request.IsSharedWithClient,
            request.SharedCompanyIds,
            currentUserId);

        return Ok(new { success = true, message = "Data proyek berhasil diperbarui.", data = project });
    }

    [HttpPut("{id:int}/share")]
    [HttpPost("{id:int}/share")]
    [Authorize]
    public async Task<IActionResult> ShareProject(int id, [FromBody] ProjectShareRequest request)
    {
        var currentUserId = _tenantService.UserId;
        var project = await _context.Projects
            .IgnoreQueryFilters()
            .Include(p => p.SharedCompanies)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (project == null)
        {
            return NotFound(new { success = false, message = "Proyek tidak ditemukan." });
        }

        var isPm = await IsUserProjectManagerAsync(currentUserId);
        var isAdmin = await IsUserSystemAdminAsync(currentUserId);
        var isAuthorized = _tenantService.IsSuperAdmin || isAdmin || isPm || (currentUserId != null && project.ProjectManagerId == currentUserId);
        if (!isAuthorized)
        {
            return StatusCode(403, new { success = false, message = "Hanya Administrator atau Project Manager perusahaan pemilik proyek yang berwenang mengatur sharing proyek." });
        }

        var userCompanyId = await ResolveCurrentUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && project.CompanyId.HasValue && project.CompanyId != userCompanyId.Value)
        {
            return StatusCode(403, new { success = false, message = "Hanya perusahaan pemilik proyek yang dapat membagikan proyek ini ke perusahaan client." });
        }

        var candidateIds = new HashSet<int>();
        if (request.SharedCompanyIds != null)
        {
            foreach (var cid in request.SharedCompanyIds.Where(c => c > 0 && c != project.CompanyId))
            {
                candidateIds.Add(cid);
            }
        }
        if (request.ClientCompanyId.HasValue && request.ClientCompanyId.Value > 0 && request.ClientCompanyId.Value != project.CompanyId)
        {
            if (request.IsSharedWithClient)
            {
                candidateIds.Add(request.ClientCompanyId.Value);
            }
        }

        // Validasi perusahaan target yang akan di-share (cukup pastikan terdaftar di tabel Companies)
        if (candidateIds.Count > 0)
        {
            var validIds = await _context.Companies
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(c => candidateIds.Contains(c.Id))
                .Select(c => c.Id)
                .ToListAsync();

            var missingIds = candidateIds.Except(validIds).ToList();
            if (missingIds.Count > 0)
            {
                return BadRequest(new { success = false, message = "Sebagian perusahaan tujuan sharing tidak ditemukan." });
            }
        }

        if (request.ClientCompanyId.HasValue)
        {
            var clientComp = await _context.Companies
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == request.ClientCompanyId.Value);
            if (clientComp == null)
            {
                return BadRequest(new { success = false, message = "Perusahaan client tidak ditemukan." });
            }
            project.ClientCompanyId = request.ClientCompanyId.Value;
            if (string.IsNullOrWhiteSpace(project.ClientName))
            {
                project.ClientName = clientComp.Name;
            }
        }
        else if (!request.IsSharedWithClient && candidateIds.Count == 0)
        {
            project.ClientCompanyId = null;
        }

        project.IsSharedWithClient = request.IsSharedWithClient || candidateIds.Count > 0;
        await _context.SaveChangesAsync();

        var notifiedCount = await SyncProjectSharedCompaniesAsync(
            project,
            project.ClientCompanyId,
            project.IsSharedWithClient,
            candidateIds.ToList(),
            currentUserId,
            request.TargetUserIds);

        var updatedShared = await _context.ProjectSharedCompanies
            .Include(sc => sc.Company)
            .AsNoTracking()
            .Where(sc => sc.ProjectId == project.Id)
            .ToListAsync();

        var sharedCompanies = updatedShared
            .Where(sc => sc.Company != null)
            .Select(sc => new SharedCompanyInfoDto(sc.CompanyId, sc.Company!.Name, sc.Company!.Code))
            .ToList();

        var msg = sharedCompanies.Count > 0
            ? (notifiedCount > 0
                ? $"Proyek berhasil dibagikan kepada {sharedCompanies.Count} perusahaan ({notifiedCount} user client dapat login & telah diberi notifikasi)."
                : $"Proyek berhasil dibagikan kepada {sharedCompanies.Count} perusahaan.")
            : "Pengaturan berbagi proyek berhasil diperbarui (tidak dibagikan ke perusahaan luar).";

        return Ok(new
        {
            success = true,
            message = msg,
            data = new
            {
                id = project.Id,
                clientCompanyId = project.ClientCompanyId,
                isSharedWithClient = project.IsSharedWithClient,
                sharedCompanyIds = sharedCompanies.Select(s => s.CompanyId).ToList(),
                sharedCompanies,
                notifiedUserCount = notifiedCount
            }
        });
    }

    private async Task SyncProjectSharedCompaniesSequenceAsync()
    {
        if (!_context.Database.IsNpgsql()) return;
        try
        {
            await _context.Database.ExecuteSqlRawAsync(
                "SELECT setval(pg_get_serial_sequence('project_shared_companies', 'id'), COALESCE((SELECT MAX(id) FROM project_shared_companies), 0) + 1, false);");
        }
        catch
        {
            // Ignore sequence sync errors on non-Postgres providers
        }
    }

    private async Task<int> SyncProjectSharedCompaniesAsync(
        Project project,
        int? clientCompanyId,
        bool isSharedWithClient,
        List<int>? sharedCompanyIds,
        string? currentUserId,
        List<string>? targetUserIds = null)
    {
        var desiredIds = new HashSet<int>();
        if (sharedCompanyIds != null)
        {
            foreach (var cid in sharedCompanyIds.Where(c => c > 0 && c != project.CompanyId))
            {
                desiredIds.Add(cid);
            }
        }
        if (isSharedWithClient && clientCompanyId.HasValue && clientCompanyId.Value > 0 && clientCompanyId.Value != project.CompanyId)
        {
            desiredIds.Add(clientCompanyId.Value);
        }

        var existing = await _context.ProjectSharedCompanies
            .Where(sc => sc.ProjectId == project.Id)
            .ToListAsync();

        var toRemove = existing.Where(e => !desiredIds.Contains(e.CompanyId)).ToList();
        if (toRemove.Count > 0)
        {
            _context.ProjectSharedCompanies.RemoveRange(toRemove);
        }

        var existingIds = existing.Select(e => e.CompanyId).ToHashSet();
        var newlyAddedIds = new List<int>();
        foreach (var targetCompId in desiredIds)
        {
            if (!existingIds.Contains(targetCompId))
            {
                _context.ProjectSharedCompanies.Add(new ProjectSharedCompany
                {
                    ProjectId = project.Id,
                    CompanyId = targetCompId,
                    SharedByUserId = currentUserId,
                    CreatedAt = DateTimeOffset.UtcNow
                });
                newlyAddedIds.Add(targetCompId);
            }
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException) when (_context.Database.IsNpgsql())
        {
            await SyncProjectSharedCompaniesSequenceAsync();
            await _context.SaveChangesAsync();
        }

        int notifiedCount = 0;
        var hasExplicitTargets = targetUserIds != null && targetUserIds.Count > 0;
        var companiesToNotify = hasExplicitTargets ? desiredIds.ToList() : newlyAddedIds;

        if (_notificationService != null && companiesToNotify.Count > 0)
        {
            try
            {
                var partnerUsersQuery = _context.Users
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .Where(u => u.CompanyId.HasValue &&
                                companiesToNotify.Contains(u.CompanyId.Value) &&
                                u.IsApproved && u.IsActive);

                if (hasExplicitTargets)
                {
                    var targetSet = targetUserIds!.Where(id => !string.IsNullOrWhiteSpace(id)).ToHashSet();
                    partnerUsersQuery = partnerUsersQuery.Where(u => targetSet.Contains(u.Id));
                }

                var partnerUsers = await partnerUsersQuery
                    .Select(u => new { u.Id, CompanyId = u.CompanyId!.Value })
                    .ToListAsync();

                foreach (var pu in partnerUsers)
                {
                    await _notificationService.SendNotificationAsync(
                        pu.Id,
                        pu.CompanyId,
                        "Proyek Bersama Baru",
                        $"Proyek '{project.Name}' telah dibagikan ke perusahaan Anda.",
                        category: "Project",
                        actionUrl: $"/projects/{project.Id}",
                        createdByUserId: currentUserId
                    );
                    notifiedCount++;
                }
            }
            catch
            {
                // Non-blocking notification
            }
        }

        return notifiedCount;
    }

    [HttpDelete("{id}")]
    [Authorize]
    public async Task<IActionResult> DeleteProject(int id)
    {
        var currentUserId = _tenantService.UserId;
        var project = await _context.Projects.FirstOrDefaultAsync(p => p.Id == id);
        if (project == null) return NotFound(new { success = false, message = "Proyek tidak ditemukan." });

        var isPm = await IsUserProjectManagerAsync(currentUserId);
        var isAdmin = await IsUserSystemAdminAsync(currentUserId);
        var isAuthorized = isAdmin || isPm || (currentUserId != null && project.ProjectManagerId == currentUserId);
        if (!isAuthorized)
        {
            return StatusCode(403, new { success = false, message = "Hanya Administrator atau Project Manager yang berwenang menghapus proyek." });
        }

        if (!isAdmin && !_tenantService.IsSuperAdmin && _tenantService.CompanyId.HasValue && project.CompanyId.HasValue && project.CompanyId != _tenantService.CompanyId)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak menghapus proyek perusahaan lain." });
        }

        // Lepas semua tugas di dalam proyek agar menjadi tugas lepas tanpa proyek
        var tasksInProject = await _context.Tasks.Where(t => t.ProjectId == project.Id).ToListAsync();
        var detachedTaskCount = tasksInProject.Count;
        foreach (var task in tasksInProject)
        {
            task.ProjectId = null;
            task.UpdatedAt = DateTimeOffset.UtcNow;
        }

        // Lepas referensi enterprise modules jika merujuk ke proyek ini
        var invoicesInProject = await _context.Invoices.Where(i => i.ProjectId == project.Id).ToListAsync();
        foreach (var inv in invoicesInProject)
        {
            inv.ProjectId = null;
            inv.UpdatedAt = DateTimeOffset.UtcNow;
        }

        var docsInProject = await _context.Documents.Where(d => d.ProjectId == project.Id).ToListAsync();
        foreach (var doc in docsInProject)
        {
            doc.ProjectId = null;
            doc.UpdatedAt = DateTimeOffset.UtcNow;
        }

        var ticketsInProject = await _context.IssueTickets.Where(it => it.ProjectId == project.Id).ToListAsync();
        foreach (var ticket in ticketsInProject)
        {
            ticket.ProjectId = null;
            ticket.UpdatedAt = DateTimeOffset.UtcNow;
        }

        _context.Projects.Remove(project);
        await _context.SaveChangesAsync();

        // Kirimkan notifikasi sistem bahwa terdapat task yang tidak memiliki proyek
        if (_notificationService != null && detachedTaskCount > 0)
        {
            try
            {
                var targetCompanyId = project.CompanyId ?? _tenantService.CompanyId ?? 1;
                var notifTitle = "Tugas Tanpa Proyek";
                var notifMessage = $"Proyek '{project.Name}' telah dihapus. Sebanyak {detachedTaskCount} tugas telah dilepaskan dan saat ini tidak memiliki proyek.";

                if (!string.IsNullOrEmpty(currentUserId))
                {
                    await _notificationService.SendNotificationAsync(
                        currentUserId,
                        targetCompanyId,
                        notifTitle,
                        notifMessage,
                        category: "Project",
                        actionUrl: "/tasks",
                        createdByUserId: currentUserId
                    );
                }

                if (!string.IsNullOrEmpty(project.ProjectManagerId) && project.ProjectManagerId != currentUserId)
                {
                    await _notificationService.SendNotificationAsync(
                        project.ProjectManagerId,
                        targetCompanyId,
                        notifTitle,
                        notifMessage,
                        category: "Project",
                        actionUrl: "/tasks",
                        createdByUserId: currentUserId
                    );
                }

                var distinctAssignees = tasksInProject
                    .Where(t => !string.IsNullOrEmpty(t.AssignedToUserId) && t.AssignedToUserId != currentUserId && t.AssignedToUserId != project.ProjectManagerId)
                    .Select(t => t.AssignedToUserId!)
                    .Distinct()
                    .ToList();

                foreach (var assigneeId in distinctAssignees)
                {
                    await _notificationService.SendNotificationAsync(
                        assigneeId,
                        targetCompanyId,
                        notifTitle,
                        $"Proyek '{project.Name}' telah dihapus. Tugas yang Anda kerjakan kini dilepaskan dan tidak terhubung ke proyek.",
                        category: "Task",
                        actionUrl: "/tasks",
                        createdByUserId: currentUserId
                    );
                }
            }
            catch
            {
                // Non-blocking notification delivery
            }
        }

        var responseMessage = detachedTaskCount > 0
            ? $"Proyek '{project.Name}' berhasil dihapus. Sebanyak {detachedTaskCount} tugas telah dilepas dari proyek dan saat ini tidak memiliki proyek."
            : $"Proyek '{project.Name}' berhasil dihapus.";

        return Ok(new
        {
            success = true,
            message = responseMessage,
            detachedTaskCount,
            hasUnassignedTasks = detachedTaskCount > 0
        });
    }

    [HttpGet("{id}/unassigned-tasks")]
    public async Task<IActionResult> GetUnassignedTasks(int id)
    {
        var project = await _context.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (project == null) return NotFound(new { success = false, message = "Proyek tidak ditemukan." });

        if (!_tenantService.IsSuperAdmin && _tenantService.CompanyId.HasValue && project.CompanyId.HasValue && project.CompanyId != _tenantService.CompanyId)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mengakses proyek perusahaan lain." });
        }

        var query = _context.Tasks
            .AsNoTracking()
            .Where(t => t.ProjectId == null);

        if (project.CompanyId.HasValue)
        {
            query = query.Where(t => t.CompanyId == project.CompanyId.Value);
        }

        var tasks = await query
            .Select(t => new { t.Id, t.Title, t.Priority, t.Status, t.Progress, t.DueDate })
            .ToListAsync();

        return Ok(new { success = true, data = tasks });
    }

    [HttpPost("{id}/assign-tasks")]
    public async Task<IActionResult> AssignTasksToProject(int id, [FromBody] BulkAssignTasksRequest request)
    {
        var project = await _context.Projects
            .Include(p => p.SharedCompanies)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (project == null) return NotFound(new { success = false, message = "Proyek tidak ditemukan." });

        if (!_tenantService.IsSuperAdmin && _tenantService.CompanyId.HasValue && project.CompanyId.HasValue &&
            !CompanyRelationshipHelper.IsProjectSharedWithCompany(project, _tenantService.CompanyId.Value))
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mengakses proyek perusahaan lain." });
        }

        var tasksToAssign = await _context.Tasks
            .Where(t => request.TaskIds.Contains(t.Id))
            .ToListAsync();

        foreach (var task in tasksToAssign)
        {
            if (task.CompanyId.HasValue && !CompanyRelationshipHelper.IsProjectSharedWithCompany(project, task.CompanyId.Value))
            {
                return BadRequest(new { success = false, message = $"Tugas \"{task.Title}\" tidak berasal dari perusahaan pemilik atau perusahaan mitra proyek shared ini." });
            }
            task.ProjectId = project.Id;
            if (project.CompanyId.HasValue && !task.CompanyId.HasValue)
            {
                task.CompanyId = project.CompanyId;
            }
            task.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"{tasksToAssign.Count} tugas berhasil dialokasikan ke proyek {project.Name}."
        });
    }

    [HttpPost("{id}/unassign-task/{taskId}")]
    public async Task<IActionResult> UnassignTask(int id, int taskId)
    {
        var task = await _context.Tasks.FirstOrDefaultAsync(t => t.Id == taskId && t.ProjectId == id);
        if (task == null) return NotFound(new { success = false, message = "Tugas tidak ditemukan pada proyek ini." });

        task.ProjectId = null;
        task.UpdatedAt = DateTimeOffset.UtcNow;
        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = $"Tugas '{task.Title}' berhasil dilepaskan dari proyek." });
    }
}
