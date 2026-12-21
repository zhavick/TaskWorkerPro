using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Persistence;

namespace TrackerKerja.WebApi.Controllers;

[ApiController]
[Route("api/sqltools")]
[Authorize]
public class SqlToolsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ISqlFormatterService _formatterService;
    private readonly ICurrentTenantService? _tenantService;

    public SqlToolsController(
        AppDbContext context,
        ISqlFormatterService formatterService,
        ICurrentTenantService? tenantService = null)
    {
        _context = context;
        _formatterService = formatterService;
        _tenantService = tenantService;
    }

    private async Task SyncPostgresSequenceAsync(string tableName)
    {
        if (!_context.Database.IsRelational()) return;
        var providerName = _context.Database.ProviderName ?? string.Empty;
        if (!providerName.Contains("Npgsql", StringComparison.OrdinalIgnoreCase)) return;

        try
        {
            await _context.Database.ExecuteSqlRawAsync(
                $"SELECT setval(pg_get_serial_sequence('{tableName}', 'id'), COALESCE((SELECT MAX(id) FROM {tableName}), 1), (SELECT COUNT(*) > 0 FROM {tableName}));");
        }
        catch
        {
            // Ignore if sequence does not exist
        }
    }

    [HttpPost("format")]
    public async Task<IActionResult> FormatSql([FromBody] SqlFormatRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Sql))
        {
            return BadRequest(new { success = false, message = "Kueri SQL tidak boleh kosong." });
        }

        var result = _formatterService.Format(request);

        int? savedNoteId = null;
        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            // 1. Simpan sebagai Catatan (WorkNote)
            var userId = _tenantService?.UserId ?? User?.FindFirstValue(ClaimTypes.NameIdentifier);
            var companyId = _tenantService?.CompanyId;
            if (!companyId.HasValue && !string.IsNullOrEmpty(userId))
            {
                companyId = await _context.Users
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .Where(u => u.Id == userId)
                    .Select(u => u.CompanyId)
                    .FirstOrDefaultAsync();
            }

            var dialectLabel = WebUtility.HtmlEncode(result.Dialect ?? request.Dialect ?? "SQL");
            var encodedSql = WebUtility.HtmlEncode(result.FormattedSql);
            var note = new WorkNote
            {
                Title = request.Name.Trim(),
                ContentHtml = $"<p><strong>SQL Beautifier ({dialectLabel})</strong></p><pre><code class=\"language-sql\">{encodedSql}</code></pre>",
                Category = "SQL",
                Color = "#0EA5E9",
                IsPinned = false,
                TaskId = request.TaskId,
                CompanyId = companyId,
                AuthorUserId = userId,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            await SyncPostgresSequenceAsync("notes");
            _context.Notes.Add(note);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                await SyncPostgresSequenceAsync("notes");
                await _context.SaveChangesAsync();
            }
            savedNoteId = note.Id;

            // 2. Simpan juga ke riwayat SQL (non-fatal jika tabel history bermasalah)
            try
            {
                await SyncPostgresSequenceAsync("sql_histories");
                var history = new SqlHistory
                {
                    Name = request.Name.Trim(),
                    Content = result.FormattedSql,
                    Dialect = result.Dialect,
                    TaskId = request.TaskId,
                    CreatedAt = DateTimeOffset.UtcNow
                };
                _context.SqlHistories.Add(history);
                await _context.SaveChangesAsync();
            }
            catch
            {
                // Pastikan penyimpanan catatan tetap berhasil meskipun riwayat gagal
            }
        }

        return Ok(new
        {
            success = true,
            savedNoteId,
            data = result
        });
    }

    [HttpPost("minify")]
    public IActionResult MinifySql([FromBody] SqlMinifyRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Sql))
        {
            return BadRequest(new { success = false, message = "Kueri SQL tidak boleh kosong." });
        }

        var result = _formatterService.Minify(request);

        return Ok(new
        {
            success = true,
            data = result
        });
    }

    [HttpPost("validate")]
    public IActionResult ValidateSql([FromBody] SqlValidationRequest request)
    {
        if (request == null)
        {
            return BadRequest(new { success = false, message = "Permintaan tidak valid." });
        }

        var result = _formatterService.Validate(request);

        return Ok(new
        {
            success = true,
            data = result
        });
    }

    [HttpGet("dialects")]
    public IActionResult GetDialects()
    {
        var dialects = _formatterService.GetSupportedDialects();

        return Ok(new
        {
            success = true,
            data = dialects
        });
    }

    [HttpGet("samples/{dialect}")]
    public IActionResult GetSampleQuery(string dialect, [FromQuery] string? type = "basic")
    {
        var sample = _formatterService.GetSampleQuery(dialect, type ?? "basic");

        return Ok(new
        {
            success = true,
            data = new
            {
                dialect,
                sampleType = type ?? "basic",
                query = sample
            }
        });
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory()
    {
        var history = await _context.SqlHistories
            .Include(h => h.Task)
            .AsNoTracking()
            .OrderByDescending(h => h.CreatedAt)
            .Take(50)
            .Select(h => new
            {
                h.Id,
                h.Name,
                h.Dialect,
                h.Content,
                h.TaskId,
                TaskTitle = h.Task != null ? h.Task.Title : null,
                h.CreatedAt
            })
            .ToListAsync();

        return Ok(new
        {
            success = true,
            data = history
        });
    }

    [HttpDelete("history/{id}")]
    public async Task<IActionResult> DeleteHistory(int id)
    {
        var item = await _context.SqlHistories.FirstOrDefaultAsync(h => h.Id == id);
        if (item == null)
        {
            return NotFound(new { success = false, message = "Riwayat SQL tidak ditemukan." });
        }

        _context.SqlHistories.Remove(item);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Riwayat SQL berhasil dihapus."
        });
    }
}
