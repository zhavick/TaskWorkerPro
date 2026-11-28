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
[Route("api/members")]
[Authorize]
public class MembersController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _tenantService;
    private static bool _schemaChecked = false;
    private static readonly SemaphoreSlim _schemaLock = new(1, 1);

    public MembersController(AppDbContext context, ICurrentTenantService tenantService)
    {
        _context = context;
        _tenantService = tenantService;
    }

    private async Task EnsureUserSchemaAsync()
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
                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'asp_net_users') THEN 
                            ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS is_active BOOLEAN NOT NULL DEFAULT TRUE;
                            ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS resigned_at TIMESTAMPTZ;
                            ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS resignation_reason VARCHAR(500);
                            ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS gender VARCHAR(30);
                            ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS religion VARCHAR(50);
                            ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS hobby VARCHAR(500);
                            ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS last_login_at TIMESTAMPTZ;
                        END IF;

                        CREATE TABLE IF NOT EXISTS user_careers (
                            id SERIAL PRIMARY KEY,
                            user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
                            company_name VARCHAR(200) NOT NULL,
                            start_year INTEGER NOT NULL,
                            start_month INTEGER NOT NULL,
                            end_year INTEGER,
                            end_month INTEGER,
                            is_current BOOLEAN NOT NULL DEFAULT FALSE,
                            job_title VARCHAR(150) NOT NULL,
                            position VARCHAR(150) NOT NULL DEFAULT '',
                            description TEXT,
                            order_index INTEGER NOT NULL DEFAULT 0,
                            created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
                        );
                        CREATE INDEX IF NOT EXISTS ix_user_careers_user_id ON user_careers(user_id);

                        CREATE TABLE IF NOT EXISTS user_skills (
                            id SERIAL PRIMARY KEY,
                            user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
                            name VARCHAR(120) NOT NULL,
                            percentage INTEGER NOT NULL DEFAULT 0,
                            order_index INTEGER NOT NULL DEFAULT 0,
                            created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
                        );
                        CREATE INDEX IF NOT EXISTS ix_user_skills_user_id ON user_skills(user_id);
                    END $$;
                ");
            }
            _schemaChecked = true;
        }
        catch
        {
            // Ignore for in-memory provider
        }
        finally
        {
            _schemaLock.Release();
        }
    }

    private async Task<bool> IsUserProjectManagerOrAdminAsync()
    {
        if (_tenantService.IsAdmin || _tenantService.IsProjectManager) return true;
        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return false;

        var isPmRole = await _context.UserRoles.AnyAsync(ur => ur.UserId == userId &&
            (ur.RoleId == "r-pm" || _context.Roles.Any(r => r.Id == ur.RoleId && (r.Name == "Project Manager" || r.Name == "ProjectManager"))));
        if (isPmRole) return true;

        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user != null && (user.JobTitle.Contains("Project Manager", StringComparison.OrdinalIgnoreCase) ||
                             user.JobTitle.Equals("PM", StringComparison.OrdinalIgnoreCase) ||
                             user.JobTitle.Contains("Admin", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return false;
    }

    private async Task<bool> IsUserSystemAdminAsync()
    {
        if (_tenantService.IsAdmin) return true;
        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return false;

        var isDbAdmin = await _context.UserRoles.AnyAsync(ur => ur.UserId == userId &&
            (ur.RoleId == "r-admin" || _context.Roles.Any(r => r.Id == ur.RoleId && (r.Name == "Administrator" || r.Name == "Admin"))));
        if (isDbAdmin) return true;

        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user != null && (user.Id == "usr-superadmin" ||
                             user.Email?.Equals("admin@trackerkerja.local", StringComparison.OrdinalIgnoreCase) == true ||
                             user.JobTitle.Contains("Admin", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return false;
    }

    private async Task<int?> GetUserCompanyIdAsync()
    {
        if (_tenantService.CompanyId.HasValue) return _tenantService.CompanyId.Value;
        if (!string.IsNullOrEmpty(_tenantService.UserId))
        {
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == _tenantService.UserId);
            return user?.CompanyId;
        }
        return null;
    }

    [HttpGet]
    public async Task<IActionResult> GetMembers(
        [FromQuery] int? companyId = null,
        [FromQuery] bool? isApproved = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] string? search = null)
    {
        await EnsureUserSchemaAsync();

        var query = _context.Users
            .Include(u => u.Company)
            .AsNoTracking()
            .AsQueryable();

        int? viewerCompanyId = null;
        CompanyRelationshipSummary? relSummary = null;

        // Isolasi multi-tenant jika bukan superadmin (perusahaan sendiri + perusahaan client/pembuat/mitra proyek shared)
        if (!_tenantService.IsSuperAdmin)
        {
            viewerCompanyId = await GetUserCompanyIdAsync();
            relSummary = await CompanyRelationshipHelper.GetRelatedCompaniesAsync(_context, viewerCompanyId);
            if (viewerCompanyId.HasValue)
            {
                var connectedIds = relSummary.AllConnectedCompanyIds;
                query = query.Where(u =>
                    u.CompanyId == viewerCompanyId.Value ||
                    (u.CompanyId.HasValue && connectedIds.Contains(u.CompanyId.Value)));
            }
            else
            {
                query = query.Where(u => u.CompanyId == viewerCompanyId);
            }

            if (companyId.HasValue)
            {
                query = query.Where(u => u.CompanyId == companyId.Value);
            }
        }
        else if (companyId.HasValue)
        {
            query = query.Where(u => u.CompanyId == companyId.Value);
        }

        if (isApproved.HasValue)
        {
            query = query.Where(u => u.IsApproved == isApproved.Value);
        }

        if (isActive.HasValue)
        {
            query = query.Where(u => u.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchLower = search.Trim().ToLower();
            query = query.Where(u => u.FullName.ToLower().Contains(searchLower) ||
                                     (u.Email != null && u.Email.ToLower().Contains(searchLower)) ||
                                     u.JobTitle.ToLower().Contains(searchLower));
        }

        var now = DateTimeOffset.UtcNow;
        var users = await query
            .Include(u => u.AssignedTasks)
                .ThenInclude(t => t.Project)
            .Include(u => u.WorkSessions)
            .OrderBy(u => u.FullName)
            .ToListAsync();

        var adminUserIds = await _context.UserRoles
            .Where(ur => ur.RoleId == "r-admin" || _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Administrator"))
            .Select(ur => ur.UserId)
            .ToListAsync();

        var purgeAdminUserIds = await _context.UserRoles
            .Where(ur => ur.RoleId == "r-purge-admin" || _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == "DataPurgeAdmin"))
            .Select(ur => ur.UserId)
            .ToListAsync();

        var pmUserIds = await _context.UserRoles
            .Where(ur => ur.RoleId == "r-pm" || _context.Roles.Any(r => r.Id == ur.RoleId && (r.Name == "Project Manager" || r.Name == "ProjectManager")))
            .Select(ur => ur.UserId)
            .ToListAsync();

        var members = users.Select(u => {
            var isUserAdmin = u.Id == "usr-superadmin" ||
                              adminUserIds.Contains(u.Id) ||
                              (u.Email != null && u.Email.Equals("admin@trackerkerja.local", StringComparison.OrdinalIgnoreCase)) ||
                              u.JobTitle.Contains("Admin", StringComparison.OrdinalIgnoreCase);
            var isUserPm = pmUserIds.Contains(u.Id) || u.JobTitle.Contains("Project Manager", StringComparison.OrdinalIgnoreCase);
            var isUserPurgeAdmin = purgeAdminUserIds.Contains(u.Id);
            var memberRoles = new List<string>();
            if (isUserAdmin) memberRoles.Add("Administrator");
            if (isUserPm && !isUserAdmin) memberRoles.Add("Project Manager");
            if (isUserPurgeAdmin && !isUserAdmin && !isUserPm) memberRoles.Add("DataPurgeAdmin");
            if (memberRoles.Count == 0) {
                memberRoles.Add("Staff");
                memberRoles.Add("Member");
            }

            var memberProjects = u.AssignedTasks
                .Where(t => t.Project != null)
                .Select(t => t.Project!.Name)
                .Distinct()
                .OrderBy(p => p)
                .ToList();

            return new MemberListItemDto(
                u.Id,
                u.FullName,
                u.Email ?? string.Empty,
                u.JobTitle,
                u.AvatarColor,
                u.ProfilePictureUrl,
                u.CompanyId,
                u.Company != null ? u.Company.Name : null,
                u.Company != null ? u.Company.Code : null,
                u.IsApproved,
                u.ApprovedAt,
                u.CreatedAt,
                memberRoles,
                u.LockoutEnd.HasValue && u.LockoutEnd.Value > now,
                u.AssignedTasks.Count,
                u.AssignedTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Done),
                Math.Round(u.WorkSessions.Where(s => s.EndTime != null).Sum(s => s.Duration) / 3600.0, 1),
                u.PhoneNumber,
                memberProjects,
                u.CoverPictureUrl,
                CanPurgeData: isUserAdmin || isUserPurgeAdmin,
                IsActive: u.IsActive,
                ResignedAt: u.ResignedAt,
                ResignationReason: u.ResignationReason,
                RejectionReason: u.RejectionReason,
                RelationshipType: _tenantService.IsSuperAdmin
                    ? "Internal"
                    : CompanyRelationshipHelper.GetRelationshipLabel(viewerCompanyId, u.CompanyId, relSummary)
            );
        }).ToList();

        var groups = members
            .GroupBy(m => new { m.CompanyId, CompanyName = m.CompanyName ?? "Perusahaan Default", CompanyCode = m.CompanyCode ?? "WCH" })
            .Select(g => new CompanyMemberGroupDto(
                g.Key.CompanyId,
                g.Key.CompanyName,
                g.Key.CompanyCode,
                g.Count(),
                g.Sum(m => m.TotalTasks),
                g.Sum(m => m.CompletedTasks),
                Math.Round(g.Sum(m => m.TotalHours), 1),
                g.ToList()
            ))
            .OrderBy(g => g.CompanyName)
            .ToList();

        return Ok(new { success = true, data = members, groups });
    }

    [HttpGet("{id}")]
    public Task<IActionResult> GetMemberById(string id)
    {
        return BuildPublicMemberProfileAsync(this, _context, _tenantService, id);
    }

    internal static async Task<IActionResult> BuildPublicMemberProfileAsync(
        ControllerBase controller,
        AppDbContext context,
        ICurrentTenantService tenantService,
        string id)
    {
        if (!_schemaChecked)
        {
            await _schemaLock.WaitAsync();
            try
            {
                if (!_schemaChecked && context.Database.IsRelational())
                {
                    await context.Database.ExecuteSqlRawAsync(@"
                        DO $$
                        BEGIN
                            IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'asp_net_users') THEN
                                ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS is_active BOOLEAN NOT NULL DEFAULT TRUE;
                                ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS resigned_at TIMESTAMPTZ;
                                ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS resignation_reason VARCHAR(500);
                                ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS gender VARCHAR(30);
                                ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS religion VARCHAR(50);
                                ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS hobby VARCHAR(500);
                                ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS last_login_at TIMESTAMPTZ;
                            END IF;
                        END $$;
                    ");
                    _schemaChecked = true;
                }
            }
            catch
            {
                // Ignore for in-memory provider
            }
            finally
            {
                _schemaLock.Release();
            }
        }

        var user = await context.Users
            .Include(u => u.Company)
            .Include(u => u.Careers)
            .Include(u => u.Skills)
            .Include(u => u.AssignedTasks)
                .ThenInclude(t => t.Project)
            .Include(u => u.WorkSessions)
                .ThenInclude(s => s.Task)
                    .ThenInclude(t => t.Project)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
        {
            return controller.NotFound(new { success = false, message = "Anggota tidak ditemukan." });
        }

        int? viewerCompanyId = tenantService.CompanyId;
        if (!viewerCompanyId.HasValue && !string.IsNullOrEmpty(tenantService.UserId))
        {
            var viewer = await context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == tenantService.UserId);
            viewerCompanyId = viewer?.CompanyId;
        }

        // Validasi isolasi tenant (izinkan jika sesama perusahaan atau perusahaan pembuat <-> client / mitra proyek shared)
        var relSummary = await CompanyRelationshipHelper.GetRelatedCompaniesAsync(context, viewerCompanyId);
        bool isSameCompany = !viewerCompanyId.HasValue || !user.CompanyId.HasValue || user.CompanyId == viewerCompanyId;
        bool isConnectedPartner = !isSameCompany && await CompanyRelationshipHelper.AreCompaniesConnectedAsync(context, viewerCompanyId, user.CompanyId);

        if (!tenantService.IsSuperAdmin && !isSameCompany && !isConnectedPartner)
        {
            return controller.Forbid();
        }

        var relationshipType = tenantService.IsSuperAdmin
            ? "Internal"
            : CompanyRelationshipHelper.GetRelationshipLabel(viewerCompanyId, user.CompanyId, relSummary);
        var canManage = tenantService.IsSuperAdmin || isSameCompany;

        var isUserAdmin = user.Id == "usr-superadmin" ||
                          await context.UserRoles.AnyAsync(ur => ur.UserId == user.Id && (ur.RoleId == "r-admin" || context.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Administrator"))) ||
                          (user.Email != null && user.Email.Equals("admin@trackerkerja.local", StringComparison.OrdinalIgnoreCase)) ||
                          user.JobTitle.Contains("Admin", StringComparison.OrdinalIgnoreCase);

        var isUserPurgeAdmin = await context.UserRoles.AnyAsync(ur => ur.UserId == user.Id && (ur.RoleId == "r-purge-admin" || context.Roles.Any(r => r.Id == ur.RoleId && r.Name == "DataPurgeAdmin")));
        var isUserPm = await context.UserRoles.AnyAsync(ur => ur.UserId == user.Id && (ur.RoleId == "r-pm" || context.Roles.Any(r => r.Id == ur.RoleId && (r.Name == "Project Manager" || r.Name == "ProjectManager")))) || user.JobTitle.Contains("Project Manager", StringComparison.OrdinalIgnoreCase);
        var memberRoles = new List<string>();
        if (isUserAdmin) memberRoles.Add("Administrator");
        if (isUserPm && !isUserAdmin) memberRoles.Add("Project Manager");
        if (isUserPurgeAdmin && !isUserAdmin && !isUserPm) memberRoles.Add("DataPurgeAdmin");
        if (memberRoles.Count == 0) {
            memberRoles.Add("Staff");
            memberRoles.Add("Member");
        }

        var lastLoginAt = user.LastLoginAt ?? await context.UserRefreshTokens
            .Where(r => r.UserId == user.Id)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => (DateTimeOffset?)r.CreatedAt)
            .FirstOrDefaultAsync();

        var now = DateTimeOffset.UtcNow;
        var totalTasks = user.AssignedTasks.Count;
        var completedTasks = user.AssignedTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Done);
        var inProgressTasks = user.AssignedTasks.Count(t => t.Status == Domain.Enums.TaskStatus.InProgress);
        var reviewTasks = user.AssignedTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Review);
        var todoTasks = user.AssignedTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Todo);
        var overdueTasks = user.AssignedTasks.Count(t =>
            t.Status == Domain.Enums.TaskStatus.Overdue ||
            (t.Status != Domain.Enums.TaskStatus.Done && t.DueDate.HasValue && t.DueDate.Value < now));
        var totalHours = Math.Round(user.WorkSessions.Where(s => s.EndTime != null).Sum(s => s.Duration) / 3600.0, 1);
        var completionRate = totalTasks > 0 ? (int)Math.Round((double)completedTasks / totalTasks * 100) : 0;

        var tasksList = user.AssignedTasks
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new
            {
                id = t.Id,
                title = t.Title,
                description = t.Description,
                status = t.Status.ToString(),
                priority = t.Priority.ToString(),
                progress = t.Progress,
                projectId = t.ProjectId,
                projectName = t.Project != null ? t.Project.Name : null,
                projectColor = t.Project != null ? t.Project.Color : "#6366F1",
                dueDate = t.DueDate,
                createdAt = t.CreatedAt
            })
            .ToList();

        var projectsList = user.AssignedTasks
            .Where(t => t.Project != null)
            .Select(t => t.Project!)
            .DistinctBy(p => p.Id)
            .Select(p => {
                var pTasks = user.AssignedTasks.Where(t => t.ProjectId == p.Id).ToList();
                var pCompleted = pTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Done);
                var pInProgress = pTasks.Count(t => t.Status == Domain.Enums.TaskStatus.InProgress);
                var pReview = pTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Review);
                var pTodo = pTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Todo);
                var pOverdue = pTasks.Count(t =>
                    t.Status == Domain.Enums.TaskStatus.Overdue ||
                    (t.Status != Domain.Enums.TaskStatus.Done && t.DueDate.HasValue && t.DueDate.Value < now));
                var pDurationSec = user.WorkSessions.Where(s => s.Task != null && s.Task.ProjectId == p.Id && s.EndTime != null).Sum(s => s.Duration);
                var pProgressPercent = pTasks.Count > 0 ? (int)Math.Round((double)pCompleted / pTasks.Count * 100) : 0;
                return new
                {
                    id = p.Id,
                    name = p.Name,
                    description = p.Description,
                    color = p.Color,
                    status = p.Status.ToString(),
                    clientName = p.ClientName,
                    totalTasks = pTasks.Count,
                    completedTasks = pCompleted,
                    inProgressTasks = pInProgress,
                    reviewTasks = pReview,
                    todoTasks = pTodo,
                    overdueTasks = pOverdue,
                    progressPercent = pProgressPercent,
                    totalHours = Math.Round(pDurationSec / 3600.0, 1),
                    deadline = p.Deadline
                };
            })
            .OrderBy(p => p.name)
            .ToList();

        var statusDistribution = new[]
        {
            new { status = "Done", label = "Selesai", count = completedTasks, color = "#10B981" },
            new { status = "InProgress", label = "Dikerjakan", count = inProgressTasks, color = "#3B82F6" },
            new { status = "Review", label = "Review", count = reviewTasks, color = "#8B5CF6" },
            new { status = "Todo", label = "Antrean (Todo)", count = todoTasks, color = "#6366F1" },
            new { status = "Overdue", label = "Terlambat", count = user.AssignedTasks.Count(t => t.Status == Domain.Enums.TaskStatus.Overdue), color = "#EF4444" },
        }.Where(x => x.count > 0).ToList();

        var priorityDistribution = new[]
        {
            new { priority = "Critical", label = "Kritis", count = user.AssignedTasks.Count(t => t.Priority == Domain.Enums.TaskPriority.Critical), color = "#EF4444" },
            new { priority = "High", label = "Tinggi", count = user.AssignedTasks.Count(t => t.Priority == Domain.Enums.TaskPriority.High), color = "#F59E0B" },
            new { priority = "Medium", label = "Sedang", count = user.AssignedTasks.Count(t => t.Priority == Domain.Enums.TaskPriority.Medium), color = "#3B82F6" },
            new { priority = "Low", label = "Rendah", count = user.AssignedTasks.Count(t => t.Priority == Domain.Enums.TaskPriority.Low), color = "#10B981" },
        };

        var projectDistribution = projectsList.Select(p => new
        {
            projectId = p.id,
            projectName = p.name,
            projectColor = p.color,
            totalTasks = p.totalTasks,
            doneTasks = p.completedTasks,
            inProgressTasks = p.inProgressTasks,
            reviewTasks = p.reviewTasks,
            todoTasks = p.todoTasks,
            overdueTasks = p.overdueTasks,
            totalHours = p.totalHours
        }).ToList();

        var recentSessions = user.WorkSessions
            .Where(s => s.EndTime != null)
            .OrderByDescending(s => s.StartTime)
            .Take(20)
            .Select(s => new
            {
                id = s.Id,
                taskId = s.TaskId,
                taskTitle = s.Task != null ? s.Task.Title : "Tugas #" + s.TaskId,
                projectName = s.Task?.Project != null ? s.Task.Project.Name : null,
                projectColor = s.Task?.Project != null ? s.Task.Project.Color : "#6366F1",
                startTime = s.StartTime,
                endTime = s.EndTime,
                duration = s.Duration,
                durationHours = Math.Round(s.Duration / 3600.0, 2),
                notes = s.Notes
            })
            .ToList();

        return controller.Ok(new
        {
            success = true,
            data = new
            {
                id = user.Id,
                fullName = user.FullName,
                email = user.Email ?? string.Empty,
                jobTitle = user.JobTitle,
                avatarColor = user.AvatarColor,
                profilePictureUrl = user.ProfilePictureUrl,
                coverPictureUrl = user.CoverPictureUrl,
                companyId = user.CompanyId,
                companyName = user.Company?.Name,
                companyCode = user.Company?.Code,
                isApproved = user.IsApproved,
                roles = memberRoles,
                canPurgeData = isUserAdmin || isUserPurgeAdmin,
                phoneNumber = user.PhoneNumber,
                createdAt = user.CreatedAt,
                lastLoginAt,
                isActive = user.IsActive,
                resignedAt = user.ResignedAt,
                resignationReason = user.ResignationReason,
                relationshipType,
                canManage,
                gender = user.Gender,
                religion = user.Religion,
                hobby = user.Hobby,
                careers = user.Careers
                    .OrderByDescending(c => c.IsCurrent)
                    .ThenByDescending(c => c.StartYear)
                    .ThenByDescending(c => c.StartMonth)
                    .ThenBy(c => c.OrderIndex)
                    .Select(c => new
                    {
                        id = c.Id,
                        companyName = c.CompanyName,
                        startYear = c.StartYear,
                        startMonth = c.StartMonth,
                        endYear = c.EndYear,
                        endMonth = c.EndMonth,
                        isCurrent = c.IsCurrent,
                        jobTitle = c.JobTitle,
                        position = c.Position,
                        description = c.Description
                    })
                    .ToList(),
                skills = user.Skills
                    .OrderBy(s => s.OrderIndex)
                    .ThenByDescending(s => s.Percentage)
                    .ThenBy(s => s.Id)
                    .Select(s => new
                    {
                        id = s.Id,
                        name = s.Name,
                        percentage = s.Percentage
                    })
                    .ToList(),
                kpi = new
                {
                    totalTasks,
                    completedTasks,
                    inProgressTasks,
                    reviewTasks,
                    todoTasks,
                    overdueTasks,
                    totalHours,
                    completionRate
                },
                charts = new
                {
                    statusDistribution,
                    priorityDistribution,
                    projectDistribution
                },
                tasks = tasksList,
                projects = projectsList,
                recentSessions
            }
        });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateMember(string id, [FromBody] UpdateMemberRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            return BadRequest(new { success = false, message = "Nama lengkap tidak boleh kosong." });
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound(new { success = false, message = "Anggota tidak ditemukan." });
        }

        // Validasi hak akses: Hanya Administrator atau pemilik akun sendiri
        if (!_tenantService.IsAdmin && _tenantService.UserId != id)
        {
            return Forbid();
        }

        // Validasi tenant bagi non-superadmin
        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && user.CompanyId.HasValue && user.CompanyId != userCompanyId)
        {
            return Forbid();
        }

        user.FullName = request.FullName.Trim();
        user.JobTitle = request.JobTitle.Trim();
        if (request.PhoneNumber != null)
        {
            user.PhoneNumber = request.PhoneNumber.Trim();
        }
        if (!string.IsNullOrWhiteSpace(request.AvatarColor))
        {
            user.AvatarColor = request.AvatarColor;
        }
        if (request.Gender != null)
        {
            var (isValidGender, normalizedGender) = ProfileController.NormalizeGender(request.Gender);
            if (!isValidGender)
            {
                return BadRequest(new { success = false, message = "Jenis kelamin harus dipilih antara Laki-laki atau Perempuan." });
            }
            user.Gender = normalizedGender;
        }
        if (request.Religion != null)
        {
            user.Religion = string.IsNullOrWhiteSpace(request.Religion) ? null : request.Religion.Trim();
        }
        if (request.Hobby != null)
        {
            user.Hobby = string.IsNullOrWhiteSpace(request.Hobby) ? null : request.Hobby.Trim();
        }

        // Admin dapat memperbarui alamat email pengguna
        if (_tenantService.IsAdmin && !string.IsNullOrWhiteSpace(request.Email))
        {
            var cleanEmail = request.Email.Trim().ToLowerInvariant();
            if (!cleanEmail.Contains('@'))
            {
                return BadRequest(new { success = false, message = "Format alamat email tidak valid." });
            }
            var emailExists = await _context.Users.AnyAsync(u => u.Id != id && u.Email != null && u.Email.ToLower() == cleanEmail);
            if (emailExists)
            {
                return BadRequest(new { success = false, message = $"Alamat email '{cleanEmail}' sudah digunakan oleh pengguna lain." });
            }
            user.Email = cleanEmail;
            user.NormalizedEmail = cleanEmail.ToUpperInvariant();
            user.UserName = cleanEmail;
            user.NormalizedUserName = cleanEmail.ToUpperInvariant();
        }

        // Hanya SuperAdmin yang dapat memindahkan / mengubah CompanyId
        if (request.CompanyId.HasValue && request.CompanyId.Value > 0 && request.CompanyId.Value != user.CompanyId)
        {
            if (!_tenantService.IsSuperAdmin)
            {
                return StatusCode(403, new { success = false, message = "Hanya Super Administrator yang dapat memindahkan anggota ke perusahaan lain." });
            }
            var companyExists = await _context.Companies.AnyAsync(c => c.Id == request.CompanyId.Value);
            if (!companyExists)
            {
                return BadRequest(new { success = false, message = "Perusahaan target tidak valid." });
            }
            user.CompanyId = request.CompanyId.Value;

            // Selaraskan juga seluruh tugas (tasks) yang ditugaskan kepada anggota ini ke perusahaan yang baru
            var memberTasks = await _context.Tasks.Where(t => t.AssignedToUserId == id).ToListAsync();
            foreach (var t in memberTasks)
            {
                t.CompanyId = request.CompanyId.Value;
            }
        }

        // Admin dapat memberikan hak akses khusus: Administrator, DataPurgeAdmin (khusus cleaning/purging), atau Member
        if (_tenantService.IsAdmin && (!string.IsNullOrWhiteSpace(request.Role) || request.CanPurgeData.HasValue))
        {
            var isTargetSuperAdmin = id == "usr-superadmin" || (user.Email != null && user.Email.Equals("admin@trackerkerja.local", StringComparison.OrdinalIgnoreCase));
            var adminRole = await _context.Roles.FirstOrDefaultAsync(r => r.Id == "r-admin" || r.Name == "Administrator");
            var adminRoleId = adminRole?.Id ?? "r-admin";
            
            var purgeRole = await _context.Roles.FirstOrDefaultAsync(r => r.Id == "r-purge-admin" || r.Name == "DataPurgeAdmin");
            if (purgeRole == null)
            {
                purgeRole = new AppRole
                {
                    Id = "r-purge-admin",
                    Name = "DataPurgeAdmin",
                    NormalizedName = "DATAPURGEADMIN"
                };
                _context.Roles.Add(purgeRole);
                await _context.SaveChangesAsync();
            }

            var currentAdminRole = await _context.UserRoles.FirstOrDefaultAsync(ur => ur.UserId == id && ur.RoleId == adminRoleId);
            var currentPurgeRole = await _context.UserRoles.FirstOrDefaultAsync(ur => ur.UserId == id && ur.RoleId == purgeRole.Id);

            var pmRole = await _context.Roles.FirstOrDefaultAsync(r => r.Id == "r-pm" || r.Name == "Project Manager" || r.Name == "ProjectManager");
            if (pmRole == null)
            {
                pmRole = new AppRole { Id = "r-pm", Name = "Project Manager", NormalizedName = "PROJECT MANAGER" };
                _context.Roles.Add(pmRole);
                await _context.SaveChangesAsync();
            }
            var currentPmRole = await _context.UserRoles.FirstOrDefaultAsync(ur => ur.UserId == id && ur.RoleId == pmRole.Id);

            var reqRole = request.Role?.Trim();
            if (string.Equals(reqRole, "Administrator", StringComparison.OrdinalIgnoreCase) || string.Equals(reqRole, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                if (currentAdminRole == null)
                {
                    _context.UserRoles.Add(new AppUserRole { UserId = id, RoleId = adminRoleId });
                }
                if (currentPmRole != null) _context.UserRoles.Remove(currentPmRole);
                if (currentPurgeRole != null) _context.UserRoles.Remove(currentPurgeRole);
            }
            else if (string.Equals(reqRole, "Project Manager", StringComparison.OrdinalIgnoreCase) || string.Equals(reqRole, "ProjectManager", StringComparison.OrdinalIgnoreCase) || string.Equals(reqRole, "PM", StringComparison.OrdinalIgnoreCase))
            {
                if (currentPmRole == null)
                {
                    _context.UserRoles.Add(new AppUserRole { UserId = id, RoleId = pmRole.Id });
                }
                if (currentAdminRole != null && !isTargetSuperAdmin) _context.UserRoles.Remove(currentAdminRole);
                if (currentPurgeRole != null) _context.UserRoles.Remove(currentPurgeRole);
            }
            else if (string.Equals(reqRole, "DataPurgeAdmin", StringComparison.OrdinalIgnoreCase) || (request.CanPurgeData == true && reqRole != "Administrator"))
            {
                if (currentPurgeRole == null)
                {
                    _context.UserRoles.Add(new AppUserRole { UserId = id, RoleId = purgeRole.Id });
                }
                if (currentAdminRole != null && !isTargetSuperAdmin) _context.UserRoles.Remove(currentAdminRole);
                if (currentPmRole != null) _context.UserRoles.Remove(currentPmRole);
            }
            else if (string.Equals(reqRole, "Staff", StringComparison.OrdinalIgnoreCase) || string.Equals(reqRole, "Member", StringComparison.OrdinalIgnoreCase) || request.CanPurgeData == false)
            {
                if (currentPurgeRole != null) _context.UserRoles.Remove(currentPurgeRole);
                if (currentPmRole != null) _context.UserRoles.Remove(currentPmRole);
                if (currentAdminRole != null && !isTargetSuperAdmin) _context.UserRoles.Remove(currentAdminRole);
            }
        }

        await _context.SaveChangesAsync();

        var updatedIsAdmin = user.Id == "usr-superadmin" ||
                             await _context.UserRoles.AnyAsync(ur => ur.UserId == user.Id && (ur.RoleId == "r-admin" || _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Administrator"))) ||
                             (user.Email != null && user.Email.Equals("admin@trackerkerja.local", StringComparison.OrdinalIgnoreCase)) ||
                             user.JobTitle.Contains("Admin", StringComparison.OrdinalIgnoreCase);
        var updatedIsPurgeAdmin = await _context.UserRoles.AnyAsync(ur => ur.UserId == user.Id && (ur.RoleId == "r-purge-admin" || _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == "DataPurgeAdmin")));
        var updatedRoles = new List<string>();
        if (updatedIsAdmin) updatedRoles.Add("Administrator");
        if (updatedIsPurgeAdmin && !updatedIsAdmin) updatedRoles.Add("DataPurgeAdmin");
        if (updatedRoles.Count == 0) updatedRoles.Add("Member");

        return Ok(new
        {
            success = true,
            message = $"Data profil {user.FullName} berhasil diperbarui.",
            data = new
            {
                user.Id,
                user.FullName,
                user.Email,
                user.JobTitle,
                user.PhoneNumber,
                user.AvatarColor,
                user.CompanyId,
                roles = updatedRoles,
                canPurgeData = updatedIsAdmin || updatedIsPurgeAdmin
            }
        });
    }

    [HttpPost("{id}/approve")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> ApproveMember(string id, [FromBody] ApproveMemberRequest? request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound(new { success = false, message = "Pengguna tidak ditemukan." });

        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && user.CompanyId.HasValue && user.CompanyId != userCompanyId)
        {
            return Forbid();
        }

        user.IsApproved = true;
        user.ApprovedAt = DateTimeOffset.UtcNow;
        user.ApprovedByUserId = _tenantService.UserId;
        user.RejectionReason = null;

        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = $"Akun {user.FullName} berhasil disetujui." });
    }

    [HttpPost("{id}/reject")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> RejectMember(string id, [FromBody] RejectMemberRequest request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound(new { success = false, message = "Pengguna tidak ditemukan." });

        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && user.CompanyId.HasValue && user.CompanyId != userCompanyId)
        {
            return Forbid();
        }

        user.RejectionReason = request.RejectionReason;
        user.IsApproved = false;

        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = $"Pendaftaran {user.FullName} telah ditolak." });
    }

    [HttpPost("{id}/unlock")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> UnlockMember(string id)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound(new { success = false, message = "Pengguna tidak ditemukan." });

        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && user.CompanyId.HasValue && user.CompanyId != userCompanyId)
        {
            return Forbid();
        }

        user.AccessFailedCount = 0;
        user.LockoutEnd = null;

        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = $"Kunci akun {user.FullName} berhasil dibuka." });
    }

    [HttpPost("{id}/reset-password")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> ResetPassword(string id, [FromBody] AdminResetPasswordRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
        {
            return BadRequest(new { success = false, message = "Kata sandi baru minimal 6 karakter." });
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound(new { success = false, message = "Pengguna tidak ditemukan." });

        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && user.CompanyId.HasValue && user.CompanyId != userCompanyId)
        {
            return Forbid();
        }

        user.PasswordHash = PasswordHasher.HashPassword(request.NewPassword);
        user.AccessFailedCount = 0;
        user.LockoutEnd = null;

        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = $"Kata sandi untuk {user.FullName} berhasil direset." });
    }

    [HttpDelete("{id}/permanent")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> DeleteMemberPermanently(string id, [FromBody] DeleteMemberConfirmationRequest? request = null)
    {
        if (id == "usr-superadmin" || id == _tenantService.UserId)
        {
            return BadRequest(new { success = false, message = "Akun Administrator aktif / Superadmin tidak dapat dihapus." });
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return NotFound(new { success = false, message = "Pengguna tidak ditemukan." });

        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && user.CompanyId.HasValue && user.CompanyId != userCompanyId)
        {
            return Forbid();
        }

        if (request != null && !string.IsNullOrWhiteSpace(request.TargetFullName))
        {
            if (!string.Equals(request.TargetFullName.Trim(), user.FullName.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { success = false, message = "Konfirmasi nama lengkap tidak sesuai." });
            }
        }

        // Bebaskan tugas yang terikat dengan pengguna target
        var userTasks = await _context.Tasks.Where(t => t.AssignedToUserId == id).ToListAsync();
        foreach (var t in userTasks)
        {
            t.AssignedToUserId = null;
        }

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = $"Akun {user.FullName} telah dihapus permanen dari sistem." });
    }

    [HttpGet("admin-group")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> GetAdminGroup()
    {
        var adminRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Administrator" || r.Id == "r-admin");
        var adminRoleId = adminRole?.Id ?? "r-admin";

        var adminUserIds = await _context.UserRoles
            .Where(ur => ur.RoleId == adminRoleId)
            .Select(ur => ur.UserId)
            .ToListAsync();

        var adminQuery = _context.Users
            .AsNoTracking()
            .Where(u => adminUserIds.Contains(u.Id) || u.Id == "usr-superadmin" || (u.Email != null && u.Email.ToLower() == "admin@trackerkerja.local") || u.JobTitle.Contains("Admin"));

        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue)
        {
            adminQuery = adminQuery.Where(u => u.CompanyId == userCompanyId.Value);
        }

        var adminUsers = await adminQuery
            .OrderBy(u => u.FullName)
            .Select(u => new AdminGroupMemberDto(
                u.Id,
                u.FullName,
                u.Email ?? string.Empty,
                u.JobTitle,
                u.AvatarColor,
                u.CreatedAt
            ))
            .ToListAsync();

        return Ok(new { success = true, data = adminUsers });
    }

    [HttpPost("admin-group/add")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> AddToAdminGroup([FromBody] AdminGroupEmailRequest request)
    {
        if (string.IsNullOrWhiteSpace(request?.Email))
        {
            return BadRequest(new { success = false, message = "Email pengguna tidak boleh kosong." });
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var targetUser = await _context.Users.FirstOrDefaultAsync(u => u.Email != null && u.Email.ToLower() == normalizedEmail);

        if (targetUser == null)
        {
            return NotFound(new { success = false, message = $"Pengguna dengan email '{request.Email}' tidak ditemukan dalam sistem." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && targetUser.CompanyId.HasValue && targetUser.CompanyId != userCompanyId)
        {
            return StatusCode(403, new { success = false, message = "Anda hanya dapat mengelola hak akses administrator dalam perusahaan Anda sendiri." });
        }

        var adminRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Administrator" || r.Id == "r-admin");
        if (adminRole == null)
        {
            adminRole = new AppRole
            {
                Id = "r-admin",
                Name = "Administrator",
                NormalizedName = "ADMINISTRATOR"
            };
            _context.Roles.Add(adminRole);
            await _context.SaveChangesAsync();
        }

        var isAlreadyAdmin = await _context.UserRoles.AnyAsync(ur => ur.UserId == targetUser.Id && ur.RoleId == adminRole.Id);
        if (!isAlreadyAdmin)
        {
            _context.UserRoles.Add(new AppUserRole
            {
                UserId = targetUser.Id,
                RoleId = adminRole.Id
            });
        }

        if (!targetUser.JobTitle.Contains("Admin", StringComparison.OrdinalIgnoreCase))
        {
            targetUser.JobTitle = string.IsNullOrWhiteSpace(targetUser.JobTitle) ? "Administrator" : $"{targetUser.JobTitle} (Admin)";
        }
        targetUser.IsApproved = true;
        targetUser.ApprovedAt ??= DateTimeOffset.UtcNow;
        targetUser.ConcurrencyStamp = Guid.NewGuid().ToString();

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Hak akses Administrator berhasil diberikan kepada {targetUser.FullName} ({targetUser.Email}).",
            data = new AdminGroupMemberDto(
                targetUser.Id,
                targetUser.FullName,
                targetUser.Email ?? string.Empty,
                targetUser.JobTitle,
                targetUser.AvatarColor,
                targetUser.CreatedAt
            )
        });
    }

    [HttpPost("admin-group/remove")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> RemoveFromAdminGroup([FromBody] AdminGroupEmailRequest request)
    {
        if (string.IsNullOrWhiteSpace(request?.Email))
        {
            return BadRequest(new { success = false, message = "Email pengguna tidak boleh kosong." });
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (normalizedEmail == "admin@trackerkerja.local")
        {
            return BadRequest(new { success = false, message = "Akun Super Administrator utama sistem tidak dapat dicabut hak aksesnya." });
        }

        var targetUser = await _context.Users.FirstOrDefaultAsync(u => u.Email != null && u.Email.ToLower() == normalizedEmail);
        if (targetUser == null)
        {
            return NotFound(new { success = false, message = $"Pengguna dengan email '{request.Email}' tidak ditemukan." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && targetUser.CompanyId.HasValue && targetUser.CompanyId != userCompanyId)
        {
            return StatusCode(403, new { success = false, message = "Anda hanya dapat mengelola hak akses administrator dalam perusahaan Anda sendiri." });
        }

        if (targetUser.Id == "usr-superadmin" || targetUser.Id == _tenantService.UserId)
        {
            return BadRequest(new { success = false, message = "Anda tidak dapat mencabut hak akses administrator akun Anda sendiri." });
        }

        var adminRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Administrator" || r.Id == "r-admin");
        var adminRoleId = adminRole?.Id ?? "r-admin";

        var userRole = await _context.UserRoles.FirstOrDefaultAsync(ur => ur.UserId == targetUser.Id && ur.RoleId == adminRoleId);
        if (userRole != null)
        {
            _context.UserRoles.Remove(userRole);
        }

        if (targetUser.JobTitle.EndsWith(" (Admin)", StringComparison.OrdinalIgnoreCase))
        {
            targetUser.JobTitle = targetUser.JobTitle.Substring(0, targetUser.JobTitle.Length - " (Admin)".Length).Trim();
        }
        else if (targetUser.JobTitle.Equals("Administrator", StringComparison.OrdinalIgnoreCase))
        {
            targetUser.JobTitle = "Staff Member";
        }
        targetUser.ConcurrencyStamp = Guid.NewGuid().ToString();

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Hak akses Administrator untuk {targetUser.FullName} ({targetUser.Email}) telah berhasil dicabut."
        });
    }

    [HttpPost("bulk-change-company")]
    public async Task<IActionResult> BulkChangeCompany([FromBody] BulkChangeCompanyRequest request)
    {
        if (!_tenantService.IsSuperAdmin) return Forbid();

        if (request.UserIds == null || request.UserIds.Count == 0)
        {
            return BadRequest(new { success = false, message = "Daftar pengguna tidak boleh kosong." });
        }

        var targetCompany = await _context.Companies.FirstOrDefaultAsync(c => c.Id == request.TargetCompanyId);
        if (targetCompany == null)
        {
            return BadRequest(new { success = false, message = "Perusahaan tujuan tidak ditemukan." });
        }

        var users = await _context.Users
            .Where(u => request.UserIds.Contains(u.Id))
            .ToListAsync();

        if (users.Count == 0)
        {
            return BadRequest(new { success = false, message = "Tidak ada pengguna valid yang ditemukan." });
        }

        foreach (var u in users)
        {
            u.CompanyId = request.TargetCompanyId;
        }

        // Perbarui seluruh tugas dari anggota-anggota tersebut ke perusahaan tujuan
        var tasks = await _context.Tasks
            .Where(t => t.AssignedToUserId != null && request.UserIds.Contains(t.AssignedToUserId))
            .ToListAsync();

        foreach (var t in tasks)
        {
            t.CompanyId = request.TargetCompanyId;
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"{users.Count} anggota dan {tasks.Count} tugas berhasil dipindahkan ke {targetCompany.Name} ({targetCompany.Code}).",
            updatedUserCount = users.Count,
            updatedTaskCount = tasks.Count
        });
    }

    [HttpPost]
    public async Task<IActionResult> CreateMember([FromBody] CreateMemberRequest request)
    {
        await EnsureUserSchemaAsync();

        var isSystemAdmin = await IsUserSystemAdminAsync();
        if (!isSystemAdmin)
        {
            return StatusCode(403, new { success = false, message = "Hanya Administrator aplikasi yang dapat menambahkan anggota tim langsung." });
        }

        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            return BadRequest(new { success = false, message = "Nama lengkap anggota tim wajib diisi." });
        }

        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
        {
            return BadRequest(new { success = false, message = "Alamat email korporat tidak valid." });
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
        {
            return BadRequest(new { success = false, message = "Kata sandi awal minimal 6 karakter." });
        }

        if (string.IsNullOrWhiteSpace(request.JobTitle))
        {
            return BadRequest(new { success = false, message = "Jabatan atau posisi wajib diisi." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        int targetCompanyId = request.CompanyId;
        if (!_tenantService.IsSuperAdmin)
        {
            if (!userCompanyId.HasValue)
            {
                return BadRequest(new { success = false, message = "Pengguna tidak terhubung dengan perusahaan manapun." });
            }
            if (request.CompanyId > 0 && request.CompanyId != userCompanyId.Value)
            {
                return StatusCode(403, new { success = false, message = "Anda hanya dapat menambahkan anggota tim ke perusahaan Anda sendiri." });
            }
            targetCompanyId = userCompanyId.Value;
        }

        if (targetCompanyId <= 0)
        {
            return BadRequest(new { success = false, message = "Perusahaan korporat wajib dipilih." });
        }

        var company = await _context.Companies.FirstOrDefaultAsync(c => c.Id == targetCompanyId);
        if (company == null)
        {
            return BadRequest(new { success = false, message = "Perusahaan tidak ditemukan." });
        }

        var cleanEmail = request.Email.Trim().ToLowerInvariant();
        var emailExists = await _context.Users.AnyAsync(u => u.Email != null && u.Email.ToLower() == cleanEmail);
        if (emailExists)
        {
            return BadRequest(new { success = false, message = $"Alamat email '{cleanEmail}' sudah digunakan oleh pengguna lain." });
        }

        var newUserId = Guid.NewGuid().ToString();
        var newUser = new AppUser
        {
            Id = newUserId,
            FullName = request.FullName.Trim(),
            Email = cleanEmail,
            NormalizedEmail = cleanEmail.ToUpperInvariant(),
            UserName = cleanEmail,
            NormalizedUserName = cleanEmail.ToUpperInvariant(),
            JobTitle = request.JobTitle.Trim(),
            CompanyId = targetCompanyId,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            AvatarColor = string.IsNullOrWhiteSpace(request.AvatarColor) ? "#6366F1" : request.AvatarColor.Trim(),
            PasswordHash = PasswordHasher.HashPassword(request.Password),
            IsApproved = true,
            ApprovedAt = DateTimeOffset.UtcNow,
            ApprovedByUserId = _tenantService.UserId,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            EmailConfirmed = true
        };

        _context.Users.Add(newUser);

        // Assign Role
        var role = request.Role?.Trim() ?? "Staff";
        if (role.Equals("Administrator", StringComparison.OrdinalIgnoreCase) || role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
        {
            var adminRole = await _context.Roles.FirstOrDefaultAsync(r => r.Id == "r-admin" || r.Name == "Administrator");
            var adminRoleId = adminRole?.Id ?? "r-admin";
            _context.UserRoles.Add(new AppUserRole { UserId = newUserId, RoleId = adminRoleId });
        }
        else if (role.Equals("Project Manager", StringComparison.OrdinalIgnoreCase) || role.Equals("ProjectManager", StringComparison.OrdinalIgnoreCase) || role.Equals("PM", StringComparison.OrdinalIgnoreCase))
        {
            var pmRole = await _context.Roles.FirstOrDefaultAsync(r => r.Id == "r-pm" || r.Name == "Project Manager" || r.Name == "ProjectManager");
            var pmRoleId = pmRole?.Id ?? "r-pm";
            _context.UserRoles.Add(new AppUserRole { UserId = newUserId, RoleId = pmRoleId });
        }
        else if (role.Equals("DataPurgeAdmin", StringComparison.OrdinalIgnoreCase))
        {
            var purgeRole = await _context.Roles.FirstOrDefaultAsync(r => r.Id == "r-purge-admin" || r.Name == "DataPurgeAdmin");
            var purgeRoleId = purgeRole?.Id ?? "r-purge-admin";
            _context.UserRoles.Add(new AppUserRole { UserId = newUserId, RoleId = purgeRoleId });
        }

        // Direct Task Assignments
        var assignedTasksCount = 0;
        if (request.AssignedTaskIds != null && request.AssignedTaskIds.Count > 0)
        {
            var tasksToAssign = await _context.Tasks
                .Where(t => request.AssignedTaskIds.Contains(t.Id) && (_tenantService.IsSuperAdmin || t.CompanyId == targetCompanyId))
                .ToListAsync();

            foreach (var t in tasksToAssign)
            {
                t.AssignedToUserId = newUserId;
                t.CompanyId = targetCompanyId;
                assignedTasksCount++;
            }
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Anggota tim {newUser.FullName} berhasil didaftarkan dan diaktifkan langsung ke {company.Name} ({company.Code})." +
                      (assignedTasksCount > 0 ? $" ({assignedTasksCount} tugas langsung dialokasikan)." : ""),
            data = new
            {
                newUser.Id,
                newUser.FullName,
                newUser.Email,
                newUser.JobTitle,
                newUser.CompanyId,
                companyName = company.Name,
                companyCode = company.Code,
                newUser.IsApproved,
                newUser.IsActive,
                assignedTasksCount
            }
        });
    }

    [HttpPost("{id}/deactivate")]
    public async Task<IActionResult> DeactivateMember(string id, [FromBody] DeactivateMemberRequest? request = null)
    {
        await EnsureUserSchemaAsync();

        var isAuthorized = await IsUserProjectManagerOrAdminAsync();
        if (!isAuthorized)
        {
            return StatusCode(403, new { success = false, message = "Hanya Project Manager dan Administrator yang dapat menonaktifkan akun anggota tim." });
        }

        if (id == "usr-superadmin" || id == _tenantService.UserId)
        {
            return BadRequest(new { success = false, message = "Akun Super Administrator atau akun Anda sendiri tidak dapat dinonaktifkan." });
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound(new { success = false, message = "Pengguna tidak ditemukan." });
        }

        // Isolasi multi-tenant bagi Project Manager & Corporate Administrator
        if (!_tenantService.IsSuperAdmin)
        {
            var myCompanyId = await GetUserCompanyIdAsync();
            if (myCompanyId.HasValue && user.CompanyId.HasValue && user.CompanyId != myCompanyId)
            {
                return StatusCode(403, new { success = false, message = "Anda hanya dapat menonaktifkan staf dalam perusahaan Anda sendiri." });
            }
        }

        user.IsActive = false;
        user.ResignedAt = DateTimeOffset.UtcNow;
        user.ResignationReason = string.IsNullOrWhiteSpace(request?.Reason) ? "Resign / Dinonaktifkan" : request.Reason.Trim();
        user.LockoutEnd = DateTimeOffset.UtcNow.AddYears(100);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Akun {user.FullName} telah berhasil dinonaktifkan dengan status Resign.",
            data = new
            {
                user.Id,
                user.FullName,
                user.IsActive,
                user.ResignedAt,
                user.ResignationReason
            }
        });
    }

    [HttpPost("{id}/activate")]
    public async Task<IActionResult> ActivateMember(string id)
    {
        await EnsureUserSchemaAsync();

        var isAuthorized = await IsUserProjectManagerOrAdminAsync();
        if (!isAuthorized)
        {
            return StatusCode(403, new { success = false, message = "Hanya Project Manager dan Administrator yang dapat mengaktifkan kembali akun anggota tim." });
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound(new { success = false, message = "Pengguna tidak ditemukan." });
        }

        // Isolasi multi-tenant bagi Project Manager & Corporate Administrator
        if (!_tenantService.IsSuperAdmin)
        {
            var myCompanyId = await GetUserCompanyIdAsync();
            if (myCompanyId.HasValue && user.CompanyId.HasValue && user.CompanyId != myCompanyId)
            {
                return StatusCode(403, new { success = false, message = "Anda hanya dapat mengaktifkan staf dalam perusahaan Anda sendiri." });
            }
        }

        user.IsActive = true;
        user.ResignedAt = null;
        user.ResignationReason = null;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Akun {user.FullName} telah berhasil diaktifkan kembali.",
            data = new
            {
                user.Id,
                user.FullName,
                user.IsActive
            }
        });
    }

    [HttpPost("{id}/assign-tasks")]
    public async Task<IActionResult> AssignMemberTasks(string id, [FromBody] AssignMemberProjectsTasksRequest request)
    {
        var isAuthorized = await IsUserProjectManagerOrAdminAsync();
        if (!isAuthorized)
        {
            return StatusCode(403, new { success = false, message = "Hanya Project Manager dan Administrator yang dapat melakukan penugasan (assignment) tugas." });
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
        {
            return NotFound(new { success = false, message = "Pengguna tidak ditemukan." });
        }

        if (!_tenantService.IsSuperAdmin)
        {
            var myCompanyId = await GetUserCompanyIdAsync();
            if (myCompanyId.HasValue && user.CompanyId.HasValue && user.CompanyId != myCompanyId)
            {
                return StatusCode(403, new { success = false, message = "Anda hanya dapat memberikan assignment kepada staf dalam perusahaan Anda sendiri." });
            }
        }

        var assignedCount = 0;
        if (request.TaskIds != null && request.TaskIds.Count > 0)
        {
            var tasks = await _context.Tasks
                .Where(t => request.TaskIds.Contains(t.Id) && (_tenantService.IsSuperAdmin || t.CompanyId == user.CompanyId))
                .ToListAsync();
            foreach (var t in tasks)
            {
                t.AssignedToUserId = user.Id;
                if (user.CompanyId.HasValue)
                {
                    t.CompanyId = user.CompanyId.Value;
                }
                assignedCount++;
            }
            await _context.SaveChangesAsync();
        }

        return Ok(new
        {
            success = true,
            message = $"{assignedCount} tugas berhasil dialokasikan kepada {user.FullName}.",
            assignedCount
        });
    }
}
