using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Persistence;

namespace TrackerKerja.WebApi.Controllers;

[ApiController]
[Route("api/documents")]
[Authorize]
public class DocumentsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _tenantService;
    private readonly IWebHostEnvironment _environment;

    private static bool _tablesChecked = false;
    private static readonly SemaphoreSlim _tableLock = new(1, 1);

    public DocumentsController(AppDbContext context, ICurrentTenantService tenantService, IWebHostEnvironment environment)
    {
        _context = context;
        _tenantService = tenantService;
        _environment = environment;
    }

    private async Task EnsureDocumentTablesAsync()
    {
        if (_tablesChecked) return;
        await _tableLock.WaitAsync();
        try
        {
            if (_tablesChecked) return;
            if (_context.Database.IsRelational())
            {
                await _context.Database.ExecuteSqlRawAsync(@"
                    CREATE TABLE IF NOT EXISTS documents (
                        id SERIAL PRIMARY KEY,
                        title VARCHAR(255) NOT NULL,
                        description TEXT,
                        file_name VARCHAR(255) NOT NULL,
                        file_storage_path VARCHAR(500) NOT NULL,
                        file_size BIGINT NOT NULL DEFAULT 0,
                        content_type VARCHAR(100) NOT NULL DEFAULT 'application/octet-stream',
                        category VARCHAR(100) NOT NULL DEFAULT 'Umum',
                        company_id INTEGER NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                        project_id INTEGER REFERENCES projects(id) ON DELETE SET NULL,
                        uploaded_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
                        created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
                    );
                    CREATE INDEX IF NOT EXISTS ix_documents_company_id ON documents(company_id);
                    CREATE INDEX IF NOT EXISTS ix_documents_category ON documents(category);
                ");
            }
            _tablesChecked = true;
        }
        catch
        {
            // Ignore if already created or using in-memory provider
        }
        finally
        {
            _tableLock.Release();
        }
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

    private async Task<bool> IsUserProjectManagerOrAboveAsync()
    {
        if (_tenantService.IsSuperAdmin || _tenantService.IsAdmin || _tenantService.IsProjectManager)
        {
            return true;
        }

        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId))
        {
            return false;
        }

        var hasRole = await _context.UserRoles
            .AsNoTracking()
            .AnyAsync(ur => ur.UserId == userId && (
                ur.RoleId == "r-admin" ||
                ur.RoleId == "r-superadmin" ||
                ur.RoleId == "r-pm" ||
                ur.RoleId == "r-project-manager" ||
                _context.Roles.Any(r => r.Id == ur.RoleId && (
                    r.Name == "Administrator" ||
                    r.Name == "Admin" ||
                    r.Name == "SuperAdmin" ||
                    r.Name == "Project Manager" ||
                    r.Name == "ProjectManager" ||
                    r.Name == "PM"))));

        if (hasRole) return true;

        var dbUser = await _context.Users.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (dbUser == null) return false;

        return dbUser.Id == "usr-superadmin" ||
               (dbUser.Email != null && (
                   dbUser.Email.Equals("admin@trackerkerja.local", StringComparison.OrdinalIgnoreCase) ||
                   dbUser.Email.Equals("admin@trackerkerja.com", StringComparison.OrdinalIgnoreCase))) ||
               dbUser.JobTitle.Contains("Admin", StringComparison.OrdinalIgnoreCase) ||
               dbUser.JobTitle.Contains("Project Manager", StringComparison.OrdinalIgnoreCase) ||
               dbUser.JobTitle.Equals("PM", StringComparison.OrdinalIgnoreCase);
    }

    private async Task<IActionResult?> ValidateFileSizeAndQuotaAsync(Company company, long fileSize, long replacedFileSize = 0)
    {
        if (company.MaxUploadFileSizeBytes > 0 && fileSize > company.MaxUploadFileSizeBytes)
        {
            var maxFileMb = Math.Round((double)company.MaxUploadFileSizeBytes / (1024 * 1024), 1);
            var actualMb = Math.Round((double)fileSize / (1024 * 1024), 2);
            return BadRequest(new
            {
                success = false,
                message = $"Ukuran berkas ({actualMb} MB) melebihi batas maksimum per berkas ({maxFileMb} MB) yang diizinkan untuk perusahaan '{company.Name}'."
            });
        }

        if (company.MaxStorageSizeBytes > 0)
        {
            var currentDocStorage = await _context.Documents.Where(d => d.CompanyId == company.Id).SumAsync(d => (long)d.FileSize);
            var currentNoteStorage = await _context.Notes.Where(n => n.CompanyId == company.Id).SelectMany(n => n.Attachments).SumAsync(na => (long)na.FileSize);
            if (currentDocStorage + currentNoteStorage - replacedFileSize + fileSize > company.MaxStorageSizeBytes)
            {
                var maxStorageMb = Math.Round((double)company.MaxStorageSizeBytes / (1024 * 1024), 1);
                return BadRequest(new
                {
                    success = false,
                    message = $"Kapasitas penyimpanan perusahaan '{company.Name}' telah mencapai batas kuota ({maxStorageMb} MB). Silakan hubungi Administrator untuk memperbesar kuota atau lakukan pembersihan berkas."
                });
            }
        }

        return null;
    }

    private async Task<(string FullPath, string SafeFileName)> SavePhysicalDocumentAsync(IFormFile file, int companyId)
    {
        var uploadRoot = Path.Combine(_environment.ContentRootPath, "uploads", "documents", companyId.ToString());
        if (!Directory.Exists(uploadRoot))
        {
            Directory.CreateDirectory(uploadRoot);
        }

        var safeFileName = Path.GetFileName(file.FileName);
        var uniqueFileName = $"{Guid.NewGuid():N}_{safeFileName}";
        var fullFilePath = Path.Combine(uploadRoot, uniqueFileName);

        using (var stream = new FileStream(fullFilePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        return (fullFilePath, safeFileName);
    }

    [HttpGet]
    public async Task<IActionResult> GetDocuments(
        [FromQuery] int? companyId = null,
        [FromQuery] int? projectId = null,
        [FromQuery] string? category = null,
        [FromQuery] string? search = null)
    {
        await EnsureDocumentTablesAsync();
        var userCompanyId = await GetUserCompanyIdAsync();
        var query = _context.Documents
            .Include(d => d.Company)
            .Include(d => d.Project)
            .Include(d => d.UploadedByUser)
            .AsNoTracking()
            .AsQueryable();

        if (!_tenantService.IsSuperAdmin)
        {
            if (userCompanyId.HasValue)
            {
                query = query.Where(d => d.CompanyId == userCompanyId.Value);
            }
        }
        else if (companyId.HasValue)
        {
            query = query.Where(d => d.CompanyId == companyId.Value);
        }

        if (projectId.HasValue)
        {
            query = query.Where(d => d.ProjectId == projectId.Value);
        }

        if (!string.IsNullOrWhiteSpace(category) && category != "all")
        {
            query = query.Where(d => d.Category == category.Trim());
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(d => d.Title.ToLower().Contains(s) || 
                                     d.FileName.ToLower().Contains(s) || 
                                     (d.Description != null && d.Description.ToLower().Contains(s)));
        }

        var docs = await query
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();

        var dtos = docs.Select(d => new CompanyDocumentDto(
            d.Id,
            d.Title,
            d.Description,
            d.FileName,
            d.FileSize,
            d.ContentType,
            d.Category,
            d.CompanyId,
            d.Company?.Name,
            d.ProjectId,
            d.Project?.Name,
            d.UploadedByUserId,
            d.UploadedByUser?.FullName,
            d.CreatedAt
        )).ToList();

        return Ok(new { success = true, data = dtos });
    }

    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadDocument(
        [FromForm] IFormFile file,
        [FromForm] string title,
        [FromForm] string? description,
        [FromForm] string? category,
        [FromForm] int? companyId,
        [FromForm] int? projectId)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { success = false, message = "File berkas wajib diunggah." });
        }

        var currentUserId = _tenantService.UserId;
        if (string.IsNullOrEmpty(currentUserId))
        {
            return Unauthorized(new { success = false, message = "Pengguna tidak terautentikasi." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        int? targetCompanyId;
        if (!_tenantService.IsSuperAdmin)
        {
            if (!userCompanyId.HasValue)
            {
                return BadRequest(new { success = false, message = "Pengguna tidak terhubung dengan perusahaan manapun." });
            }
            if (companyId.HasValue && companyId.Value != userCompanyId.Value)
            {
                return StatusCode(403, new { success = false, message = "Anda tidak diizinkan mengunggah dokumen ke perusahaan lain." });
            }
            targetCompanyId = userCompanyId.Value;
        }
        else
        {
            targetCompanyId = companyId ?? userCompanyId;
        }

        if (!targetCompanyId.HasValue)
        {
            return BadRequest(new { success = false, message = "Perusahaan wajib ditentukan untuk mengunggah berkas." });
        }

        var company = await _context.Companies.FirstOrDefaultAsync(c => c.Id == targetCompanyId.Value);
        if (company == null)
        {
            return BadRequest(new { success = false, message = "Perusahaan tidak valid." });
        }
        if (!company.EnableDms)
        {
            return StatusCode(403, new { success = false, message = "Modul Document Management System (DMS) dinonaktifkan untuk perusahaan ini. Hubungi Administrator untuk mengaktifkan modul." });
        }

        // Enforce Per-Company Max File Size Limit & Storage Quota
        var sizeError = await ValidateFileSizeAndQuotaAsync(company, file.Length);
        if (sizeError != null) return sizeError;

        if (projectId.HasValue)
        {
            var project = await _context.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == projectId.Value);
            if (project == null || (project.CompanyId.HasValue && project.CompanyId.Value != targetCompanyId.Value))
            {
                return BadRequest(new { success = false, message = "Proyek tidak sesuai dengan perusahaan dokumen." });
            }
        }

        var (fullFilePath, safeFileName) = await SavePhysicalDocumentAsync(file, targetCompanyId.Value);

        await EnsureDocumentTablesAsync();

        string? validUploadedByUserId = null;
        var userExists = await _context.Users.AnyAsync(u => u.Id == currentUserId);
        if (userExists)
        {
            validUploadedByUserId = currentUserId;
        }
        else
        {
            var emailClaim = User?.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
            if (!string.IsNullOrEmpty(emailClaim))
            {
                var userByEmail = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == emailClaim);
                if (userByEmail != null) validUploadedByUserId = userByEmail.Id;
            }
        }

        var docTitle = string.IsNullOrWhiteSpace(title) ? Path.GetFileNameWithoutExtension(safeFileName) : title.Trim();

        var document = new CompanyDocument
        {
            Title = docTitle,
            Description = description?.Trim(),
            FileName = safeFileName,
            FileStoragePath = fullFilePath,
            FileSize = file.Length,
            ContentType = ResolveContentType(safeFileName, file.ContentType),
            Category = string.IsNullOrWhiteSpace(category) ? "Umum" : category.Trim(),
            CompanyId = targetCompanyId.Value,
            ProjectId = projectId,
            UploadedByUserId = validUploadedByUserId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        try
        {
            _context.Documents.Add(document);
            await _context.SaveChangesAsync();

            return Ok(new { success = true, message = "Dokumen berhasil diunggah.", data = document });
        }
        catch (Exception ex)
        {
            var innerMsg = ex.InnerException?.Message ?? ex.Message;
            return StatusCode(500, new
            {
                success = false,
                message = $"Gagal menyimpan dokumen: {innerMsg}",
                detail = ex.ToString()
            });
        }
    }

    private static string ResolveContentType(string fileName, string? currentContentType)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            ".svg" => "image/svg+xml",
            ".ico" => "image/x-icon",
            ".bmp" => "image/bmp",
            ".txt" => "text/plain; charset=utf-8",
            ".csv" => "text/csv; charset=utf-8",
            ".md" => "text/markdown; charset=utf-8",
            ".json" => "application/json; charset=utf-8",
            ".xml" => "application/xml; charset=utf-8",
            ".yaml" or ".yml" => "text/yaml; charset=utf-8",
            ".sql" => "text/plain; charset=utf-8",
            ".log" => "text/plain; charset=utf-8",
            ".html" or ".htm" => "text/html; charset=utf-8",
            ".css" => "text/css; charset=utf-8",
            ".js" => "text/javascript; charset=utf-8",
            ".ts" or ".tsx" => "text/plain; charset=utf-8",
            ".zip" => "application/zip",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xls" => "application/vnd.ms-excel",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".ppt" => "application/vnd.ms-powerpoint",
            ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            _ => string.IsNullOrWhiteSpace(currentContentType) ? "application/octet-stream" : currentContentType
        };
    }

    private string? ResolveDocumentFilePath(CompanyDocument doc)
    {
        if (!string.IsNullOrWhiteSpace(doc.FileStoragePath) && System.IO.File.Exists(doc.FileStoragePath))
        {
            return doc.FileStoragePath;
        }

        var rawDiskName = !string.IsNullOrWhiteSpace(doc.FileStoragePath)
            ? Path.GetFileName(doc.FileStoragePath.Replace('\\', '/'))
            : doc.FileName;
        var fileName = string.IsNullOrWhiteSpace(rawDiskName) ? doc.FileName : rawDiskName;
        var originalFileName = doc.FileName;

        var candidatePaths = new List<string>
        {
            Path.Combine(_environment.ContentRootPath, "uploads", "documents", doc.CompanyId.ToString(), fileName),
            Path.Combine(_environment.ContentRootPath, "uploads", "documents", doc.CompanyId.ToString(), originalFileName),
            Path.Combine(_environment.ContentRootPath, "uploads", "documents", fileName),
            Path.Combine(_environment.ContentRootPath, "uploads", fileName),
            Path.Combine(_environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot"), "uploads", "documents", doc.CompanyId.ToString(), fileName),
            Path.Combine(_environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot"), "uploads", "documents", doc.CompanyId.ToString(), originalFileName),
            Path.Combine(Directory.GetCurrentDirectory(), "uploads", "documents", doc.CompanyId.ToString(), fileName),
            Path.Combine(Directory.GetCurrentDirectory(), "uploads", "documents", doc.CompanyId.ToString(), originalFileName)
        };

        if (!string.IsNullOrWhiteSpace(doc.FileStoragePath))
        {
            var trimmed = doc.FileStoragePath.TrimStart('/', '\\');
            candidatePaths.Add(Path.Combine(_environment.ContentRootPath, trimmed));
            candidatePaths.Add(Path.Combine(_environment.ContentRootPath, "uploads", trimmed));
        }

        foreach (var path in candidatePaths)
        {
            if (System.IO.File.Exists(path)) return path;
        }

        // Deep wildcard fallback in uploads folder
        var uploadRoot = Path.Combine(_environment.ContentRootPath, "uploads");
        if (Directory.Exists(uploadRoot))
        {
            var matches = Directory.GetFiles(uploadRoot, fileName, SearchOption.AllDirectories);
            if (matches.Length == 0 && !string.IsNullOrWhiteSpace(originalFileName))
            {
                matches = Directory.GetFiles(uploadRoot, originalFileName, SearchOption.AllDirectories);
            }
            if (matches.Length > 0)
            {
                return matches[0];
            }
        }

        return null;
    }

    [HttpGet("{id:int}/download")]
    public async Task<IActionResult> DownloadDocument(int id)
    {
        var doc = await _context.Documents.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (doc == null)
        {
            return NotFound(new { success = false, message = "Dokumen tidak ditemukan." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && !_tenantService.IsAdmin && userCompanyId.HasValue && doc.CompanyId != userCompanyId.Value && doc.Category != "SOP")
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mengunduh dokumen ini." });
        }

        var foundPath = ResolveDocumentFilePath(doc);
        if (string.IsNullOrEmpty(foundPath) || !System.IO.File.Exists(foundPath))
        {
            return NotFound(new { success = false, message = "Berkas fisik tidak ditemukan di server." });
        }

        var fileBytes = await System.IO.File.ReadAllBytesAsync(foundPath);
        var contentType = ResolveContentType(doc.FileName, doc.ContentType);
        return File(fileBytes, contentType, doc.FileName);
    }

    [HttpGet("{id:int}/preview")]
    public async Task<IActionResult> PreviewDocument(int id)
    {
        var doc = await _context.Documents.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (doc == null)
        {
            return NotFound(new { success = false, message = "Dokumen tidak ditemukan." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && !_tenantService.IsAdmin && userCompanyId.HasValue && doc.CompanyId != userCompanyId.Value && doc.Category != "SOP")
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak melihat pratinjau dokumen ini." });
        }

        var foundPath = ResolveDocumentFilePath(doc);
        if (string.IsNullOrEmpty(foundPath) || !System.IO.File.Exists(foundPath))
        {
            return NotFound(new { success = false, message = "Berkas fisik tidak ditemukan di server." });
        }

        var fileBytes = await System.IO.File.ReadAllBytesAsync(foundPath);
        var contentType = ResolveContentType(doc.FileName, doc.ContentType);
        if (Response != null)
        {
            Response.Headers["Content-Disposition"] = "inline";
        }
        return File(fileBytes, contentType);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateDocument(int id, [FromBody] UpdateDocumentRequest request)
    {
        var doc = await _context.Documents.FirstOrDefaultAsync(d => d.Id == id);
        if (doc == null)
        {
            return NotFound(new { success = false, message = "Dokumen tidak ditemukan." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && doc.CompanyId != userCompanyId.Value)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mengubah dokumen perusahaan lain." });
        }

        var currentUserId = _tenantService.UserId;
        var isUploader = !string.IsNullOrEmpty(currentUserId) && doc.UploadedByUserId == currentUserId;
        var isPmOrAbove = await IsUserProjectManagerOrAboveAsync();
        if (!isUploader && !isPmOrAbove)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mengedit dokumen ini. Hanya pengunggah dokumen atau Project Manager hingga Administrator yang diizinkan." });
        }

        if (request.ProjectId.HasValue)
        {
            var project = await _context.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == request.ProjectId.Value);
            if (project == null || (project.CompanyId.HasValue && project.CompanyId.Value != doc.CompanyId))
            {
                return BadRequest(new { success = false, message = "Proyek tidak sesuai dengan perusahaan dokumen." });
            }
        }

        doc.Title = string.IsNullOrWhiteSpace(request.Title) ? doc.Title : request.Title.Trim();
        doc.Description = request.Description?.Trim();
        doc.Category = string.IsNullOrWhiteSpace(request.Category) ? "Umum" : request.Category.Trim();
        doc.ProjectId = request.ProjectId;
        doc.UpdatedAt = DateTimeOffset.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Data dokumen berhasil diperbarui.", data = doc });
    }

    [HttpPut("{id:int}/upload")]
    [HttpPost("{id:int}/edit")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateDocumentWithFile(
        int id,
        [FromForm] IFormFile? file,
        [FromForm] string title,
        [FromForm] string? description,
        [FromForm] string? category,
        [FromForm] int? projectId)
    {
        await EnsureDocumentTablesAsync();

        var doc = await _context.Documents.FirstOrDefaultAsync(d => d.Id == id);
        if (doc == null)
        {
            return NotFound(new { success = false, message = "Dokumen tidak ditemukan." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && doc.CompanyId != userCompanyId.Value)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mengubah dokumen perusahaan lain." });
        }

        var currentUserId = _tenantService.UserId;
        var isUploader = !string.IsNullOrEmpty(currentUserId) && doc.UploadedByUserId == currentUserId;
        var isPmOrAbove = await IsUserProjectManagerOrAboveAsync();
        if (!isUploader && !isPmOrAbove)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mengedit dokumen ini. Hanya pengunggah dokumen atau Project Manager hingga Administrator yang diizinkan." });
        }

        if (projectId.HasValue)
        {
            var project = await _context.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == projectId.Value);
            if (project == null || (project.CompanyId.HasValue && project.CompanyId.Value != doc.CompanyId))
            {
                return BadRequest(new { success = false, message = "Proyek tidak sesuai dengan perusahaan dokumen." });
            }
        }

        if (file != null && file.Length > 0)
        {
            var company = await _context.Companies.FirstOrDefaultAsync(c => c.Id == doc.CompanyId);
            if (company == null)
            {
                return BadRequest(new { success = false, message = "Perusahaan dokumen tidak valid." });
            }

            var sizeError = await ValidateFileSizeAndQuotaAsync(company, file.Length, doc.FileSize);
            if (sizeError != null) return sizeError;

            var oldFilePath = doc.FileStoragePath;
            var (fullFilePath, safeFileName) = await SavePhysicalDocumentAsync(file, doc.CompanyId);

            if (!string.IsNullOrWhiteSpace(oldFilePath) && System.IO.File.Exists(oldFilePath))
            {
                try { System.IO.File.Delete(oldFilePath); } catch { }
            }

            doc.FileName = safeFileName;
            doc.FileStoragePath = fullFilePath;
            doc.FileSize = file.Length;
            doc.ContentType = ResolveContentType(safeFileName, file.ContentType);
        }

        if (!string.IsNullOrWhiteSpace(title))
        {
            doc.Title = title.Trim();
        }
        doc.Description = description?.Trim();
        doc.Category = string.IsNullOrWhiteSpace(category) ? doc.Category : category.Trim();
        doc.ProjectId = projectId;
        doc.UpdatedAt = DateTimeOffset.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Dokumen berhasil diperbarui.", data = doc });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteDocument(int id)
    {
        var doc = await _context.Documents.FirstOrDefaultAsync(d => d.Id == id);
        if (doc == null)
        {
            return NotFound(new { success = false, message = "Dokumen tidak ditemukan." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && doc.CompanyId != userCompanyId.Value)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak menghapus dokumen perusahaan lain." });
        }

        var isPmOrAbove = await IsUserProjectManagerOrAboveAsync();
        if (!isPmOrAbove)
        {
            return StatusCode(403, new { success = false, message = "Hanya role Project Manager hingga Administrator yang diizinkan menghapus dokumen." });
        }

        if (System.IO.File.Exists(doc.FileStoragePath))
        {
            try
            {
                System.IO.File.Delete(doc.FileStoragePath);
            }
            catch
            {
                // Ignore physical file delete error if locked
            }
        }

        _context.Documents.Remove(doc);
        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Dokumen berhasil dihapus." });
    }
}

