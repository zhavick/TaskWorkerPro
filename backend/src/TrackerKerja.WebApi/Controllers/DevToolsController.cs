using System.Net;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Persistence;

namespace TrackerKerja.WebApi.Controllers;

[ApiController]
[Route("api/dev-tools")]
[Route("api/devtools")]
[Route("api/jsontools")]
[Authorize]
public class DevToolsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService? _tenantService;

    public DevToolsController(AppDbContext context, ICurrentTenantService? tenantService = null)
    {
        _context = context;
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

    private async Task<(string? userId, int? companyId)> ResolveAuthorContextAsync()
    {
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
        return (userId, companyId);
    }

    private async Task<int> SaveAsWorkNoteAsync(string title, string codeContent, string language, string category, string color, int? taskId)
    {
        var (userId, companyId) = await ResolveAuthorContextAsync();
        var encodedCode = WebUtility.HtmlEncode(codeContent);
        var headerLabel = language.Equals("sql", StringComparison.OrdinalIgnoreCase)
            ? "SQL Beautifier"
            : "JSON Beautifier";
        var contentHtml = $"<p><strong>{headerLabel}</strong></p><pre><code class=\"language-{language}\">{encodedCode}</code></pre>";

        var note = new WorkNote
        {
            Title = title.Trim(),
            ContentHtml = contentHtml,
            Category = category,
            Color = color,
            IsPinned = false,
            TaskId = taskId,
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

        return note.Id;
    }

    [HttpPost("json/format")]
    [HttpPost("format")]
    public async Task<IActionResult> FormatJson([FromBody] JsonFormatRequest request)
    {
        var jsonToFormat = request.ResolvedJson;
        if (string.IsNullOrWhiteSpace(jsonToFormat))
        {
            return BadRequest(new { success = false, message = "Payload JSON tidak boleh kosong." });
        }

        try
        {
            using var doc = JsonDocument.Parse(jsonToFormat);
            var prettyJson = JsonSerializer.Serialize(doc.RootElement, new JsonSerializerOptions { WriteIndented = true });

            int? savedNoteId = null;
            if (!string.IsNullOrWhiteSpace(request.Name))
            {
                // 1. Simpan sebagai Catatan (WorkNote)
                savedNoteId = await SaveAsWorkNoteAsync(
                    request.Name,
                    prettyJson,
                    "json",
                    "JSON",
                    "#6366F1",
                    request.TaskId);

                // 2. Simpan juga ke riwayat JSON (non-fatal jika tabel history bermasalah)
                try
                {
                    await SyncPostgresSequenceAsync("json_histories");
                    var history = new JsonHistory
                    {
                        Name = request.Name.Trim(),
                        Content = prettyJson,
                        TaskId = request.TaskId,
                        CreatedAt = DateTimeOffset.UtcNow
                    };
                    _context.JsonHistories.Add(history);
                    await _context.SaveChangesAsync();
                }
                catch
                {
                    // Pastikan penyimpanan catatan tetap berhasil meskipun riwayat gagal
                }
            }

            return Ok(new { 
                success = true, 
                formatted = prettyJson,
                savedNoteId,
                data = new { formatted = prettyJson, savedNoteId }
            });
        }
        catch (JsonException ex)
        {
            return BadRequest(new { success = false, message = "Format JSON tidak valid: " + ex.Message });
        }
    }

    [HttpGet("json/history")]
    [HttpGet("history")]
    public async Task<IActionResult> GetJsonHistory()
    {
        var history = await _context.JsonHistories
            .Include(h => h.Task)
            .AsNoTracking()
            .OrderByDescending(h => h.CreatedAt)
            .Take(50)
            .Select(h => new { 
                h.Id, 
                h.Name, 
                h.Content, 
                h.TaskId, 
                TaskTitle = h.Task != null ? h.Task.Title : null, 
                h.CreatedAt 
            })
            .ToListAsync();

        return Ok(new { success = true, data = history });
    }

    [HttpDelete("json/history/{id}")]
    [HttpDelete("history/{id}")]
    public async Task<IActionResult> DeleteJsonHistory(int id)
    {
        var item = await _context.JsonHistories.FirstOrDefaultAsync(h => h.Id == id);
        if (item == null) return NotFound(new { success = false, message = "Riwayat JSON tidak ditemukan." });

        _context.JsonHistories.Remove(item);
        await _context.SaveChangesAsync();
        return Ok(new { success = true, message = "Riwayat JSON berhasil dihapus." });
    }

    [HttpPost("sql/format")]
    public async Task<IActionResult> FormatSql([FromBody] SqlFormatRequest request)
    {
        // Simple beautifier keyword formatting
        var keywords = new[] { "SELECT", "FROM", "WHERE", "JOIN", "LEFT JOIN", "RIGHT JOIN", "INNER JOIN", "GROUP BY", "ORDER BY", "HAVING", "INSERT INTO", "VALUES", "UPDATE", "SET", "DELETE FROM" };
        var formatted = request.SqlString;

        foreach (var kw in keywords)
        {
            formatted = System.Text.RegularExpressions.Regex.Replace(
                formatted,
                @"\b" + kw + @"\b",
                "\n" + kw,
                System.Text.RegularExpressions.RegexOptions.IgnoreCase
            );
        }

        int? savedNoteId = null;
        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            savedNoteId = await SaveAsWorkNoteAsync(
                request.Name,
                formatted.Trim(),
                "sql",
                "SQL",
                "#0EA5E9",
                request.TaskId);

            try
            {
                await SyncPostgresSequenceAsync("sql_histories");
                var history = new SqlHistory
                {
                    Name = request.Name.Trim(),
                    Content = formatted.Trim(),
                    Dialect = request.Dialect ?? "PostgreSQL",
                    TaskId = request.TaskId,
                    CreatedAt = DateTimeOffset.UtcNow
                };
                _context.SqlHistories.Add(history);
                await _context.SaveChangesAsync();
            }
            catch
            {
                // Non-fatal
            }
        }

        return Ok(new { success = true, formatted = formatted.Trim(), savedNoteId });
    }

    [HttpGet("sql/history")]
    public async Task<IActionResult> GetSqlHistory()
    {
        var history = await _context.SqlHistories
            .Include(h => h.Task)
            .AsNoTracking()
            .OrderByDescending(h => h.CreatedAt)
            .Take(50)
            .Select(h => new { 
                h.Id, 
                h.Name, 
                h.Dialect, 
                h.Content, 
                h.TaskId, 
                TaskTitle = h.Task != null ? h.Task.Title : null, 
                h.CreatedAt 
            })
            .ToListAsync();

        return Ok(new { success = true, data = history });
    }
}
