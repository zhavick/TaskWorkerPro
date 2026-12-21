using System.Security.Cryptography;
using System.Text;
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
[Route("api/sign-offs")]
[Route("api/api/sign-offs")]
[Authorize]
public class SignOffsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _tenantService;
    private static bool _schemaChecked = false;
    private static readonly SemaphoreSlim _schemaLock = new(1, 1);

    public SignOffsController(AppDbContext context, ICurrentTenantService tenantService)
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

                    CREATE TABLE IF NOT EXISTS deliverable_sign_offs (
                        id SERIAL PRIMARY KEY,
                        document_number VARCHAR(60) NOT NULL,
                        title VARCHAR(255) NOT NULL,
                        sign_off_type VARCHAR(50) NOT NULL DEFAULT 'UAT & BAST',
                        milestone_name VARCHAR(150),
                        description TEXT,
                        deliverable_items_json TEXT,
                        attachment_url VARCHAR(500),
                        status INTEGER NOT NULL DEFAULT 0,
                        company_id INTEGER NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                        project_id INTEGER REFERENCES projects(id) ON DELETE SET NULL,
                        client_company_id INTEGER REFERENCES companies(id) ON DELETE SET NULL,
                        client_name VARCHAR(255) NOT NULL,
                        client_representative_name VARCHAR(150),
                        client_representative_title VARCHAR(150),
                        submitted_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
                        submitted_at TIMESTAMPTZ,
                        reviewed_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
                        reviewed_at TIMESTAMPTZ,
                        decision_notes TEXT,
                        digital_signature_hash VARCHAR(128),
                        revision_count INTEGER NOT NULL DEFAULT 0,
                        created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
                    );
                    CREATE INDEX IF NOT EXISTS ix_deliverable_sign_offs_company_id ON deliverable_sign_offs(company_id);
                    CREATE INDEX IF NOT EXISTS ix_deliverable_sign_offs_project_id ON deliverable_sign_offs(project_id);
                    CREATE INDEX IF NOT EXISTS ix_deliverable_sign_offs_client_company_id ON deliverable_sign_offs(client_company_id);

                    CREATE TABLE IF NOT EXISTS deliverable_sign_off_histories (
                        id SERIAL PRIMARY KEY,
                        sign_off_id INTEGER NOT NULL REFERENCES deliverable_sign_offs(id) ON DELETE CASCADE,
                        actor_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
                        actor_name VARCHAR(150) NOT NULL,
                        action VARCHAR(50) NOT NULL DEFAULT 'Created',
                        notes TEXT,
                        created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
                    );
                    CREATE INDEX IF NOT EXISTS ix_deliverable_sign_off_histories_sign_off_id ON deliverable_sign_off_histories(sign_off_id);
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

    private async Task<(AppUser? user, int? companyId, bool isPmOrAdmin)> GetCurrentActorContextAsync()
    {
        var userId = _tenantService.UserId;
        AppUser? user = null;
        if (!string.IsNullOrEmpty(userId))
        {
            user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        }

        var companyId = _tenantService.CompanyId ?? user?.CompanyId;
        bool isPmOrAdmin = _tenantService.IsSuperAdmin || _tenantService.IsAdmin || _tenantService.IsProjectManager;

        if (!isPmOrAdmin && user != null)
        {
            var hasRole = await _context.UserRoles.AnyAsync(ur =>
                ur.UserId == user.Id &&
                (ur.RoleId == "r-admin" || ur.RoleId == "r-pm" ||
                 _context.Roles.Any(r => r.Id == ur.RoleId && (r.Name == "Administrator" || r.Name == "Project Manager" || r.Name == "ProjectManager"))));
            isPmOrAdmin = hasRole ||
                          user.JobTitle.Contains("Project Manager", StringComparison.OrdinalIgnoreCase) ||
                          user.JobTitle.Contains("Admin", StringComparison.OrdinalIgnoreCase);
        }

        return (user, companyId, isPmOrAdmin);
    }

    private async Task<(bool allowed, int? companyId, AppUser? user, bool isPmOrAdmin, IActionResult? errorResult)> CheckModuleAccessAsync(bool requireOwnCompanyEnabled)
    {
        var (user, companyId, isPmOrAdmin) = await GetCurrentActorContextAsync();
        if (_tenantService.IsSuperAdmin || _tenantService.IsAdmin)
        {
            return (true, companyId, user, true, null);
        }

        if (companyId.HasValue)
        {
            var company = await _context.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == companyId.Value);
            if (company != null && !company.EnableSignOff)
            {
                if (requireOwnCompanyEnabled)
                {
                    return (false, companyId, user, isPmOrAdmin, StatusCode(403, new
                    {
                        success = false,
                        message = "Modul Sign-Off Deliverable / UAT & BAST Digital dinonaktifkan untuk perusahaan Anda."
                    }));
                }

                // Allow viewing/approving if this company is designated as ClientCompany on any sign-off
                var hasClientSignOff = await _context.DeliverableSignOffs
                    .IgnoreQueryFilters()
                    .AnyAsync(s => s.ClientCompanyId == companyId.Value);
                if (!hasClientSignOff)
                {
                    return (false, companyId, user, isPmOrAdmin, StatusCode(403, new
                    {
                        success = false,
                        message = "Modul Sign-Off Deliverable / UAT & BAST Digital dinonaktifkan untuk perusahaan Anda."
                    }));
                }
            }
        }

        return (true, companyId, user, isPmOrAdmin, null);
    }

    private async Task<string> GenerateDocumentNumberAsync(string signOffType, int companyId)
    {
        var prefix = signOffType.Contains("UAT", StringComparison.OrdinalIgnoreCase) && !signOffType.Contains("BAST", StringComparison.OrdinalIgnoreCase)
            ? "UAT"
            : "BAST";
        var ym = DateTimeOffset.UtcNow.ToString("yyyyMM");
        var count = await _context.DeliverableSignOffs.IgnoreQueryFilters()
            .CountAsync(s => s.CompanyId == companyId) + 1;
        var candidate = $"{prefix}-{ym}-{count:D4}";
        while (await _context.DeliverableSignOffs.IgnoreQueryFilters().AnyAsync(s => s.DocumentNumber == candidate))
        {
            count++;
            candidate = $"{prefix}-{ym}-{count:D4}";
        }
        return candidate;
    }

    private static string ComputeDigitalSignatureHash(DeliverableSignOff signOff, string reviewerId, DateTimeOffset reviewedAt)
    {
        var raw = $"{signOff.DocumentNumber}|{signOff.CompanyId}|{signOff.ClientName}|{reviewerId}|{reviewedAt:O}|TRACKERKERJA-BAST-SEAL";
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    [HttpGet]
    public async Task<IActionResult> GetSignOffs(
        [FromQuery] int? projectId = null,
        [FromQuery] string? status = null,
        [FromQuery] string? signOffType = null,
        [FromQuery] string? search = null)
    {
        await EnsureSchemaAsync();
        var (allowed, viewerCompanyId, actor, isPmOrAdmin, errorResult) = await CheckModuleAccessAsync(requireOwnCompanyEnabled: false);
        if (!allowed) return errorResult!;

        var query = _context.DeliverableSignOffs
            .Include(s => s.Company)
            .Include(s => s.Project)
            .Include(s => s.ClientCompany)
            .Include(s => s.SubmittedByUser)
            .Include(s => s.ReviewedByUser)
            .Include(s => s.Histories)
            .AsNoTracking()
            .AsQueryable();

        if (projectId.HasValue)
        {
            query = query.Where(s => s.ProjectId == projectId.Value);
        }
        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            if (Enum.TryParse<SignOffStatus>(status, true, out var parsedStatus))
            {
                query = query.Where(s => s.Status == parsedStatus);
            }
        }
        if (!string.IsNullOrWhiteSpace(signOffType) && !string.Equals(signOffType, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var typeLower = signOffType.Trim().ToLower();
            query = query.Where(s => s.SignOffType.ToLower() == typeLower);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var lower = search.Trim().ToLower();
            query = query.Where(s =>
                s.DocumentNumber.ToLower().Contains(lower) ||
                s.Title.ToLower().Contains(lower) ||
                s.ClientName.ToLower().Contains(lower) ||
                (s.MilestoneName != null && s.MilestoneName.ToLower().Contains(lower)) ||
                (s.Project != null && s.Project.Name.ToLower().Contains(lower)));
        }

        var items = await query
            .OrderByDescending(s => s.UpdatedAt)
            .ThenByDescending(s => s.Id)
            .ToListAsync();

        var projects = await _context.Projects
            .Include(p => p.ClientCompany)
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new
            {
                id = p.Id,
                name = p.Name,
                color = p.Color,
                clientCompanyId = p.ClientCompanyId,
                clientName = p.ClientCompany != null ? p.ClientCompany.Name : p.ClientName
            })
            .ToListAsync();

        var relSummary = await CompanyRelationshipHelper.GetRelatedCompaniesAsync(_context, viewerCompanyId);
        var connectedIds = relSummary.AllConnectedCompanyIds;
        var partnerCompanies = await _context.Companies
            .AsNoTracking()
            .Where(c => _tenantService.IsSuperAdmin || !viewerCompanyId.HasValue || c.Id == viewerCompanyId.Value || connectedIds.Contains(c.Id))
            .OrderBy(c => c.Name)
            .Select(c => new { id = c.Id, name = c.Name, code = c.Code })
            .ToListAsync();

        var mapped = items.Select(s =>
        {
            var isCreatorSide = _tenantService.IsSuperAdmin || !viewerCompanyId.HasValue || s.CompanyId == viewerCompanyId.Value;
            var isClientSide = viewerCompanyId.HasValue && s.ClientCompanyId == viewerCompanyId.Value;
            var canEdit = isCreatorSide && (s.Status == SignOffStatus.Draft || s.Status == SignOffStatus.RevisionRequested) &&
                          (isPmOrAdmin || s.SubmittedByUserId == actor?.Id);
            var canSubmit = isCreatorSide && (s.Status == SignOffStatus.Draft || s.Status == SignOffStatus.RevisionRequested);
            var canDecide = s.Status == SignOffStatus.PendingClientApproval &&
                            (isClientSide || _tenantService.IsSuperAdmin || (isCreatorSide && isPmOrAdmin && !s.ClientCompanyId.HasValue));
            var canDelete = isCreatorSide && (isPmOrAdmin || (s.Status == SignOffStatus.Draft && s.SubmittedByUserId == actor?.Id));

            return new
            {
                id = s.Id,
                documentNumber = s.DocumentNumber,
                title = s.Title,
                signOffType = s.SignOffType,
                milestoneName = s.MilestoneName,
                description = s.Description,
                deliverableItemsJson = s.DeliverableItemsJson,
                attachmentUrl = s.AttachmentUrl,
                status = s.Status.ToString(),
                companyId = s.CompanyId,
                companyName = s.Company?.Name ?? "Perusahaan Pelaksana",
                companyCode = s.Company?.Code,
                projectId = s.ProjectId,
                projectName = s.Project?.Name,
                projectColor = s.Project?.Color ?? "#6366F1",
                clientCompanyId = s.ClientCompanyId,
                clientCompanyName = s.ClientCompany?.Name,
                clientName = s.ClientName,
                clientRepresentativeName = s.ClientRepresentativeName,
                clientRepresentativeTitle = s.ClientRepresentativeTitle,
                submittedByUserId = s.SubmittedByUserId,
                submittedByName = s.SubmittedByUser?.FullName,
                submittedAt = s.SubmittedAt,
                reviewedByUserId = s.ReviewedByUserId,
                reviewedByName = s.ReviewedByUser?.FullName,
                reviewedAt = s.ReviewedAt,
                decisionNotes = s.DecisionNotes,
                digitalSignatureHash = s.DigitalSignatureHash,
                revisionCount = s.RevisionCount,
                createdAt = s.CreatedAt,
                updatedAt = s.UpdatedAt,
                canEdit,
                canSubmit,
                canDecide,
                canDelete,
                histories = s.Histories
                    .OrderByDescending(h => h.CreatedAt)
                    .Select(h => new
                    {
                        id = h.Id,
                        actorUserId = h.ActorUserId,
                        actorName = h.ActorName,
                        action = h.Action,
                        notes = h.Notes,
                        createdAt = h.CreatedAt
                    })
                    .ToList()
            };
        }).ToList();

        return Ok(new
        {
            success = true,
            data = mapped,
            projects,
            partnerCompanies,
            summary = new
            {
                total = mapped.Count,
                draft = mapped.Count(x => x.status == "Draft"),
                pendingApproval = mapped.Count(x => x.status == "PendingClientApproval"),
                revisionRequested = mapped.Count(x => x.status == "RevisionRequested"),
                approved = mapped.Count(x => x.status == "Approved"),
                rejected = mapped.Count(x => x.status == "Rejected")
            }
        });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetSignOffById(int id)
    {
        await EnsureSchemaAsync();
        var (allowed, _, _, _, errorResult) = await CheckModuleAccessAsync(requireOwnCompanyEnabled: false);
        if (!allowed) return errorResult!;

        var item = await _context.DeliverableSignOffs
            .Include(s => s.Company)
            .Include(s => s.Project)
            .Include(s => s.ClientCompany)
            .Include(s => s.SubmittedByUser)
            .Include(s => s.ReviewedByUser)
            .Include(s => s.Histories)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);

        if (item == null)
        {
            return NotFound(new { success = false, message = "Dokumen Sign-Off / BAST tidak ditemukan." });
        }

        return Ok(new { success = true, data = item });
    }

    [HttpPost]
    public async Task<IActionResult> CreateSignOff([FromBody] CreateSignOffRequest request)
    {
        await EnsureSchemaAsync();
        var (allowed, viewerCompanyId, actor, _, errorResult) = await CheckModuleAccessAsync(requireOwnCompanyEnabled: true);
        if (!allowed) return errorResult!;

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return BadRequest(new { success = false, message = "Judul dokumen deliverable / BAST wajib diisi." });
        }

        var targetCompanyId = viewerCompanyId ?? 4;
        string resolvedClientName = request.ClientName?.Trim() ?? string.Empty;

        if (request.ClientCompanyId.HasValue)
        {
            var clientComp = await _context.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.ClientCompanyId.Value);
            if (clientComp != null && string.IsNullOrWhiteSpace(resolvedClientName))
            {
                resolvedClientName = clientComp.Name;
            }
        }
        if (string.IsNullOrWhiteSpace(resolvedClientName) && request.ProjectId.HasValue)
        {
            var proj = await _context.Projects.Include(p => p.ClientCompany).AsNoTracking().FirstOrDefaultAsync(p => p.Id == request.ProjectId.Value);
            resolvedClientName = proj?.ClientCompany?.Name ?? proj?.ClientName ?? "Klien Proyek";
        }
        if (string.IsNullOrWhiteSpace(resolvedClientName))
        {
            resolvedClientName = "Instansi Klien";
        }

        var signOffType = string.IsNullOrWhiteSpace(request.SignOffType) ? "UAT & BAST" : request.SignOffType.Trim();
        var docNumber = await GenerateDocumentNumberAsync(signOffType, targetCompanyId);
        var now = DateTimeOffset.UtcNow;

        var entity = new DeliverableSignOff
        {
            DocumentNumber = docNumber,
            Title = request.Title.Trim(),
            SignOffType = signOffType,
            MilestoneName = string.IsNullOrWhiteSpace(request.MilestoneName) ? null : request.MilestoneName.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            DeliverableItemsJson = string.IsNullOrWhiteSpace(request.DeliverableItemsJson) ? null : request.DeliverableItemsJson.Trim(),
            AttachmentUrl = string.IsNullOrWhiteSpace(request.AttachmentUrl) ? null : request.AttachmentUrl.Trim(),
            Status = request.SubmitImmediately ? SignOffStatus.PendingClientApproval : SignOffStatus.Draft,
            CompanyId = targetCompanyId,
            ProjectId = request.ProjectId,
            ClientCompanyId = request.ClientCompanyId,
            ClientName = resolvedClientName,
            ClientRepresentativeName = string.IsNullOrWhiteSpace(request.ClientRepresentativeName) ? null : request.ClientRepresentativeName.Trim(),
            ClientRepresentativeTitle = string.IsNullOrWhiteSpace(request.ClientRepresentativeTitle) ? null : request.ClientRepresentativeTitle.Trim(),
            SubmittedByUserId = actor?.Id ?? _tenantService.UserId,
            SubmittedAt = request.SubmitImmediately ? now : null,
            CreatedAt = now,
            UpdatedAt = now
        };

        _context.DeliverableSignOffs.Add(entity);
        await _context.SaveChangesAsync();

        var actorName = actor?.FullName ?? "Pengguna";
        _context.DeliverableSignOffHistories.Add(new DeliverableSignOffHistory
        {
            SignOffId = entity.Id,
            ActorUserId = actor?.Id ?? _tenantService.UserId,
            ActorName = actorName,
            Action = "Created",
            Notes = $"Dokumen {docNumber} dibuat.",
            CreatedAt = now
        });

        if (request.SubmitImmediately)
        {
            _context.DeliverableSignOffHistories.Add(new DeliverableSignOffHistory
            {
                SignOffId = entity.Id,
                ActorUserId = actor?.Id ?? _tenantService.UserId,
                ActorName = actorName,
                Action = "Submitted",
                Notes = $"Diajukan kepada {resolvedClientName} untuk pemeriksaan UAT & Sign-Off.",
                CreatedAt = now.AddMilliseconds(10)
            });
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = request.SubmitImmediately
                ? $"Dokumen {docNumber} berhasil dibuat dan diajukan ke klien."
                : $"Draf dokumen {docNumber} berhasil disimpan.",
            data = new { id = entity.Id, documentNumber = entity.DocumentNumber, status = entity.Status.ToString() }
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateSignOff(int id, [FromBody] UpdateSignOffRequest request)
    {
        await EnsureSchemaAsync();
        var (allowed, viewerCompanyId, actor, isPmOrAdmin, errorResult) = await CheckModuleAccessAsync(requireOwnCompanyEnabled: true);
        if (!allowed) return errorResult!;

        var entity = await _context.DeliverableSignOffs.FirstOrDefaultAsync(s => s.Id == id);
        if (entity == null)
        {
            return NotFound(new { success = false, message = "Dokumen Sign-Off tidak ditemukan." });
        }

        if (!_tenantService.IsSuperAdmin && viewerCompanyId.HasValue && entity.CompanyId != viewerCompanyId.Value)
        {
            return Forbid();
        }
        if (entity.Status == SignOffStatus.Approved)
        {
            return BadRequest(new { success = false, message = "Dokumen BAST yang telah disetujui dan disegel digital tidak dapat diubah." });
        }
        if (!isPmOrAdmin && entity.SubmittedByUserId != actor?.Id)
        {
            return Forbid();
        }

        if (!string.IsNullOrWhiteSpace(request.Title)) entity.Title = request.Title.Trim();
        if (!string.IsNullOrWhiteSpace(request.SignOffType)) entity.SignOffType = request.SignOffType.Trim();
        entity.ProjectId = request.ProjectId;
        entity.ClientCompanyId = request.ClientCompanyId;
        if (!string.IsNullOrWhiteSpace(request.ClientName)) entity.ClientName = request.ClientName.Trim();
        entity.MilestoneName = string.IsNullOrWhiteSpace(request.MilestoneName) ? null : request.MilestoneName.Trim();
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        entity.DeliverableItemsJson = string.IsNullOrWhiteSpace(request.DeliverableItemsJson) ? null : request.DeliverableItemsJson.Trim();
        entity.AttachmentUrl = string.IsNullOrWhiteSpace(request.AttachmentUrl) ? null : request.AttachmentUrl.Trim();
        entity.ClientRepresentativeName = string.IsNullOrWhiteSpace(request.ClientRepresentativeName) ? null : request.ClientRepresentativeName.Trim();
        entity.ClientRepresentativeTitle = string.IsNullOrWhiteSpace(request.ClientRepresentativeTitle) ? null : request.ClientRepresentativeTitle.Trim();
        entity.UpdatedAt = DateTimeOffset.UtcNow;

        await _context.SaveChangesAsync();
        return Ok(new { success = true, message = $"Dokumen {entity.DocumentNumber} berhasil diperbarui." });
    }

    [HttpPost("{id:int}/submit")]
    public async Task<IActionResult> SubmitForApproval(int id)
    {
        await EnsureSchemaAsync();
        var (allowed, viewerCompanyId, actor, _, errorResult) = await CheckModuleAccessAsync(requireOwnCompanyEnabled: true);
        if (!allowed) return errorResult!;

        var entity = await _context.DeliverableSignOffs.FirstOrDefaultAsync(s => s.Id == id);
        if (entity == null)
        {
            return NotFound(new { success = false, message = "Dokumen Sign-Off tidak ditemukan." });
        }
        if (!_tenantService.IsSuperAdmin && viewerCompanyId.HasValue && entity.CompanyId != viewerCompanyId.Value)
        {
            return Forbid();
        }
        if (entity.Status == SignOffStatus.Approved)
        {
            return BadRequest(new { success = false, message = "Dokumen ini sudah disetujui." });
        }

        var isResubmit = entity.Status == SignOffStatus.RevisionRequested;
        if (isResubmit) entity.RevisionCount++;

        var now = DateTimeOffset.UtcNow;
        entity.Status = SignOffStatus.PendingClientApproval;
        entity.SubmittedByUserId = actor?.Id ?? _tenantService.UserId;
        entity.SubmittedAt = now;
        entity.UpdatedAt = now;

        _context.DeliverableSignOffHistories.Add(new DeliverableSignOffHistory
        {
            SignOffId = entity.Id,
            ActorUserId = actor?.Id ?? _tenantService.UserId,
            ActorName = actor?.FullName ?? "Pengguna",
            Action = isResubmit ? "Resubmitted" : "Submitted",
            Notes = isResubmit
                ? $"Pengajuan ulang pasca-revisi (Revisi #{entity.RevisionCount}) kepada {entity.ClientName}."
                : $"Diajukan kepada {entity.ClientName} untuk persetujuan UAT / BAST Digital.",
            CreatedAt = now
        });

        await _context.SaveChangesAsync();
        return Ok(new
        {
            success = true,
            message = $"Dokumen {entity.DocumentNumber} berhasil diajukan untuk persetujuan klien."
        });
    }

    [HttpPost("{id:int}/decision")]
    public async Task<IActionResult> ProcessClientDecision(int id, [FromBody] SignOffDecisionRequest request)
    {
        await EnsureSchemaAsync();
        var (allowed, viewerCompanyId, actor, isPmOrAdmin, errorResult) = await CheckModuleAccessAsync(requireOwnCompanyEnabled: false);
        if (!allowed) return errorResult!;

        var entity = await _context.DeliverableSignOffs.FirstOrDefaultAsync(s => s.Id == id);
        if (entity == null)
        {
            return NotFound(new { success = false, message = "Dokumen Sign-Off tidak ditemukan." });
        }

        if (entity.Status != SignOffStatus.PendingClientApproval)
        {
            return BadRequest(new { success = false, message = "Hanya dokumen berstatus Menunggu Persetujuan yang dapat diproses." });
        }

        var isClientCompanyViewer = viewerCompanyId.HasValue && entity.ClientCompanyId.HasValue && entity.ClientCompanyId.Value == viewerCompanyId.Value;
        var isAuthorizedInternalReviewer = (!entity.ClientCompanyId.HasValue && viewerCompanyId == entity.CompanyId && isPmOrAdmin);
        if (!_tenantService.IsSuperAdmin && !_tenantService.IsAdmin && !isClientCompanyViewer && !isAuthorizedInternalReviewer)
        {
            return StatusCode(403, new
            {
                success = false,
                message = "Persetujuan hanya dapat diberikan oleh perwakilan perusahaan Klien terkait atau Project Manager berwenang."
            });
        }

        var decisionKey = (request.Decision ?? string.Empty).Trim().ToLowerInvariant();
        var now = DateTimeOffset.UtcNow;
        var reviewerId = actor?.Id ?? _tenantService.UserId ?? "reviewer";
        var reviewerName = !string.IsNullOrWhiteSpace(request.ClientRepresentativeName)
            ? request.ClientRepresentativeName.Trim()
            : (actor?.FullName ?? "Perwakilan Klien");

        if (!string.IsNullOrWhiteSpace(request.ClientRepresentativeName))
        {
            entity.ClientRepresentativeName = request.ClientRepresentativeName.Trim();
        }
        else if (string.IsNullOrWhiteSpace(entity.ClientRepresentativeName))
        {
            entity.ClientRepresentativeName = reviewerName;
        }

        if (!string.IsNullOrWhiteSpace(request.ClientRepresentativeTitle))
        {
            entity.ClientRepresentativeTitle = request.ClientRepresentativeTitle.Trim();
        }
        else if (string.IsNullOrWhiteSpace(entity.ClientRepresentativeTitle) && actor != null)
        {
            entity.ClientRepresentativeTitle = actor.JobTitle;
        }

        string historyAction;
        string responseMessage;

        switch (decisionKey)
        {
            case "approve":
            case "approved":
                entity.Status = SignOffStatus.Approved;
                entity.DigitalSignatureHash = ComputeDigitalSignatureHash(entity, reviewerId, now);
                historyAction = "Approved";
                responseMessage = $"Dokumen {entity.DocumentNumber} resmi DISETUJUI dan disegel dengan tanda tangan BAST Digital.";
                break;

            case "requestrevision":
            case "revision":
                if (string.IsNullOrWhiteSpace(request.Notes))
                {
                    return BadRequest(new { success = false, message = "Catatan revisi wajib diisi saat meminta perbaikan hasil kerja." });
                }
                entity.Status = SignOffStatus.RevisionRequested;
                historyAction = "RevisionRequested";
                responseMessage = $"Permintaan revisi untuk {entity.DocumentNumber} telah dicatat.";
                break;

            case "reject":
            case "rejected":
                if (string.IsNullOrWhiteSpace(request.Notes))
                {
                    return BadRequest(new { success = false, message = "Alasan penolakan wajib diisi." });
                }
                entity.Status = SignOffStatus.Rejected;
                historyAction = "Rejected";
                responseMessage = $"Dokumen {entity.DocumentNumber} ditolak.";
                break;

            default:
                return BadRequest(new { success = false, message = "Keputusan harus berupa Approve, RequestRevision, atau Reject." });
        }

        entity.ReviewedByUserId = actor?.Id ?? _tenantService.UserId;
        entity.ReviewedAt = now;
        entity.DecisionNotes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        entity.UpdatedAt = now;

        _context.DeliverableSignOffHistories.Add(new DeliverableSignOffHistory
        {
            SignOffId = entity.Id,
            ActorUserId = actor?.Id ?? _tenantService.UserId,
            ActorName = reviewerName,
            Action = historyAction,
            Notes = string.IsNullOrWhiteSpace(request.Notes)
                ? (historyAction == "Approved" ? $"Disetujui & disahkan secara digital ({entity.DigitalSignatureHash?[..16]}...)." : null)
                : request.Notes.Trim(),
            CreatedAt = now
        });

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = responseMessage,
            data = new
            {
                id = entity.Id,
                status = entity.Status.ToString(),
                digitalSignatureHash = entity.DigitalSignatureHash,
                reviewedAt = entity.ReviewedAt
            }
        });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteSignOff(int id)
    {
        await EnsureSchemaAsync();
        var (allowed, viewerCompanyId, actor, isPmOrAdmin, errorResult) = await CheckModuleAccessAsync(requireOwnCompanyEnabled: true);
        if (!allowed) return errorResult!;

        var entity = await _context.DeliverableSignOffs.FirstOrDefaultAsync(s => s.Id == id);
        if (entity == null)
        {
            return NotFound(new { success = false, message = "Dokumen Sign-Off tidak ditemukan." });
        }

        if (!_tenantService.IsSuperAdmin && viewerCompanyId.HasValue && entity.CompanyId != viewerCompanyId.Value)
        {
            return Forbid();
        }
        if (!isPmOrAdmin && !(entity.Status == SignOffStatus.Draft && entity.SubmittedByUserId == actor?.Id))
        {
            return Forbid();
        }

        _context.DeliverableSignOffs.Remove(entity);
        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = $"Dokumen {entity.DocumentNumber} berhasil dihapus." });
    }

    [HttpGet("export-excel")]
    public async Task<IActionResult> ExportExcel([FromQuery] int? projectId = null)
    {
        await EnsureSchemaAsync();
        var (allowed, _, _, _, errorResult) = await CheckModuleAccessAsync(requireOwnCompanyEnabled: false);
        if (!allowed) return errorResult!;

        var query = _context.DeliverableSignOffs
            .Include(s => s.Project)
            .Include(s => s.Company)
            .Include(s => s.SubmittedByUser)
            .Include(s => s.ReviewedByUser)
            .AsNoTracking()
            .AsQueryable();

        if (projectId.HasValue) query = query.Where(s => s.ProjectId == projectId.Value);

        var items = await query.OrderByDescending(s => s.CreatedAt).ToListAsync();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("UAT_BAST_Digital");
        var headers = new[]
        {
            "No Dokumen", "Tipe", "Judul Deliverable", "Proyek", "Milestone",
            "Perusahaan Pelaksana", "Nama Klien", "PIC Klien", "Jabatan PIC",
            "Status", "Revisi Ke", "Tanggal Pengajuan", "Tanggal Keputusan",
            "Catatan Keputusan", "Hash Segel Digital (SHA-256)"
        };

        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#059669");
            cell.Style.Font.FontColor = XLColor.White;
        }

        for (int r = 0; r < items.Count; r++)
        {
            var s = items[r];
            var row = r + 2;
            ws.Cell(row, 1).Value = s.DocumentNumber;
            ws.Cell(row, 2).Value = s.SignOffType;
            ws.Cell(row, 3).Value = s.Title;
            ws.Cell(row, 4).Value = s.Project?.Name ?? "-";
            ws.Cell(row, 5).Value = s.MilestoneName ?? "-";
            ws.Cell(row, 6).Value = s.Company?.Name ?? "-";
            ws.Cell(row, 7).Value = s.ClientName;
            ws.Cell(row, 8).Value = s.ClientRepresentativeName ?? "-";
            ws.Cell(row, 9).Value = s.ClientRepresentativeTitle ?? "-";
            ws.Cell(row, 10).Value = s.Status.ToString();
            ws.Cell(row, 11).Value = s.RevisionCount;
            ws.Cell(row, 12).Value = s.SubmittedAt?.ToString("yyyy-MM-dd HH:mm") ?? "-";
            ws.Cell(row, 13).Value = s.ReviewedAt?.ToString("yyyy-MM-dd HH:mm") ?? "-";
            ws.Cell(row, 14).Value = s.DecisionNotes ?? "-";
            ws.Cell(row, 15).Value = s.DigitalSignatureHash ?? "-";
        }
        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        var fileName = $"Rekap_UAT_BAST_Digital_{DateTimeOffset.UtcNow:yyyyMMdd_HHmm}.xlsx";
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    [HttpGet("import-template")]
    public async Task<IActionResult> DownloadImportTemplate()
    {
        await EnsureSchemaAsync();
        var (allowed, _, _, _, errorResult) = await CheckModuleAccessAsync(requireOwnCompanyEnabled: true);
        if (!allowed) return errorResult!;

        var projects = await _context.Projects.AsNoTracking().OrderBy(p => p.Name).Take(30).ToListAsync();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Import_UAT_BAST");
        var headers = new[]
        {
            "Title", "SignOffType", "ProjectId", "MilestoneName",
            "ClientName", "ClientRepresentativeName", "ClientRepresentativeTitle",
            "Description", "ChecklistDeliverables (Pisahkan dengan ;)"
        };
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#059669");
            cell.Style.Font.FontColor = XLColor.White;
        }

        ws.Cell(2, 1).Value = "Serah Terima UAT Modul Pembayaran Fase 1";
        ws.Cell(2, 2).Value = "UAT & BAST";
        ws.Cell(2, 3).Value = projects.FirstOrDefault()?.Id ?? 0;
        ws.Cell(2, 4).Value = "Sprint 4 - Release v1.0";
        ws.Cell(2, 5).Value = projects.FirstOrDefault()?.ClientName ?? "PT Klien Mitra Utama";
        ws.Cell(2, 6).Value = "Budi Santoso";
        ws.Cell(2, 7).Value = "IT Project Owner";
        ws.Cell(2, 8).Value = "Seluruh skenario pengujian fungsional pembayaran telah berjalan sesuai spesifikasi.";
        ws.Cell(2, 9).Value = "Login & Otorisasi Role; Validasi Input Nominal & Selisih; Ekspor Laporan PDF/Excel";
        ws.Columns().AdjustToContents();

        var wsProj = wb.Worksheets.Add("Referensi_Proyek");
        wsProj.Cell(1, 1).Value = "ProjectId";
        wsProj.Cell(1, 2).Value = "Nama Proyek";
        wsProj.Row(1).Style.Font.Bold = true;
        for (int i = 0; i < projects.Count; i++)
        {
            wsProj.Cell(i + 2, 1).Value = projects[i].Id;
            wsProj.Cell(i + 2, 2).Value = projects[i].Name;
        }
        wsProj.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Template_Import_UAT_BAST_Digital.xlsx");
    }

    [HttpPost("import-excel")]
    public async Task<IActionResult> ImportExcel(IFormFile? file)
    {
        await EnsureSchemaAsync();
        var (allowed, viewerCompanyId, actor, _, errorResult) = await CheckModuleAccessAsync(requireOwnCompanyEnabled: true);
        if (!allowed) return errorResult!;

        if (file == null || file.Length == 0)
        {
            return BadRequest(new { success = false, message = "Berkas Excel (.xlsx) wajib diunggah." });
        }

        using var stream = new MemoryStream();
        await file.CopyToAsync(stream);
        stream.Position = 0;

        using var wb = new XLWorkbook(stream);
        var ws = wb.Worksheets.First();
        var targetCompanyId = viewerCompanyId ?? 4;
        var accessibleProjects = await _context.Projects.AsNoTracking().ToDictionaryAsync(p => p.Id);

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

            var title = row.Cell(1).GetString().Trim();
            if (string.IsNullOrWhiteSpace(title))
            {
                failedRows++;
                errors.Add($"Baris {r}: Kolom Title wajib diisi.");
                continue;
            }

            var signOffType = row.Cell(2).GetString().Trim();
            if (string.IsNullOrWhiteSpace(signOffType)) signOffType = "UAT & BAST";

            int? projId = null;
            if (int.TryParse(row.Cell(3).GetString().Trim(), out var parsedPid) && parsedPid > 0 && accessibleProjects.ContainsKey(parsedPid))
            {
                projId = parsedPid;
            }

            var milestone = row.Cell(4).GetString().Trim();
            var clientName = row.Cell(5).GetString().Trim();
            if (string.IsNullOrWhiteSpace(clientName))
            {
                clientName = projId.HasValue && !string.IsNullOrWhiteSpace(accessibleProjects[projId.Value].ClientName)
                    ? accessibleProjects[projId.Value].ClientName!
                    : "Instansi Klien";
            }

            var repName = row.Cell(6).GetString().Trim();
            var repTitle = row.Cell(7).GetString().Trim();
            var desc = row.Cell(8).GetString().Trim();
            var rawChecklist = row.Cell(9).GetString().Trim();
            string? checklistJson = null;
            if (!string.IsNullOrWhiteSpace(rawChecklist))
            {
                var parts = rawChecklist.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                checklistJson = System.Text.Json.JsonSerializer.Serialize(
                    parts.Select(p => new { item = p, passed = true }),
                    new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
            }

            var docNumber = await GenerateDocumentNumberAsync(signOffType, targetCompanyId);
            var now = DateTimeOffset.UtcNow;

            var entity = new DeliverableSignOff
            {
                DocumentNumber = docNumber,
                Title = title,
                SignOffType = signOffType,
                ProjectId = projId,
                ClientCompanyId = projId.HasValue ? accessibleProjects[projId.Value].ClientCompanyId : null,
                MilestoneName = string.IsNullOrWhiteSpace(milestone) ? null : milestone,
                ClientName = clientName,
                ClientRepresentativeName = string.IsNullOrWhiteSpace(repName) ? null : repName,
                ClientRepresentativeTitle = string.IsNullOrWhiteSpace(repTitle) ? null : repTitle,
                Description = string.IsNullOrWhiteSpace(desc) ? null : desc,
                DeliverableItemsJson = checklistJson,
                Status = SignOffStatus.Draft,
                CompanyId = targetCompanyId,
                SubmittedByUserId = actor?.Id ?? _tenantService.UserId,
                CreatedAt = now,
                UpdatedAt = now
            };

            _context.DeliverableSignOffs.Add(entity);
            await _context.SaveChangesAsync();

            _context.DeliverableSignOffHistories.Add(new DeliverableSignOffHistory
            {
                SignOffId = entity.Id,
                ActorUserId = actor?.Id ?? _tenantService.UserId,
                ActorName = actor?.FullName ?? "Pengguna",
                Action = "Created",
                Notes = $"Diimpor melalui Excel ({file.FileName}).",
                CreatedAt = now
            });
            await _context.SaveChangesAsync();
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
            message = $"Impor UAT & BAST selesai: {successRows} dokumen berhasil dibuat, {failedRows} gagal.",
            data = new { totalRows, successRows, failedRows, errors }
        });
    }
}
