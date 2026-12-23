using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.WebApi.Services;

namespace TrackerKerja.WebApi.Controllers;

[ApiController]
[Route("api/sync")]
public class SyncController : ControllerBase
{
    private static readonly HashSet<string> LeakedSyncKeys = new(StringComparer.Ordinal)
    {
        "TK-SYNC-VUBKJ5PNX3PHI1WX",
        "TK-SYNC-TNEBGVH4EEVMPCQ9",
        "TRACKERKERJA_SYNC_SECRET_DEFAULT_2026"
    };

    private readonly ISyncService _syncService;
    private readonly ICurrentTenantService _tenantService;
    private readonly IConfiguration _configuration;
    private readonly AppDbContext? _context;
    private readonly IServiceScopeFactory? _scopeFactory;

    public SyncController(
        ISyncService syncService,
        ICurrentTenantService tenantService,
        IConfiguration configuration,
        AppDbContext? context = null,
        IServiceScopeFactory? scopeFactory = null)
    {
        _syncService = syncService;
        _tenantService = tenantService;
        _configuration = configuration;
        _context = context;
        _scopeFactory = scopeFactory;
    }

    [HttpGet("ping")]
    [AllowAnonymous]
    public async Task<IActionResult> Ping()
    {
        var info = await _syncService.GetLocalPingInfoAsync();
        return Ok(info);
    }

    [HttpPost("ping-host")]
    [Authorize]
    public async Task<IActionResult> PingHost([FromBody] PingHostRequest request)
    {
        if (!IsAdmin())
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(request.HostUrl))
        {
            return BadRequest(new { success = false, message = "URL Host tidak boleh kosong." });
        }

        try
        {
            var pingInfo = await _syncService.PingRemoteHostAsync(request.HostUrl, request.ApiKey, request.AllowUntrustedSsl);
            return Ok(pingInfo);
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = $"Gagal menghubungi host: {ex.Message}" });
        }
    }

    [HttpPost("compare")]
    [Authorize]
    public async Task<IActionResult> Compare([FromBody] SyncCompareRequest request)
    {
        if (!IsAdmin())
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(request.HostUrl))
        {
            return BadRequest(new { success = false, message = "URL Host tidak boleh kosong." });
        }

        try
        {
            var result = await _syncService.CompareWithHostAsync(request.HostUrl, request.ApiKey, request.AllowUntrustedSsl);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = $"Gagal membandingkan data dengan host: {ex.Message}" });
        }
    }

    [HttpPost("push")]
    [Authorize]
    [DisableRequestSizeLimit]
    public async Task<IActionResult> Push([FromBody] SyncPushRequest request)
    {
        if (!IsAdmin())
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(request.HostUrl))
        {
            return BadRequest(new { success = false, message = "URL Host tidak boleh kosong." });
        }

        var result = await _syncService.PushToHostAsync(request, _tenantService.UserId);
        return Ok(result);
    }

    [HttpGet("pull")]
    [AllowAnonymous]
    public async Task<IActionResult> PullDelta([FromQuery] DateTimeOffset? since = null)
    {
        if (!IsSyncAuthorized())
        {
            return Unauthorized(new { success = false, message = "Akses Ditolak: Diperlukan API Key sinkronisasi (X-Sync-ApiKey) yang valid atau otorisasi Administrator." });
        }

        var sqlContent = await _syncService.ExportSqlDumpAsync();
        return Ok(new
        {
            success = true,
            serverTimestamp = DateTimeOffset.UtcNow,
            deltaSql = sqlContent
        });
    }

    [HttpPost("pull")]
    [Authorize]
    public async Task<IActionResult> Pull([FromBody] SyncPullRequest request)
    {
        if (!IsAdmin())
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(request.HostUrl))
        {
            return BadRequest(new { success = false, message = "URL Host tidak boleh kosong." });
        }

        var result = await _syncService.PullFromHostAsync(request, _tenantService.UserId);
        return Ok(result);
    }

    [HttpPost("clear-data")]
    [Authorize]
    public async Task<IActionResult> ClearData()
    {
        if (!IsAdmin())
        {
            return Forbid();
        }

        var clearedCount = await _syncService.ClearTransactionalDataAsync();
        return Ok(new { success = true, message = $"Data operasional berhasil dikosongkan ({clearedCount} tabel dibersihkan)." });
    }

    [HttpPost("receive")]
    [AllowAnonymous]
    [DisableRequestSizeLimit]
    public async Task<IActionResult> ReceivePayload([FromBody] SyncPayload payload)
    {
        if (!IsSyncAuthorized())
        {
            return Unauthorized(new { success = false, message = "Akses Ditolak: Diperlukan API Key sinkronisasi (X-Sync-ApiKey) yang valid atau otorisasi Administrator." });
        }

        var result = await _syncService.ProcessReceivedPayloadAsync(payload, _tenantService.UserId ?? "sync-agent");
        return Ok(result);
    }

    [HttpPost("receive-file-chunk")]
    [AllowAnonymous]
    [DisableRequestSizeLimit]
    public async Task<IActionResult> ReceiveFileChunk(
        [FromQuery] string relPath,
        [FromQuery] int chunkIndex = 0,
        [FromQuery] int totalChunks = 1,
        [FromServices] IWebHostEnvironment? env = null)
    {
        if (!IsSyncAuthorized())
        {
            return Unauthorized(new { success = false, message = "Akses Ditolak: Diperlukan API Key sinkronisasi (X-Sync-ApiKey) yang valid atau otorisasi Administrator." });
        }

        if (string.IsNullOrWhiteSpace(relPath) || chunkIndex < 0 || totalChunks < 1 || chunkIndex >= totalChunks)
        {
            return BadRequest(new { success = false, message = "Parameter chunk berkas tidak valid." });
        }

        var contentRoot = env?.ContentRootPath ?? Directory.GetCurrentDirectory();
        var uploadsRoot = Path.GetFullPath(Path.Combine(contentRoot, "uploads"))
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

        var cleanRel = relPath.Replace('\\', '/').TrimStart('/');
        if (cleanRel.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase))
        {
            cleanRel = cleanRel["uploads/".Length..].TrimStart('/');
        }

        var destinationPath = Path.GetFullPath(Path.Combine(uploadsRoot, cleanRel));
        if (!destinationPath.StartsWith(uploadsRoot, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { success = false, message = "Path berkas tidak diizinkan." });
        }

        var dir = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var fileMode = chunkIndex == 0 ? FileMode.Create : FileMode.Append;
        await using (var fs = new FileStream(destinationPath, fileMode, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            await Request.Body.CopyToAsync(fs);
        }

        return Ok(new
        {
            success = true,
            relPath = cleanRel,
            chunkIndex,
            totalChunks,
            completed = chunkIndex == totalChunks - 1
        });
    }

    [HttpGet("export-package")]
    [HttpGet("package")]
    [AllowAnonymous]
    public async Task<IActionResult> ExportPackage([FromQuery] bool includeFiles = true)
    {
        if (!IsSyncAuthorized())
        {
            return Unauthorized(new { success = false, message = "Akses Ditolak: Diperlukan API Key sinkronisasi (X-Sync-ApiKey) yang valid atau otorisasi Administrator." });
        }

        var zipBytes = await _syncService.ExportPackageZipAsync(includeFiles);
        var fileName = $"trackerkerja_sync_package_{DateTime.UtcNow:yyyyMMdd_HHmmss}.zip";
        return File(zipBytes, "application/zip", fileName);
    }

    [HttpGet("export-sql")]
    [AllowAnonymous]
    public async Task<IActionResult> ExportSql()
    {
        if (!IsSyncAuthorized())
        {
            return Unauthorized(new { success = false, message = "Akses Ditolak: Diperlukan API Key sinkronisasi (X-Sync-ApiKey) yang valid atau otorisasi Administrator." });
        }

        var sqlContent = await _syncService.ExportSqlDumpAsync();
        var fileName = $"trackerkerja_sync_dump_{DateTime.UtcNow:yyyyMMdd_HHmmss}.sql";
        return File(System.Text.Encoding.UTF8.GetBytes(sqlContent), "application/sql", fileName);
    }

    /// <summary>
    /// Mempersiapkan export ZIP atau SQL. Jika ukuran hasil > 200 MB, otomatis dibagi menjadi part per 100 MB.
    /// </summary>
    [HttpPost("export-prepare")]
    [Authorize]
    public async Task<IActionResult> PrepareSplitExport(
        [FromQuery] string type = "zip",
        [FromQuery] bool includeFiles = true)
    {
        if (!IsAdmin())
        {
            return Forbid();
        }

        var normalizedType = (type ?? "zip").Trim().ToLowerInvariant();
        if (normalizedType != "zip" && normalizedType != "sql")
        {
            return BadRequest(new { success = false, message = "Tipe export hanya mendukung 'zip' atau 'sql'." });
        }

        byte[] bytes;
        string baseFileName;
        string contentType;

        if (normalizedType == "zip")
        {
            bytes = await _syncService.ExportPackageZipAsync(includeFiles);
            baseFileName = $"trackerkerja_sync_package_{DateTime.UtcNow:yyyyMMdd_HHmmss}.zip";
            contentType = "application/zip";
        }
        else
        {
            var sqlContent = await _syncService.ExportSqlDumpAsync();
            bytes = System.Text.Encoding.UTF8.GetBytes(sqlContent);
            baseFileName = $"trackerkerja_sync_dump_{DateTime.UtcNow:yyyyMMdd_HHmmss}.sql";
            contentType = "application/sql";
        }

        var plan = await SyncExportSplitStore.SaveAndPlanAsync(bytes, normalizedType, baseFileName, contentType);
        return Ok(plan);
    }

    /// <summary>
    /// Mengunduh salah satu part hasil export (atau file tunggal bila <= 200 MB).
    /// </summary>
    [HttpGet("export-part/{exportId}/{partNumber:int}")]
    [Authorize]
    public async Task<IActionResult> DownloadExportPart(string exportId, int partNumber)
    {
        if (!IsAdmin())
        {
            return Forbid();
        }

        var partData = await SyncExportSplitStore.ReadPartAsync(exportId, partNumber);
        if (partData == null)
        {
            return NotFound(new { success = false, message = "Bagian (part) export tidak ditemukan atau sudah kedaluwarsa. Silakan lakukan export ulang." });
        }

        return File(partData.Value.Bytes, partData.Value.ContentType, partData.Value.FileName);
    }

    [HttpPost("import-package")]
    [HttpPost("package/upload")]
    [Authorize]
    [DisableRequestSizeLimit]
    [RequestFormLimits(MultipartBodyLengthLimit = 524_288_000)]
    public async Task<IActionResult> ImportPackage(IFormFile file, [FromQuery] bool background = false)
    {
        if (!IsAdmin())
        {
            return Forbid();
        }

        if (file == null || file.Length == 0)
        {
            return BadRequest(new { success = false, message = "Berkas paket tidak ditemukan atau kosong." });
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext != ".zip" && ext != ".sql")
        {
            return BadRequest(new { success = false, message = "Hanya berkas berekstensi .zip atau .sql yang diizinkan." });
        }

        var triggeredByUserId = _tenantService.UserId;

        if (background && _scopeFactory != null)
        {
            using var bufferStream = new MemoryStream();
            await file.CopyToAsync(bufferStream);
            var fileBytes = bufferStream.ToArray();
            var job = SyncImportJobTracker.StartNewJob(file.FileName, file.Length);

            _ = Task.Run(async () =>
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var scopedSyncService = scope.ServiceProvider.GetRequiredService<ISyncService>();
                    SyncOperationResult result;
                    if (ext == ".sql")
                    {
                        var sqlContent = System.Text.Encoding.UTF8.GetString(fileBytes);
                        result = await scopedSyncService.ImportSqlScriptAsync(sqlContent, triggeredByUserId);
                    }
                    else
                    {
                        using var ms = new MemoryStream(fileBytes);
                        result = await scopedSyncService.ImportPackageZipAsync(ms, triggeredByUserId);
                    }
                    SyncImportJobTracker.CompleteJob(job.JobId, result);
                }
                catch (Exception ex)
                {
                    SyncImportJobTracker.FailJob(job.JobId, $"Gagal mengimpor paket: {ex.Message}");
                }
            });

            return Ok(new
            {
                success = true,
                isBackground = true,
                jobId = job.JobId,
                status = job.Status,
                progressPercent = job.ProgressPercent,
                currentPhase = job.CurrentPhase,
                message = job.Message
            });
        }

        var syncJob = SyncImportJobTracker.StartNewJob(file.FileName, file.Length);
        if (ext == ".sql")
        {
            using var reader = new StreamReader(file.OpenReadStream(), System.Text.Encoding.UTF8);
            var sqlContent = await reader.ReadToEndAsync();
            var result = await _syncService.ImportSqlScriptAsync(sqlContent, triggeredByUserId);
            SyncImportJobTracker.CompleteJob(syncJob.JobId, result);
            if (!result.Success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }
        else
        {
            using var stream = file.OpenReadStream();
            var result = await _syncService.ImportPackageZipAsync(stream, triggeredByUserId);
            SyncImportJobTracker.CompleteJob(syncJob.JobId, result);
            if (!result.Success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }
    }

    [HttpGet("import-status")]
    [Authorize]
    public IActionResult GetImportStatus([FromQuery] string? jobId = null)
    {
        if (!IsAdmin())
        {
            return Forbid();
        }
        var status = SyncImportJobTracker.GetStatus(jobId);
        return Ok(new { success = true, data = status });
    }

    [HttpPost("import-status/dismiss")]
    [Authorize]
    public IActionResult DismissImportStatus([FromQuery] string? jobId = null)
    {
        if (!IsAdmin())
        {
            return Forbid();
        }
        SyncImportJobTracker.ClearCompletedStatus(jobId);
        return Ok(new { success = true });
    }

    [HttpGet("checkpoints")]
    [Authorize]
    public IActionResult GetCheckpoints([FromQuery] string? direction = null, [FromQuery] string? target = null)
    {
        if (!IsAdmin())
        {
            return Forbid();
        }
        var checkpoints = _syncService.GetActiveSyncCheckpoints(direction, target);
        return Ok(new { success = true, data = checkpoints });
    }

    [HttpDelete("checkpoints")]
    [Authorize]
    public IActionResult DeleteCheckpoint([FromQuery] string direction = "push", [FromQuery] string target = "")
    {
        if (!IsAdmin())
        {
            return Forbid();
        }
        if (string.IsNullOrWhiteSpace(target))
        {
            return BadRequest(new { success = false, message = "Parameter 'target' wajib diisi." });
        }
        var removed = _syncService.ClearSyncCheckpoint(direction, target);
        return Ok(new
        {
            success = true,
            removed,
            message = removed
                ? "Checkpoint sinkronisasi berhasil direset. Sinkronisasi berikutnya akan dimulai dari awal."
                : "Tidak ada checkpoint aktif untuk target tersebut."
        });
    }

    [HttpGet("history")]
    [HttpGet("summary")]
    [Authorize]
    public async Task<IActionResult> GetHistory([FromQuery] int limit = 30)
    {
        if (!IsAdmin())
        {
            return Forbid();
        }

        var history = await _syncService.GetSyncHistoryAsync(limit);
        return Ok(history);
    }

    private bool IsAdmin()
    {
        return _tenantService.IsAdmin || (User.Identity?.IsAuthenticated == true && (User.IsInRole("Administrator") || User.IsInRole("SuperAdmin") || User.IsInRole("Admin")));
    }

    private bool IsSyncAuthorized()
    {
        if (IsAdmin())
        {
            return true;
        }

        var syncKeyHeader = Request.Headers["X-Sync-ApiKey"].FirstOrDefault()
            ?? Request.Headers["X-Sync-Key"].FirstOrDefault()
            ?? Request.Headers["X-Api-Key"].FirstOrDefault()
            ?? Request.Headers["ApiKey"].FirstOrDefault()
            ?? Request.Headers["ApiSecretKey"].FirstOrDefault()
            ?? Request.Query["apiKey"].FirstOrDefault()
            ?? Request.Query["key"].FirstOrDefault()
            ?? Request.Query["syncKey"].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(syncKeyHeader))
        {
            var authHeader = Request.Headers["Authorization"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                syncKeyHeader = authHeader.Substring("Bearer ".Length).Trim();
            }
        }

        if (string.IsNullOrWhiteSpace(syncKeyHeader))
        {
            return false;
        }

        var incomingKey = syncKeyHeader.Trim();

        // Kunci lama pernah ter-commit ke repository, jadi selalu ditolak walaupun masih tersimpan di konfigurasi/DB
        if (LeakedSyncKeys.Contains(incomingKey))
        {
            return false;
        }

        var validKeys = new HashSet<string>(StringComparer.Ordinal);

        var configuredKey = _configuration["SyncSettings:ApiKey"] 
            ?? _configuration["Sync_ApiKey"];
        if (!string.IsNullOrWhiteSpace(configuredKey))
        {
            validKeys.Add(configuredKey.Trim());
        }

        var altKeys = _configuration.GetSection("SyncSettings:AlternativeApiKeys").Get<string[]>();
        if (altKeys != null)
        {
            foreach (var alt in altKeys)
            {
                if (!string.IsNullOrWhiteSpace(alt)) validKeys.Add(alt.Trim());
            }
        }

        if (_context != null)
        {
            try
            {
                var dbKeys = _context.SystemSettings
                    .Where(s => s.Key == "Sync_ApiKey" || s.Key == "HostSync_ApiKey" || s.Key == "Sync_HostSecret" || s.Key == "SyncApiKey" || s.Key == "SyncSettings:ApiKey")
                    .Select(s => s.Value)
                    .ToList();

                foreach (var dbKey in dbKeys)
                {
                    if (!string.IsNullOrWhiteSpace(dbKey)) validKeys.Add(dbKey.Trim());
                }
            }
            catch
            {
                // In case database table is not yet migrated
            }
        }

        return validKeys.Contains(incomingKey);
    }
}

public record PingHostRequest(string HostUrl, string ApiKey, bool AllowUntrustedSsl = false);
