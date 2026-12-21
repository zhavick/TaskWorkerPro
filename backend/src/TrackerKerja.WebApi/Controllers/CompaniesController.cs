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
[Route("api/companies")]
[Authorize]
public class CompaniesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _tenantService;

    public CompaniesController(AppDbContext context, ICurrentTenantService tenantService)
    {
        _context = context;
        _tenantService = tenantService;
    }

    private bool CheckIsAdmin()
    {
        return _tenantService.IsAdmin ||
               (User?.Identity?.IsAuthenticated == true && (User?.IsInRole("Administrator") ?? false));
    }

    private async Task<int?> ResolveUserCompanyIdAsync()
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
    public async Task<IActionResult> GetCompanies([FromQuery] string? search = null)
    {
        var query = _context.Companies
            .Include(c => c.CreatedByCompany)
            .Include(c => c.Users)
            .Include(c => c.Projects)
            .Include(c => c.Tasks)
            .AsNoTracking()
            .AsQueryable();

        var userCompanyId = await ResolveUserCompanyIdAsync();
        CompanyRelationshipSummary? rel = null;

        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue)
        {
            rel = await CompanyRelationshipHelper.GetRelatedCompaniesAsync(_context, userCompanyId.Value);
            var allowedIds = new HashSet<int>(rel.AllConnectedCompanyIds) { userCompanyId.Value };
            query = query.Where(c => allowedIds.Contains(c.Id));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(c => c.Name.ToLower().Contains(s) || c.Code.ToLower().Contains(s));
        }

        var rawCompanies = await query.OrderBy(c => c.Name).ToListAsync();
        var companies = rawCompanies.Select(c => new CompanyDto(
                c.Id,
                c.Name,
                c.Code,
                c.Description,
                c.Address,
                c.ContactEmail,
                c.CreatedAt,
                c.Users.Count(u => u.IsApproved),
                c.Projects.Count(),
                c.Tasks.Count(),
                c.EnableDms,
                c.EnableTicketing,
                c.EnableInvoicing,
                c.MaxStorageSizeBytes,
                c.MaxUploadFileSizeBytes,
                c.CreatedByCompanyId,
                c.CreatedByCompany?.Name,
                userCompanyId.HasValue
                    ? (c.Id == userCompanyId.Value ? "Own" : CompanyRelationshipHelper.GetRelationshipLabel(userCompanyId, c.Id, rel))
                    : "Own",
                c.EnableWorkload,
                c.EnableSignOff
            ))
            .ToList();

        return Ok(new { success = true, data = companies });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetCompanyById(int id)
    {
        var company = await _context.Companies
            .Include(c => c.CreatedByCompany)
            .Include(c => c.Users)
            .Include(c => c.Projects)
            .Include(c => c.Tasks)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (company == null)
        {
            return NotFound(new { success = false, message = "Perusahaan tidak ditemukan." });
        }

        var userCompanyId = await ResolveUserCompanyIdAsync();
        CompanyRelationshipSummary? rel = null;
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && id != userCompanyId.Value)
        {
            rel = await CompanyRelationshipHelper.GetRelatedCompaniesAsync(_context, userCompanyId.Value);
            if (!rel.AllConnectedCompanyIds.Contains(id))
            {
                return StatusCode(403, new { success = false, message = "Anda tidak berhak mengakses data perusahaan lain." });
            }
        }

        var dto = new CompanyDto(
            company.Id,
            company.Name,
            company.Code,
            company.Description,
            company.Address,
            company.ContactEmail,
            company.CreatedAt,
            company.Users.Count(u => u.IsApproved),
            company.Projects.Count(),
            company.Tasks.Count(),
            company.EnableDms,
            company.EnableTicketing,
            company.EnableInvoicing,
            company.MaxStorageSizeBytes,
            company.MaxUploadFileSizeBytes,
            company.CreatedByCompanyId,
            company.CreatedByCompany?.Name,
            userCompanyId.HasValue
                ? (company.Id == userCompanyId.Value ? "Own" : CompanyRelationshipHelper.GetRelationshipLabel(userCompanyId, company.Id, rel))
                : "Own",
            company.EnableWorkload,
            company.EnableSignOff
        );

        return Ok(new { success = true, data = dto });
    }

    [HttpPost]
    public async Task<IActionResult> CreateCompany([FromBody] CreateCompanyRequest request)
    {
        if (!_tenantService.IsSuperAdmin && !CheckIsAdmin() && !_tenantService.IsProjectManager)
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { success = false, message = "Nama perusahaan wajib diisi." });
        }

        var cleanCode = (request.Code ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(cleanCode))
        {
            cleanCode = new string(request.Name.Split(' ').Select(w => w.FirstOrDefault()).Where(ch => char.IsLetterOrDigit(ch)).Take(4).ToArray()).ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(cleanCode)) cleanCode = "COMP";
        }

        var exists = await _context.Companies.AnyAsync(c => c.Code == cleanCode || c.Name.ToLower() == request.Name.Trim().ToLower());
        if (exists)
        {
            return BadRequest(new { success = false, message = $"Perusahaan dengan kode '{cleanCode}' atau nama tersebut sudah terdaftar." });
        }

        var creatorUserId = _tenantService.UserId;
        var creatorCompanyId = await ResolveUserCompanyIdAsync();

        var company = new Company
        {
            Name = request.Name.Trim(),
            Code = cleanCode,
            Description = request.Description?.Trim(),
            Address = request.Address?.Trim(),
            ContactEmail = request.ContactEmail?.Trim(),
            EnableDms = request.EnableDms,
            EnableTicketing = request.EnableTicketing,
            EnableInvoicing = request.EnableInvoicing,
            EnableWorkload = request.EnableWorkload,
            EnableSignOff = request.EnableSignOff,
            MaxStorageSizeBytes = request.MaxStorageSizeBytes ?? 1073741824,
            MaxUploadFileSizeBytes = request.MaxUploadFileSizeBytes ?? 52428800,
            CreatedByCompanyId = creatorCompanyId,
            CreatedByUserId = creatorUserId,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _context.Companies.Add(company);
        await _context.SaveChangesAsync();

        // Tambah Anggota Tim / PIC Perusahaan Awal (Opsional)
        AppUser? initialUser = null;
        if (!string.IsNullOrWhiteSpace(request.InitialMemberFullName) && !string.IsNullOrWhiteSpace(request.InitialMemberEmail))
        {
            var cleanMemberEmail = request.InitialMemberEmail.Trim().ToLowerInvariant();
            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email != null && u.Email.ToLower() == cleanMemberEmail);
            if (existingUser == null)
            {
                initialUser = new AppUser
                {
                    Id = Guid.NewGuid().ToString(),
                    FullName = request.InitialMemberFullName.Trim(),
                    Email = cleanMemberEmail,
                    NormalizedEmail = cleanMemberEmail.ToUpperInvariant(),
                    UserName = cleanMemberEmail,
                    NormalizedUserName = cleanMemberEmail.ToUpperInvariant(),
                    JobTitle = string.IsNullOrWhiteSpace(request.InitialMemberJobTitle) ? "PIC / Anggota Tim" : request.InitialMemberJobTitle.Trim(),
                    CompanyId = company.Id,
                    PasswordHash = PasswordHasher.HashPassword(string.IsNullOrWhiteSpace(request.InitialMemberPassword) ? "Tracker2026!" : request.InitialMemberPassword),
                    IsApproved = true,
                    ApprovedAt = DateTimeOffset.UtcNow,
                    ApprovedByUserId = _tenantService.UserId,
                    IsActive = true,
                    CreatedAt = DateTimeOffset.UtcNow,
                    EmailConfirmed = true
                };
                _context.Users.Add(initialUser);
                await _context.SaveChangesAsync();
            }
            else
            {
                initialUser = existingUser;
            }
        }

        // Asosiasi ke Proyek (Jika belum ada, buat proyek baru langsung)
        Project? targetProject = null;
        var currentUserId = _tenantService.UserId;
        int? userCompanyId = _tenantService.CompanyId;
        if (!userCompanyId.HasValue && !string.IsNullOrEmpty(currentUserId))
        {
            var curUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == currentUserId);
            userCompanyId = curUser?.CompanyId;
        }

        if (!string.IsNullOrWhiteSpace(request.NewProjectName))
        {
            targetProject = new Project
            {
                Name = request.NewProjectName.Trim(),
                Description = string.IsNullOrWhiteSpace(request.NewProjectDescription)
                    ? $"Proyek kerja sama operasional dan penagihan dengan {company.Name}"
                    : request.NewProjectDescription.Trim(),
                Color = "#6366F1",
                Status = ProjectStatus.Active,
                CompanyId = userCompanyId ?? company.Id,
                ClientCompanyId = company.Id,
                IsSharedWithClient = true,
                ClientName = company.Name,
                ProjectManagerId = currentUserId,
                Budget = request.NewProjectBudget ?? 0.00m,
                Deadline = request.NewProjectDeadline,
                CreatedAt = DateTimeOffset.UtcNow
            };
            _context.Projects.Add(targetProject);
            await _context.SaveChangesAsync();

            if (targetProject.CompanyId != company.Id)
            {
                _context.ProjectSharedCompanies.Add(new ProjectSharedCompany
                {
                    ProjectId = targetProject.Id,
                    CompanyId = company.Id,
                    SharedByUserId = currentUserId,
                    CreatedAt = DateTimeOffset.UtcNow
                });
                await _context.SaveChangesAsync();
            }
        }
        else if (request.AssociateProjectId.HasValue)
        {
            targetProject = await _context.Projects
                .Include(p => p.SharedCompanies)
                .FirstOrDefaultAsync(p => p.Id == request.AssociateProjectId.Value);
            if (targetProject != null)
            {
                if (string.IsNullOrEmpty(targetProject.ClientName))
                {
                    targetProject.ClientName = company.Name;
                }
                if (targetProject.CompanyId != company.Id)
                {
                    targetProject.ClientCompanyId ??= company.Id;
                    targetProject.IsSharedWithClient = true;
                    if (!targetProject.SharedCompanies.Any(sc => sc.CompanyId == company.Id))
                    {
                        _context.ProjectSharedCompanies.Add(new ProjectSharedCompany
                        {
                            ProjectId = targetProject.Id,
                            CompanyId = company.Id,
                            SharedByUserId = currentUserId,
                            CreatedAt = DateTimeOffset.UtcNow
                        });
                    }
                }
                await _context.SaveChangesAsync();
            }
        }

        // Jika proyek terbentuk/terpilih, masukkan user pembuat dan user penerima ke dalam 1 proyek namun berbeda perusahaan
        if (targetProject != null)
        {
            var recipientUser = initialUser ?? await _context.Users.FirstOrDefaultAsync(u => u.CompanyId == company.Id && u.IsApproved);
            if (recipientUser == null && !string.IsNullOrWhiteSpace(company.ContactEmail))
            {
                var fallbackEmail = company.ContactEmail.Trim().ToLowerInvariant();
                recipientUser = await _context.Users.FirstOrDefaultAsync(u => u.Email != null && u.Email.ToLower() == fallbackEmail);
                if (recipientUser == null)
                {
                    recipientUser = new AppUser
                    {
                        Id = Guid.NewGuid().ToString(),
                        FullName = $"PIC Finance {company.Name}",
                        Email = fallbackEmail,
                        NormalizedEmail = fallbackEmail.ToUpperInvariant(),
                        UserName = fallbackEmail,
                        NormalizedUserName = fallbackEmail.ToUpperInvariant(),
                        JobTitle = "PIC / Penerima Invoice",
                        CompanyId = company.Id,
                        PasswordHash = PasswordHasher.HashPassword("Tracker2026!"),
                        IsApproved = true,
                        ApprovedAt = DateTimeOffset.UtcNow,
                        ApprovedByUserId = currentUserId,
                        IsActive = true,
                        CreatedAt = DateTimeOffset.UtcNow,
                        EmailConfirmed = true
                    };
                    _context.Users.Add(recipientUser);
                    await _context.SaveChangesAsync();
                }
            }

            // Task 1: Untuk user pembuat invoice (Perusahaan Pengirim/Klien Utama)
            if (!string.IsNullOrEmpty(currentUserId))
            {
                var taskCreator = new WorkTask
                {
                    Title = $"Koordinasi Penagihan & Scope of Work - {company.Name}",
                    Description = $"Penyusunan ruang lingkup kerja dan koordinasi penagihan invoice dengan pihak {company.Name}.",
                    Priority = TaskPriority.High,
                    Status = Domain.Enums.TaskStatus.InProgress,
                    Progress = 20,
                    Milestone = "INVOICING",
                    Tags = "INVOICE,COLLABORATION",
                    ProjectId = targetProject.Id,
                    CompanyId = targetProject.CompanyId,
                    CreatedByUserId = currentUserId,
                    AssignedToUserId = currentUserId,
                    StartDate = DateTimeOffset.UtcNow,
                    DueDate = targetProject.Deadline ?? DateTimeOffset.UtcNow.AddDays(14),
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                };
                _context.Tasks.Add(taskCreator);
            }

            // Task 2: Untuk user penerima invoice (Perusahaan Mitra/Klien Ditagihkan)
            if (recipientUser != null && recipientUser.Id != currentUserId)
            {
                var taskRecipient = new WorkTask
                {
                    Title = $"Review Tagihan & Deliverable Proyek - {recipientUser.FullName}",
                    Description = $"Verifikasi rincian tagihan invoice dan konfirmasi penerimaan pengerjaan proyek untuk {company.Name}.",
                    Priority = TaskPriority.High,
                    Status = Domain.Enums.TaskStatus.Todo,
                    Progress = 0,
                    Milestone = "INVOICING",
                    Tags = "INVOICE,CLIENT_PIC",
                    ProjectId = targetProject.Id,
                    CompanyId = targetProject.CompanyId,
                    CreatedByUserId = currentUserId,
                    AssignedToUserId = recipientUser.Id,
                    StartDate = DateTimeOffset.UtcNow,
                    DueDate = targetProject.Deadline ?? DateTimeOffset.UtcNow.AddDays(14),
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                };
                _context.Tasks.Add(taskRecipient);
            }

            await _context.SaveChangesAsync();
        }

        var totalMembers = await _context.Users.CountAsync(u => u.CompanyId == company.Id && u.IsApproved);

        var dto = new CompanyDto(
            company.Id,
            company.Name,
            company.Code,
            company.Description,
            company.Address,
            company.ContactEmail,
            company.CreatedAt,
            totalMembers,
            targetProject != null ? 1 : 0,
            0,
            company.EnableDms,
            company.EnableTicketing,
            company.EnableInvoicing,
            company.MaxStorageSizeBytes,
            company.MaxUploadFileSizeBytes,
            company.CreatedByCompanyId,
            creatorCompanyId.HasValue ? (await _context.Companies.AsNoTracking().Where(x => x.Id == creatorCompanyId.Value).Select(x => x.Name).FirstOrDefaultAsync()) : null,
            creatorCompanyId.HasValue && company.Id != creatorCompanyId.Value ? "Perusahaan Client" : "Own",
            company.EnableWorkload,
            company.EnableSignOff
        );

        return CreatedAtAction(nameof(GetCompanyById), new { id = company.Id }, new
        {
            success = true,
            data = new
            {
                dto.Id,
                dto.Name,
                dto.Code,
                dto.Description,
                dto.Address,
                dto.ContactEmail,
                dto.CreatedAt,
                dto.TotalMembers,
                dto.TotalProjects,
                dto.TotalTasks,
                dto.EnableDms,
                dto.EnableTicketing,
                dto.EnableInvoicing,
                dto.EnableWorkload,
                dto.EnableSignOff,
                dto.MaxStorageSizeBytes,
                dto.MaxUploadFileSizeBytes,
                associatedProjectId = targetProject?.Id,
                associatedProjectName = targetProject?.Name
            },
            message = targetProject != null
                ? $"Perusahaan '{company.Name}' berhasil ditambahkan dan dimasukkan ke dalam proyek '{targetProject.Name}'."
                : "Perusahaan berhasil ditambahkan."
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateCompany(int id, [FromBody] UpdateCompanyRequest request)
    {
        if (!CheckIsAdmin())
        {
            return Forbid();
        }

        var company = await _context.Companies.FirstOrDefaultAsync(c => c.Id == id);
        if (company == null)
        {
            return NotFound(new { success = false, message = "Perusahaan tidak ditemukan." });
        }

        if (!_tenantService.IsSuperAdmin && _tenantService.CompanyId.HasValue && id != _tenantService.CompanyId.Value)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mengakses data perusahaan lain." });
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { success = false, message = "Nama perusahaan wajib diisi." });
        }

        var cleanCode = (request.Code ?? company.Code).Trim().ToUpperInvariant();
        var codeExists = await _context.Companies.AnyAsync(c => c.Id != id && c.Code == cleanCode);
        if (codeExists)
        {
            return BadRequest(new { success = false, message = $"Kode perusahaan '{cleanCode}' telah digunakan oleh perusahaan lain." });
        }

        company.Name = request.Name.Trim();
        company.Code = cleanCode;
        company.Description = request.Description?.Trim();
        company.Address = request.Address?.Trim();
        company.ContactEmail = request.ContactEmail?.Trim();
        if (request.MaxStorageSizeBytes.HasValue) company.MaxStorageSizeBytes = request.MaxStorageSizeBytes.Value;
        if (request.MaxUploadFileSizeBytes.HasValue) company.MaxUploadFileSizeBytes = request.MaxUploadFileSizeBytes.Value;

        await _context.SaveChangesAsync();

        var dto = new CompanyDto(
            company.Id,
            company.Name,
            company.Code,
            company.Description,
            company.Address,
            company.ContactEmail,
            company.CreatedAt,
            company.Users.Count(u => u.IsApproved),
            company.Projects.Count(),
            company.Tasks.Count(),
            company.EnableDms,
            company.EnableTicketing,
            company.EnableInvoicing,
            company.MaxStorageSizeBytes,
            company.MaxUploadFileSizeBytes,
            company.CreatedByCompanyId,
            company.CreatedByCompanyId.HasValue
                ? (await _context.Companies.AsNoTracking().Where(x => x.Id == company.CreatedByCompanyId.Value).Select(x => x.Name).FirstOrDefaultAsync())
                : null,
            company.CreatedByCompanyId.HasValue && _tenantService.CompanyId == company.CreatedByCompanyId.Value
                ? "Perusahaan Client"
                : (company.CreatedByCompanyId.HasValue && _tenantService.CompanyId == company.Id ? "Perusahaan Pembuat" : "Own"),
            company.EnableWorkload,
            company.EnableSignOff
        );

        return Ok(new { success = true, data = dto, message = "Data perusahaan berhasil diperbarui." });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteCompany(int id)
    {
        if (!_tenantService.IsSuperAdmin)
        {
            return Forbid();
        }

        var company = await _context.Companies
            .Include(c => c.Users)
            .Include(c => c.Tasks)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (company == null)
        {
            return NotFound(new { success = false, message = "Perusahaan tidak ditemukan." });
        }

        if (!_tenantService.IsSuperAdmin && _tenantService.CompanyId.HasValue && id != _tenantService.CompanyId.Value)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mengakses data perusahaan lain." });
        }

        if (company.Users.Any() || company.Tasks.Any())
        {
            return BadRequest(new
            {
                success = false,
                message = "Tidak dapat menghapus perusahaan yang masih memiliki anggota terdaftar atau tugas aktif."
            });
        }

        _context.Companies.Remove(company);
        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Perusahaan berhasil dihapus." });
    }
    [HttpGet("module-matrix")]
    public async Task<IActionResult> GetModuleMatrix()
    {
        var query = _context.Companies
            .Include(c => c.Users)
            .Include(c => c.Projects)
            .AsNoTracking()
            .AsQueryable();

        if (!_tenantService.IsSuperAdmin && _tenantService.CompanyId.HasValue)
        {
            query = query.Where(c => c.Id == _tenantService.CompanyId.Value);
        }

        var matrix = await query
            .OrderBy(c => c.Name)
            .Select(c => new CompanyModuleMatrixDto(
                c.Id,
                c.Name,
                c.Code,
                c.EnableDms,
                c.EnableTicketing,
                c.EnableInvoicing,
                c.Users.Count(u => u.IsApproved),
                c.Projects.Count(),
                c.EnableWorkload,
                c.EnableSignOff
            ))
            .ToListAsync();

        return Ok(new { success = true, data = matrix });
    }

    [HttpPut("{id:int}/modules")]
    public async Task<IActionResult> UpdateCompanyModules(int id, [FromBody] UpdateCompanyModulesRequest request)
    {
        if (!CheckIsAdmin() && !_tenantService.IsProjectManager)
        {
            return Forbid();
        }

        var company = await _context.Companies.FirstOrDefaultAsync(c => c.Id == id);
        if (company == null)
        {
            return NotFound(new { success = false, message = "Perusahaan tidak ditemukan." });
        }

        if (!_tenantService.IsSuperAdmin && _tenantService.CompanyId.HasValue && id != _tenantService.CompanyId.Value)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mengakses data perusahaan lain." });
        }

        company.EnableDms = request.EnableDms;
        company.EnableTicketing = request.EnableTicketing;
        company.EnableInvoicing = request.EnableInvoicing;
        company.EnableWorkload = request.EnableWorkload;
        company.EnableSignOff = request.EnableSignOff;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Pengaturan modul perusahaan '{company.Name}' berhasil diperbarui.",
            data = new CompanyModuleMatrixDto(
                company.Id,
                company.Name,
                company.Code,
                company.EnableDms,
                company.EnableTicketing,
                company.EnableInvoicing,
                0,
                0,
                company.EnableWorkload,
                company.EnableSignOff
            )
        });
    }

    [HttpPut("module-matrix")]
    public async Task<IActionResult> BulkUpdateModuleMatrix([FromBody] BulkUpdateCompanyModuleMatrixRequest request)
    {
        if (!_tenantService.IsSuperAdmin)
        {
            return Forbid();
        }

        if (request?.Items == null || request.Items.Count == 0)
        {
            return BadRequest(new { success = false, message = "Data matriks tidak boleh kosong." });
        }

        var companyIds = request.Items.Select(i => i.CompanyId).ToList();
        var companies = await _context.Companies.Where(c => companyIds.Contains(c.Id)).ToListAsync();

        foreach (var item in request.Items)
        {
            var company = companies.FirstOrDefault(c => c.Id == item.CompanyId);
            if (company != null)
            {
                company.EnableDms = item.EnableDms;
                company.EnableTicketing = item.EnableTicketing;
                company.EnableInvoicing = item.EnableInvoicing;
                company.EnableWorkload = item.EnableWorkload;
                company.EnableSignOff = item.EnableSignOff;
            }
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Matriks modul untuk {companies.Count} perusahaan berhasil diperbarui."
        });
    }

    [HttpGet("storage-quota")]
    public async Task<IActionResult> GetStorageQuotas()
    {
        var query = _context.Companies
            .AsNoTracking()
            .AsQueryable();

        if (!_tenantService.IsSuperAdmin && _tenantService.CompanyId.HasValue)
        {
            query = query.Where(c => c.Id == _tenantService.CompanyId.Value);
        }

        var companies = await query.OrderBy(c => c.Name).ToListAsync();

        var result = new List<CompanyStorageUsageDto>();
        foreach (var c in companies)
        {
            var usedDocBytes = await _context.Documents.Where(d => d.CompanyId == c.Id).SumAsync(d => (long)d.FileSize);
            var usedNoteBytes = await _context.Notes.Where(n => n.CompanyId == c.Id).SelectMany(n => n.Attachments).SumAsync(na => (long)na.FileSize);
            var totalUsedBytes = usedDocBytes + usedNoteBytes;
            var docCount = await _context.Documents.CountAsync(d => d.CompanyId == c.Id);
            var noteAttCount = await _context.Notes.Where(n => n.CompanyId == c.Id).SelectMany(n => n.Attachments).CountAsync();
            var totalFiles = docCount + noteAttCount;

            var maxStorageMb = Math.Round((double)c.MaxStorageSizeBytes / (1024 * 1024), 1);
            var maxUploadMb = Math.Round((double)c.MaxUploadFileSizeBytes / (1024 * 1024), 1);
            var usedMb = Math.Round((double)totalUsedBytes / (1024 * 1024), 2);
            var usedPct = c.MaxStorageSizeBytes > 0 ? Math.Round((double)totalUsedBytes / c.MaxStorageSizeBytes * 100, 1) : 0;
            var isExceeded = c.MaxStorageSizeBytes > 0 && totalUsedBytes >= c.MaxStorageSizeBytes;

            result.Add(new CompanyStorageUsageDto(
                c.Id,
                c.Name,
                c.Code,
                c.MaxStorageSizeBytes,
                maxStorageMb,
                c.MaxUploadFileSizeBytes,
                maxUploadMb,
                totalUsedBytes,
                usedMb,
                usedPct,
                totalFiles,
                isExceeded
            ));
        }

        return Ok(new { success = true, data = result });
    }

    [HttpPut("{id:int}/storage-quota")]
    public async Task<IActionResult> UpdateCompanyStorageQuota(int id, [FromBody] UpdateCompanyStorageQuotaRequest request)
    {
        if (!CheckIsAdmin() && !_tenantService.IsProjectManager)
        {
            return Forbid();
        }

        var company = await _context.Companies.FirstOrDefaultAsync(c => c.Id == id);
        if (company == null)
        {
            return NotFound(new { success = false, message = "Perusahaan tidak ditemukan." });
        }

        if (!_tenantService.IsSuperAdmin && _tenantService.CompanyId.HasValue && id != _tenantService.CompanyId.Value)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mengakses data perusahaan lain." });
        }

        if (request.MaxStorageMb < 0 || request.MaxUploadFileSizeMb < 0)
        {
            return BadRequest(new { success = false, message = "Nilai kuota atau ukuran berkas tidak boleh negatif." });
        }

        company.MaxStorageSizeBytes = (long)(request.MaxStorageMb * 1024 * 1024);
        company.MaxUploadFileSizeBytes = (long)(request.MaxUploadFileSizeMb * 1024 * 1024);

        await _context.SaveChangesAsync();

        var usedDocBytes = await _context.Documents.Where(d => d.CompanyId == company.Id).SumAsync(d => (long)d.FileSize);
        var usedNoteBytes = await _context.Notes.Where(n => n.CompanyId == company.Id).SelectMany(n => n.Attachments).SumAsync(na => (long)na.FileSize);
        var totalUsedBytes = usedDocBytes + usedNoteBytes;
        var docCount = await _context.Documents.CountAsync(d => d.CompanyId == company.Id);
        var noteAttCount = await _context.Notes.Where(n => n.CompanyId == company.Id).SelectMany(n => n.Attachments).CountAsync();
        var totalFiles = docCount + noteAttCount;

        var maxStorageMb = Math.Round((double)company.MaxStorageSizeBytes / (1024 * 1024), 1);
        var maxUploadMb = Math.Round((double)company.MaxUploadFileSizeBytes / (1024 * 1024), 1);
        var usedMb = Math.Round((double)totalUsedBytes / (1024 * 1024), 2);
        var usedPct = company.MaxStorageSizeBytes > 0 ? Math.Round((double)totalUsedBytes / company.MaxStorageSizeBytes * 100, 1) : 0;
        var isExceeded = company.MaxStorageSizeBytes > 0 && totalUsedBytes >= company.MaxStorageSizeBytes;

        return Ok(new
        {
            success = true,
            message = $"Batas kuota penyimpanan untuk perusahaan '{company.Name}' berhasil diperbarui.",
            data = new CompanyStorageUsageDto(
                company.Id,
                company.Name,
                company.Code,
                company.MaxStorageSizeBytes,
                maxStorageMb,
                company.MaxUploadFileSizeBytes,
                maxUploadMb,
                totalUsedBytes,
                usedMb,
                usedPct,
                totalFiles,
                isExceeded
            )
        });
    }

    [HttpPut("storage-quota/bulk")]
    public async Task<IActionResult> BulkUpdateStorageQuotas([FromBody] BulkUpdateCompanyStorageQuotaRequest request)
    {
        if (!_tenantService.IsSuperAdmin)
        {
            return Forbid();
        }

        if (request?.Items == null || request.Items.Count == 0)
        {
            return BadRequest(new { success = false, message = "Data kuota tidak boleh kosong." });
        }

        var ids = request.Items.Select(i => i.CompanyId).ToList();
        var companies = await _context.Companies.Where(c => ids.Contains(c.Id)).ToListAsync();

        foreach (var item in request.Items)
        {
            var comp = companies.FirstOrDefault(c => c.Id == item.CompanyId);
            if (comp != null)
            {
                if (item.MaxStorageMb >= 0) comp.MaxStorageSizeBytes = (long)(item.MaxStorageMb * 1024 * 1024);
                if (item.MaxUploadFileSizeMb >= 0) comp.MaxUploadFileSizeBytes = (long)(item.MaxUploadFileSizeMb * 1024 * 1024);
            }
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Batas kuota penyimpanan untuk {companies.Count} perusahaan berhasil diperbarui."
        });
    }
}
