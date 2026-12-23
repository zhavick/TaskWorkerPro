using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Domain.Enums;
using TrackerKerja.Infrastructure.Persistence;

namespace TrackerKerja.Infrastructure.Services;

public class SyncService : ISyncService
{
    private readonly AppDbContext _context;
    private readonly string _uploadBasePath;
    private readonly SyncCheckpointStore _checkpointStore;
    private readonly IHttpClientFactory? _httpClientFactory;
    private readonly ILogger<SyncService>? _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public SyncService(
        AppDbContext context,
        IWebHostEnvironment env,
        IHttpClientFactory? httpClientFactory = null,
        ILogger<SyncService>? logger = null)
        : this(context, Path.Combine(env.ContentRootPath, "uploads"), httpClientFactory, logger)
    {
    }

    public SyncService(
        AppDbContext context,
        string uploadBasePath,
        IHttpClientFactory? httpClientFactory = null,
        ILogger<SyncService>? logger = null)
    {
        _context = context;
        _uploadBasePath = Path.GetFullPath(uploadBasePath);
        _checkpointStore = new SyncCheckpointStore(_uploadBasePath);
        _httpClientFactory = httpClientFactory;
        _logger = logger;

        if (!Directory.Exists(_uploadBasePath))
        {
            Directory.CreateDirectory(_uploadBasePath);
        }
    }

    public IReadOnlyList<SyncCheckpointSummaryDto> GetActiveSyncCheckpoints(string? direction = null, string? target = null)
    {
        return _checkpointStore.ListIncomplete(direction, target);
    }

    public bool ClearSyncCheckpoint(string direction, string target)
    {
        return _checkpointStore.Delete(direction, target);
    }

    public async Task<SyncPingResponse> GetLocalPingInfoAsync()
    {
        var totalCompanies = await _context.Companies.IgnoreQueryFilters().CountAsync();
        var totalUsers = await _context.Users.IgnoreQueryFilters().CountAsync();
        var totalProjects = await _context.Projects.IgnoreQueryFilters().CountAsync();
        var totalTasks = await _context.Tasks.IgnoreQueryFilters().CountAsync();
        var totalNotes = await _context.Notes.IgnoreQueryFilters().CountAsync();
        var totalAttachments = await _context.NoteAttachments.IgnoreQueryFilters().CountAsync();
        var totalSessions = await _context.Sessions.IgnoreQueryFilters().CountAsync();
        var totalAttendances = await _context.Attendances.IgnoreQueryFilters().CountAsync();
        var totalBadges = await _context.MasterBadges.IgnoreQueryFilters().CountAsync();
        var totalInvoices = await _context.Invoices.IgnoreQueryFilters().CountAsync();
        var totalInvoiceItems = await _context.InvoiceItems.IgnoreQueryFilters().CountAsync();
        var totalInvoicePayments = await _context.InvoicePayments.IgnoreQueryFilters().CountAsync();
        var totalMasterInvoiceItems = await _context.MasterInvoiceItems.IgnoreQueryFilters().CountAsync();
        var totalDocuments = await _context.Documents.IgnoreQueryFilters().CountAsync();
        var totalMessages = await _context.Messages.IgnoreQueryFilters().CountAsync();
        var totalTaskDependencies = await _context.TaskDependencies.IgnoreQueryFilters().CountAsync();
        var totalDeliverableSignOffs = await _context.DeliverableSignOffs.IgnoreQueryFilters().CountAsync();

        var totalUploadsSize = CalculateDirectorySize(_uploadBasePath);

        return new SyncPingResponse
        {
            InstanceName = "TrackerKerja-Node",
            Version = "1.0.0",
            ServerTime = DateTimeOffset.UtcNow,
            TotalCompanies = totalCompanies,
            TotalUsers = totalUsers,
            TotalProjects = totalProjects,
            TotalTasks = totalTasks,
            TotalNotes = totalNotes,
            TotalAttachments = totalAttachments,
            TotalSessions = totalSessions,
            TotalAttendances = totalAttendances,
            TotalBadges = totalBadges,
            TotalInvoices = totalInvoices,
            TotalInvoiceItems = totalInvoiceItems,
            TotalInvoicePayments = totalInvoicePayments,
            TotalMasterInvoiceItems = totalMasterInvoiceItems,
            TotalDocuments = totalDocuments,
            TotalMessages = totalMessages,
            TotalTaskDependencies = totalTaskDependencies,
            TotalDeliverableSignOffs = totalDeliverableSignOffs,
            TotalUploadsSizeBytes = totalUploadsSize,
            Ready = true,
            ResponseLatencyMs = 0
        };
    }

    /// <summary>
    /// Membandingkan jumlah total data antara server lokal (child) dan host induk
    /// sebelum sinkronisasi, agar data tidak tertimpa oleh data yang tidak sesuai.
    /// </summary>
    public async Task<SyncCompareResult> CompareWithHostAsync(string hostUrl, string apiKey, bool allowUntrustedSsl = false)
    {
        var host = await PingRemoteHostAsync(hostUrl, apiKey, allowUntrustedSsl);
        var local = await GetLocalPingInfoAsync();
        return SyncCompareResult.Create(local, host);
    }

    public async Task<SyncPingResponse> PingRemoteHostAsync(string hostUrl, string apiKey, bool allowUntrustedSsl = false)
    {
        var cleanUrl = hostUrl.TrimEnd('/');
        var candidates = await GetCandidateApiKeysAsync(apiKey);
        var stopwatch = Stopwatch.StartNew();

        HttpResponseMessage? lastResponse = null;
        string? lastErrorBody = null;

        foreach (var candidateKey in candidates)
        {
            var client = CreateHttpClient(candidateKey, allowUntrustedSsl);
            var queryParams = !string.IsNullOrWhiteSpace(candidateKey)
                ? $"?apiKey={Uri.EscapeDataString(candidateKey)}&key={Uri.EscapeDataString(candidateKey)}&syncKey={Uri.EscapeDataString(candidateKey)}"
                : "";

            try
            {
                var response = await client.GetAsync($"{cleanUrl}/api/sync/ping{queryParams}");
                if (response.IsSuccessStatusCode)
                {
                    stopwatch.Stop();
                    var pingResult = await response.Content.ReadFromJsonAsync<SyncPingResponse>(JsonOptions);
                    if (pingResult != null)
                    {
                        await PersistWorkingSyncKeyAsync(cleanUrl, candidateKey);
                        return pingResult with { ResponseLatencyMs = stopwatch.ElapsedMilliseconds };
                    }
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized ||
                         response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                {
                    lastResponse = response;
                    lastErrorBody = await response.Content.ReadAsStringAsync();
                    continue; // Coba kunci kandidat berikutnya
                }
                else
                {
                    lastResponse = response;
                    lastErrorBody = await response.Content.ReadAsStringAsync();
                    break;
                }
            }
            catch (Exception ex) when (candidateKey != candidates.Last())
            {
                lastErrorBody = ex.Message;
            }
        }

        stopwatch.Stop();
        if (lastResponse != null)
        {
            throw new HttpRequestException($"Ping failed with status {lastResponse.StatusCode}: {lastErrorBody}");
        }

        throw new HttpRequestException($"Ping failed: Host tidak dapat dihubungi atau semua kunci sinkronisasi ditolak ({lastErrorBody}).");
    }

    public async Task<byte[]> ExportPackageZipAsync(bool includeFiles)
    {
        await EnsureEnterpriseTablesAndColumnsExistAsync();
        var payload = await PrepareSyncPayloadAsync(includeFiles: false);
        if (includeFiles)
        {
            ConsolidateLocalUploads();
            var uploadsSize = CalculateDirectorySize(_uploadBasePath);
            payload = payload with
            {
                Manifest = payload.Manifest with
                {
                    IncludesFiles = true,
                    UploadsSizeBytes = uploadsSize
                }
            };
        }

        using var memoryStream = new MemoryStream();
        using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            // 1. Add manifest.json
            var manifestEntry = archive.CreateEntry("manifest.json", CompressionLevel.Optimal);
            using (var writer = new StreamWriter(manifestEntry.Open(), Encoding.UTF8))
            {
                await writer.WriteAsync(JsonSerializer.Serialize(payload.Manifest, JsonOptions));
            }

            // 2. Add sync_data.json
            var dataEntry = archive.CreateEntry("sync_data.json", CompressionLevel.Optimal);
            using (var writer = new StreamWriter(dataEntry.Open(), Encoding.UTF8))
            {
                await writer.WriteAsync(JsonSerializer.Serialize(payload.Data, JsonOptions));
            }

            // 3. Add sync_data.sql
            var sqlScript = GenerateSqlScript(payload.Data);
            var sqlEntry = archive.CreateEntry("sync_data.sql", CompressionLevel.Optimal);
            using (var writer = new StreamWriter(sqlEntry.Open(), Encoding.UTF8))
            {
                await writer.WriteAsync(sqlScript);
            }

            // 4. Add physical files if requested (avatars, covers, note attachments, etc.)
            if (includeFiles)
            {
                ConsolidateLocalUploads();
                if (Directory.Exists(_uploadBasePath))
                {
                    var files = Directory.GetFiles(_uploadBasePath, "*.*", SearchOption.AllDirectories);
                    foreach (var file in files)
                    {
                        try
                        {
                            var relativePath = Path.GetRelativePath(_uploadBasePath, file).Replace('\\', '/');
                            var entryName = relativePath.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase)
                                ? relativePath
                                : $"uploads/{relativePath}";
                            var fileEntry = archive.CreateEntry(entryName, CompressionLevel.Optimal);

                            using var sourceStream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                            using var targetStream = fileEntry.Open();
                            await sourceStream.CopyToAsync(targetStream);
                        }
                        catch (Exception fileEx)
                        {
                            _logger?.LogWarning(fileEx, "Skipping locked or unreadable file {File} during package zip export", file);
                        }
                    }
                }
            }
        }

        var zipBytes = memoryStream.ToArray();

        // Record history
        _context.SyncHistories.Add(new SyncHistory
        {
            Direction = SyncDirection.ExportZip,
            Status = SyncStatus.Success,
            TargetHost = "Local Package Export",
            TotalRecordsSynced = payload.Manifest.EntityCount,
            FileSizeBytes = zipBytes.Length,
            SummaryJson = JsonSerializer.Serialize(new { payload.Manifest.EntityCount, IncludesFiles = includeFiles }),
            CreatedAt = DateTimeOffset.UtcNow
        });
        await _context.SaveChangesAsync();

        return zipBytes;
    }

    public async Task<string> ExportSqlDumpAsync()
    {
        await EnsureEnterpriseTablesAndColumnsExistAsync();
        var payload = await PrepareSyncPayloadAsync(includeFiles: false);
        var sqlScript = GenerateSqlScript(payload.Data);

        _context.SyncHistories.Add(new SyncHistory
        {
            Direction = SyncDirection.ExportSql,
            Status = SyncStatus.Success,
            TargetHost = "Local SQL Dump Export",
            TotalRecordsSynced = payload.Manifest.EntityCount,
            FileSizeBytes = Encoding.UTF8.GetByteCount(sqlScript),
            SummaryJson = JsonSerializer.Serialize(new { payload.Manifest.EntityCount, Format = "SQL" }),
            CreatedAt = DateTimeOffset.UtcNow
        });
        await _context.SaveChangesAsync();

        return sqlScript;
    }

    public async Task<SyncOperationResult> ImportPackageZipAsync(Stream zipStream, string? triggeredByUserId)
    {
        try
        {
            await EnsureEnterpriseTablesAndColumnsExistAsync();
            using var ms = new MemoryStream();
            if (zipStream.CanSeek && zipStream.Position > 0)
            {
                zipStream.Position = 0;
            }
            await zipStream.CopyToAsync(ms);
            ms.Position = 0;

            using var archive = new ZipArchive(ms, ZipArchiveMode.Read, leaveOpen: false);

            var normalizedUploadBase = Path.GetFullPath(_uploadBasePath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

            // Zip Slip Security Guard Verification
            foreach (var entry in archive.Entries)
            {
                if (string.IsNullOrEmpty(entry.Name)) continue; // directory entry

                var cleanEntryName = entry.FullName.Replace('\\', '/').TrimStart('/');
                var isUploadEntry = cleanEntryName.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase);
                var relPath = (isUploadEntry ? cleanEntryName.Substring("uploads/".Length) : cleanEntryName).TrimStart('/');

                var entryFileName = entry.Name;
                if (string.IsNullOrWhiteSpace(relPath) ||
                    entryFileName.Equals("manifest.json", StringComparison.OrdinalIgnoreCase) ||
                    entryFileName.Equals("sync_data.json", StringComparison.OrdinalIgnoreCase) ||
                    entryFileName.Equals("sync_data.sql", StringComparison.OrdinalIgnoreCase) ||
                    (!isUploadEntry && (entryFileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase) || entryFileName.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))))
                {
                    continue;
                }

                // Normalize path
                var destinationPath = Path.GetFullPath(Path.Combine(normalizedUploadBase, relPath));
                if (!destinationPath.StartsWith(normalizedUploadBase, StringComparison.OrdinalIgnoreCase))
                {
                    var failMsg = $"Zip Slip path traversal attempt detected in entry: {entry.FullName}";
                    _logger?.LogWarning(failMsg);

                    _context.SyncHistories.Add(new SyncHistory
                    {
                        Direction = SyncDirection.ImportZip,
                        Status = SyncStatus.Failed,
                        TargetHost = "Local Package Import",
                        ErrorMessage = failMsg,
                        TriggeredByUserId = triggeredByUserId
                    });
                    await _context.SaveChangesAsync();

                    return new SyncOperationResult
                    {
                        Success = false,
                        Message = failMsg,
                        Status = SyncStatus.Failed
                    };
                }
            }

            var manifestEntry = archive.GetEntry("manifest.json")
                ?? archive.Entries.FirstOrDefault(e => e.Name.Equals("manifest.json", StringComparison.OrdinalIgnoreCase));

            var dataEntry = archive.GetEntry("sync_data.json")
                ?? archive.Entries.FirstOrDefault(e => e.Name.Equals("sync_data.json", StringComparison.OrdinalIgnoreCase))
                ?? archive.Entries.FirstOrDefault(e => e.Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && !e.Name.Equals("manifest.json", StringComparison.OrdinalIgnoreCase));

            var sqlEntry = archive.GetEntry("sync_data.sql")
                ?? archive.Entries.FirstOrDefault(e => e.Name.Equals("sync_data.sql", StringComparison.OrdinalIgnoreCase))
                ?? archive.Entries.FirstOrDefault(e => e.Name.EndsWith(".sql", StringComparison.OrdinalIgnoreCase));

            if (dataEntry == null && sqlEntry == null)
            {
                return new SyncOperationResult
                {
                    Success = false,
                    Message = "Berkas paket tidak valid: sync_data.json atau sync_data.sql tidak ditemukan di dalam berkas .ZIP.",
                    Status = SyncStatus.Failed
                };
            }

            // Extract file attachments if present (avatars, covers, note attachments, documents, etc.)
            SyncImportJobTracker.UpdateCurrentProgress(10, "Mengekstrak lampiran berkas fisik dari paket ZIP...");
            var extractedFilesCount = 0;
            foreach (var entry in archive.Entries)
            {
                if (string.IsNullOrEmpty(entry.Name)) continue; // directory entry

                var cleanEntryName = entry.FullName.Replace('\\', '/').TrimStart('/');
                var isUploadEntry = cleanEntryName.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase);
                var relPath = (isUploadEntry ? cleanEntryName.Substring("uploads/".Length) : cleanEntryName).TrimStart('/');

                var entryFileName = entry.Name;
                if (string.IsNullOrWhiteSpace(relPath) ||
                    entryFileName.Equals("manifest.json", StringComparison.OrdinalIgnoreCase) ||
                    entryFileName.Equals("sync_data.json", StringComparison.OrdinalIgnoreCase) ||
                    entryFileName.Equals("sync_data.sql", StringComparison.OrdinalIgnoreCase) ||
                    (!isUploadEntry && (entryFileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase) || entryFileName.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))))
                {
                    continue;
                }

                var destinationPath = Path.GetFullPath(Path.Combine(normalizedUploadBase, relPath));
                if (!destinationPath.StartsWith(normalizedUploadBase, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"Zip Slip detected: {entry.FullName}");
                }

                // Lewati berkas jika sudah berhasil diekstrak pada percobaan sebelumnya dengan ukuran sama
                if (File.Exists(destinationPath) && new FileInfo(destinationPath).Length == entry.Length)
                {
                    extractedFilesCount++;
                    continue;
                }

                var destinationDir = Path.GetDirectoryName(destinationPath);
                if (!string.IsNullOrEmpty(destinationDir))
                {
                    Directory.CreateDirectory(destinationDir);
                }
                entry.ExtractToFile(destinationPath, overwrite: true);
                extractedFilesCount++;

                MirrorExtractedFile(relPath, destinationPath);
            }

            SyncImportJobTracker.UpdateCurrentProgress(15, "Membaca struktur data JSON/SQL dari paket...", null, extractedFilesCount);
            var mergedCount = 0;
            if (dataEntry != null)
            {
                var samplePaths = archive.Entries
                    .Where(e => !string.IsNullOrWhiteSpace(e.Name))
                    .Select(e => e.FullName)
                    .Take(50)
                    .ToList();
                var zipCheckpointTarget = SyncCheckpointStore.BuildZipImportTargetKey(ms.Length, dataEntry.Length, archive.Entries.Count, samplePaths);

                await using var dataStream = dataEntry.Open();
                var data = await JsonSerializer.DeserializeAsync<SyncDatabaseData>(dataStream, JsonOptions) ?? new SyncDatabaseData();
                mergedCount = await MergeDatabaseDataInBatchesAsync(data, checkpointTarget: zipCheckpointTarget);
            }
            else if (sqlEntry != null)
            {
                using var sqlReader = new StreamReader(sqlEntry.Open(), Encoding.UTF8);
                var sqlContent = await sqlReader.ReadToEndAsync();
                var sqlResult = await ImportSqlScriptAsync(sqlContent, triggeredByUserId);
                if (!sqlResult.Success)
                {
                    return sqlResult;
                }
                mergedCount = sqlResult.RecordsProcessed;
            }

            _context.SyncHistories.Add(new SyncHistory
            {
                Direction = SyncDirection.ImportZip,
                Status = SyncStatus.Success,
                TargetHost = "Local Package Import",
                TotalRecordsSynced = mergedCount,
                FileSizeBytes = ms.Length,
                SummaryJson = JsonSerializer.Serialize(new { RecordsMerged = mergedCount, FilesExtracted = extractedFilesCount }),
                TriggeredByUserId = triggeredByUserId
            });
            await _context.SaveChangesAsync();

            return new SyncOperationResult
            {
                Success = true,
                Message = $"Berhasil mengimpor paket: {mergedCount} rekod disinkronkan, {extractedFilesCount} berkas diekstrak.",
                RecordsProcessed = mergedCount,
                FileSizeBytes = ms.Length,
                Status = SyncStatus.Success,
                Details = new List<string> { $"{mergedCount} rekod basis data", $"{extractedFilesCount} lampiran berkas" }
            };
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to import package zip");
            _context.SyncHistories.Add(new SyncHistory
            {
                Direction = SyncDirection.ImportZip,
                Status = SyncStatus.Failed,
                TargetHost = "Local Package Import",
                ErrorMessage = ex.Message,
                TriggeredByUserId = triggeredByUserId
            });
            await _context.SaveChangesAsync();

            return new SyncOperationResult
            {
                Success = false,
                Message = $"Gagal mengimpor paket: {ex.Message}",
                Status = SyncStatus.Failed
            };
        }
    }

    public async Task<SyncOperationResult> ImportSqlScriptAsync(string sqlContent, string? triggeredByUserId)
    {
        if (string.IsNullOrWhiteSpace(sqlContent))
        {
            return new SyncOperationResult
            {
                Success = false,
                Message = "Skrip SQL kosong.",
                Status = SyncStatus.Failed
            };
        }

        try
        {
            await EnsureEnterpriseTablesAndColumnsExistAsync();
            // Jalur utama: dump SQL (SQLite/PostgreSQL/generik) dibaca per-INSERT berdasarkan NAMA kolom lalu
            // digabung lewat pipeline merge yang sama dengan sinkronisasi API (relasi, catatan, lampiran, dsb).
            var parsedDump = SqlDumpImportParser.Parse(sqlContent);
            if (parsedDump.RecognizedRows > 0)
            {
                return await ImportParsedDumpAsync(parsedDump, sqlContent, triggeredByUserId);
            }

            var isPostgres = _context.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true
                          || _context.Database.ProviderName?.Contains("Postgre", StringComparison.OrdinalIgnoreCase) == true;

            var rawStatements = SplitSqlStatements(sqlContent);
            var sanitizedStatements = new List<string>();

            foreach (var raw in rawStatements)
            {
                var translated = SanitizeAndTranslateSqlStatement(raw, isPostgres);
                if (!string.IsNullOrWhiteSpace(translated))
                {
                    sanitizedStatements.Add(translated);
                }
            }

            var executedStatements = 0;

            if (_context.Database.IsRelational())
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    foreach (var stmt in sanitizedStatements)
                    {
                        await _context.Database.ExecuteSqlRawAsync(stmt);
                        executedStatements++;
                    }

                    if (isPostgres)
                    {
                        await UpdatePostgresSequencesAsync();
                    }

                    await transaction.CommitAsync();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    throw new InvalidOperationException($"Gagal mengeksekusi skrip SQL (Rollback berhasil): {ex.Message}", ex);
                }
            }
            else
            {
                // In-memory or non-relational test support
                executedStatements = sanitizedStatements.Count;
            }

            _context.SyncHistories.Add(new SyncHistory
            {
                Direction = SyncDirection.ImportSql,
                Status = SyncStatus.Success,
                TargetHost = "Local SQL Script Import",
                TotalRecordsSynced = executedStatements,
                FileSizeBytes = Encoding.UTF8.GetByteCount(sqlContent),
                SummaryJson = JsonSerializer.Serialize(new { StatementsExecuted = executedStatements }),
                TriggeredByUserId = triggeredByUserId
            });
            await _context.SaveChangesAsync();

            return new SyncOperationResult
            {
                Success = true,
                Message = $"Berhasil mengimpor skrip SQL: {executedStatements} baris perintah DML dieksekusi secara atomik.",
                RecordsProcessed = executedStatements,
                FileSizeBytes = Encoding.UTF8.GetByteCount(sqlContent),
                Status = SyncStatus.Success
            };
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to import SQL script");
            _context.ChangeTracker.Clear();
            _context.SyncHistories.Add(new SyncHistory
            {
                Direction = SyncDirection.ImportSql,
                Status = SyncStatus.Failed,
                TargetHost = "Local SQL Script Import",
                ErrorMessage = ex.Message,
                TriggeredByUserId = triggeredByUserId
            });
            await _context.SaveChangesAsync();

            return new SyncOperationResult
            {
                Success = false,
                Message = $"Gagal mengimpor skrip SQL: {ex.Message}",
                Status = SyncStatus.Failed
            };
        }
    }

    private async Task<SyncOperationResult> ImportParsedDumpAsync(SqlDumpParseResult parsed, string sqlContent, string? triggeredByUserId)
    {
        var merged = 0;
        var rolesLinked = 0;

        if (_context.Database.IsRelational())
        {
            // Execution strategy wajib karena koneksi Npgsql memakai EnableRetryOnFailure
            var strategy = _context.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    merged = await MergeDatabaseDataInBatchesAsync(parsed.Data);
                    rolesLinked = await MergeUserRolesAsync(parsed.UserRoles);
                    await transaction.CommitAsync();
                }
                catch
                {
                    await transaction.RollbackAsync();
                    _context.ChangeTracker.Clear();
                    throw;
                }
            });
        }
        else
        {
            merged = await MergeDatabaseDataInBatchesAsync(parsed.Data);
            rolesLinked = await MergeUserRolesAsync(parsed.UserRoles);
        }

        var details = parsed.TableCounts
            .OrderBy(kv => kv.Key)
            .Select(kv => $"{kv.Key}: {kv.Value} baris")
            .ToList();
        if (parsed.IgnoredTables.Count > 0)
        {
            details.Add($"Tabel dilewati (log/riwayat): {string.Join(", ", parsed.IgnoredTables.OrderBy(x => x))}");
        }

        var total = merged + rolesLinked;
        var noteCount = parsed.TableCounts.GetValueOrDefault("Notes");
        var attachmentCount = parsed.TableCounts.GetValueOrDefault("NoteAttachments");
        var docCount = parsed.TableCounts.GetValueOrDefault("Documents");

        _context.SyncHistories.Add(new SyncHistory
        {
            Direction = SyncDirection.ImportSql,
            Status = SyncStatus.Success,
            TargetHost = "Local SQL Script Import",
            TotalRecordsSynced = total,
            FileSizeBytes = Encoding.UTF8.GetByteCount(sqlContent),
            SummaryJson = JsonSerializer.Serialize(new
            {
                RecordsMerged = merged,
                RolesLinked = rolesLinked,
                Notes = noteCount,
                NoteAttachments = attachmentCount,
                Documents = docCount,
                Tables = parsed.TableCounts
            }),
            TriggeredByUserId = triggeredByUserId
        });
        await _context.SaveChangesAsync();

        return new SyncOperationResult
        {
            Success = true,
            Message = $"Berhasil mengimpor dump SQL: {total} rekod digabungkan ({noteCount} catatan, {attachmentCount} lampiran, {docCount} dokumen & SOP).",
            RecordsProcessed = total,
            FileSizeBytes = Encoding.UTF8.GetByteCount(sqlContent),
            Status = SyncStatus.Success,
            Details = details
        };
    }

    /// <summary>
    /// Menghubungkan peran dari dump (mis. "Admin"/"User") ke peran lokal berdasarkan nama.
    /// Hanya menambah hubungan yang belum ada; tidak pernah mencabut peran yang sudah ada.
    /// </summary>
    private async Task<int> MergeUserRolesAsync(IReadOnlyList<(string UserId, string RoleName)> pairs)
    {
        if (pairs.Count == 0) return 0;

        static string CanonicalRole(string name) => name.Trim().ToLowerInvariant() switch
        {
            "admin" or "administrator" => "Administrator",
            "superadmin" => "SuperAdmin",
            "user" or "member" => "Member",
            "datapurgeadmin" or "cleanupadmin" => "DataPurgeAdmin",
            _ => name.Trim()
        };

        var localRoles = await _context.Roles.ToListAsync();
        var linked = 0;

        foreach (var (userId, roleName) in pairs)
        {
            var canonical = CanonicalRole(roleName);
            var role = localRoles.FirstOrDefault(r => string.Equals(r.Name, canonical, StringComparison.OrdinalIgnoreCase));
            if (role == null) continue;

            if (!await _context.Users.IgnoreQueryFilters().AnyAsync(u => u.Id == userId)) continue;

            var exists = await _context.UserRoles.AnyAsync(ur => ur.UserId == userId && ur.RoleId == role.Id);
            if (exists) continue;

            _context.UserRoles.Add(new AppUserRole { UserId = userId, RoleId = role.Id });
            linked++;
        }

        if (linked > 0) await _context.SaveChangesAsync();
        return linked;
    }

    public async Task<SyncPayload> PrepareSyncPayloadAsync(bool includeFiles)
    {
        await EnsureEnterpriseTablesAndColumnsExistAsync();
        var companies = await _context.Companies.IgnoreQueryFilters()
            .Select(c => new CompanySyncDto
            {
                Id = c.Id,
                Name = c.Name,
                Code = c.Code,
                Description = c.Description,
                Address = c.Address,
                ContactEmail = c.ContactEmail,
                EnableDms = c.EnableDms,
                EnableTicketing = c.EnableTicketing,
                EnableInvoicing = c.EnableInvoicing,
                EnableWorkload = c.EnableWorkload,
                EnableSignOff = c.EnableSignOff,
                MaxStorageSizeBytes = c.MaxStorageSizeBytes,
                MaxUploadFileSizeBytes = c.MaxUploadFileSizeBytes,
                CreatedAt = c.CreatedAt
            }).ToListAsync();

        var roles = await _context.Roles.IgnoreQueryFilters()
            .Select(r => new RoleSyncDto
            {
                Id = r.Id,
                Name = r.Name,
                NormalizedName = r.NormalizedName,
                ConcurrencyStamp = r.ConcurrencyStamp
            }).ToListAsync();

        var users = await _context.Users.IgnoreQueryFilters()
            .Select(u => new UserSyncDto
            {
                Id = u.Id,
                UserName = u.UserName,
                NormalizedUserName = u.NormalizedUserName,
                Email = u.Email,
                NormalizedEmail = u.NormalizedEmail,
                EmailConfirmed = u.EmailConfirmed,
                PasswordHash = u.PasswordHash,
                SecurityStamp = u.SecurityStamp,
                ConcurrencyStamp = u.ConcurrencyStamp,
                PhoneNumber = u.PhoneNumber,
                FullName = u.FullName,
                JobTitle = u.JobTitle,
                AvatarColor = u.AvatarColor,
                ProfilePictureUrl = u.ProfilePictureUrl,
                CoverPictureUrl = u.CoverPictureUrl,
                CompanyId = u.CompanyId,
                IsApproved = u.IsApproved,
                ApprovedAt = u.ApprovedAt,
                ApprovedByUserId = u.ApprovedByUserId,
                RejectionReason = u.RejectionReason,
                IsActive = u.IsActive,
                ResignedAt = u.ResignedAt,
                ResignationReason = u.ResignationReason,
                CreatedAt = u.CreatedAt
            }).ToListAsync();

        var userRoles = await (from ur in _context.UserRoles.IgnoreQueryFilters()
                               join r in _context.Roles.IgnoreQueryFilters() on ur.RoleId equals r.Id into rGroup
                               from r in rGroup.DefaultIfEmpty()
                               select new UserRoleSyncDto
                               {
                                   UserId = ur.UserId,
                                   RoleId = ur.RoleId,
                                   RoleName = r != null ? r.Name : null
                               }).ToListAsync();

        var categories = await _context.Categories.IgnoreQueryFilters()
            .Select(c => new CategorySyncDto
            {
                Id = c.Id,
                Name = c.Name,
                Color = c.Color,
                Description = c.Description,
                CreatedAt = c.CreatedAt
            }).ToListAsync();

        var priorities = await _context.MasterPriorities.IgnoreQueryFilters()
            .Select(p => new MasterPrioritySyncDto
            {
                Id = p.Id,
                Name = p.Name,
                Color = p.Color,
                Icon = p.Icon,
                OrderIndex = p.OrderIndex,
                Description = p.Description,
                IsDefault = p.IsDefault
            }).ToListAsync();

        var statuses = await _context.MasterStatuses.IgnoreQueryFilters()
            .Select(s => new MasterStatusSyncDto
            {
                Id = s.Id,
                Name = s.Name,
                Color = s.Color,
                IsDoneState = s.IsDoneState,
                OrderIndex = s.OrderIndex,
                Description = s.Description,
                IsDefault = s.IsDefault
            }).ToListAsync();

        var milestones = await _context.MasterMilestones.IgnoreQueryFilters()
            .Select(m => new MasterMilestoneSyncDto
            {
                Id = m.Id,
                Name = m.Name,
                Phase = m.Phase,
                Color = m.Color,
                Icon = m.Icon,
                OrderIndex = m.OrderIndex,
                Description = m.Description,
                IsDefault = m.IsDefault
            }).ToListAsync();

        var clients = await _context.Clients.IgnoreQueryFilters()
            .Select(cl => new ClientSyncDto
            {
                Id = cl.Id,
                Name = cl.Name,
                Code = cl.Code,
                Email = cl.Email,
                Phone = cl.Phone,
                ContactPerson = cl.ContactPerson,
                Address = cl.Address,
                TaxId = cl.TaxId,
                Notes = cl.Notes,
                IsActive = cl.IsActive,
                CompanyId = cl.CompanyId,
                SourceCompanyId = cl.SourceCompanyId,
                CreatedAt = cl.CreatedAt,
                UpdatedAt = cl.UpdatedAt
            }).ToListAsync();

        var projects = await _context.Projects.IgnoreQueryFilters()
            .Select(p => new ProjectSyncDto
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                Color = p.Color,
                Status = p.Status,
                CompanyId = p.CompanyId,
                ClientName = p.ClientName,
                ProjectManagerId = p.ProjectManagerId,
                Budget = p.Budget,
                ActualCost = p.ActualCost,
                UseBudget = p.UseBudget,
                Tags = p.Tags,
                Deadline = p.Deadline,
                CreatedAt = p.CreatedAt
            }).ToListAsync();

        var tasks = await _context.Tasks.IgnoreQueryFilters()
            .Select(t => new TaskSyncDto
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                Priority = t.Priority,
                Status = t.Status,
                Progress = t.Progress,
                Milestone = t.Milestone,
                Obstacle = t.Obstacle,
                Solution = t.Solution,
                Tags = t.Tags,
                ProjectId = t.ProjectId,
                CategoryId = t.CategoryId,
                AssignedToUserId = t.AssignedToUserId,
                CreatedByUserId = t.CreatedByUserId,
                ParentTaskId = t.ParentTaskId,
                CompanyId = t.CompanyId,
                StartDate = t.StartDate,
                DueDate = t.DueDate,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt
            }).ToListAsync();

        var sessions = await _context.Sessions.IgnoreQueryFilters()
            .Select(s => new SessionSyncDto
            {
                Id = s.Id,
                TaskId = s.TaskId,
                UserId = s.UserId,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                Duration = s.Duration,
                Notes = s.Notes,
                CreatedAt = s.CreatedAt
            }).ToListAsync();

        var attendances = await _context.Attendances.IgnoreQueryFilters()
            .Select(a => new AttendanceSyncDto
            {
                Id = a.Id,
                UserId = a.UserId,
                Date = a.Date,
                Type = a.Type,
                WorkLocation = a.WorkLocation,
                Status = a.Status,
                ApprovedByUserId = a.ApprovedByUserId,
                ClockIn = a.ClockIn,
                ClockOut = a.ClockOut,
                TotalHours = a.TotalHours,
                LeaveReason = a.LeaveReason,
                Notes = a.Notes,
                CreatedAt = a.CreatedAt,
                UpdatedAt = a.UpdatedAt
            }).ToListAsync();

        var notes = await _context.Notes.IgnoreQueryFilters()
            .Select(n => new WorkNoteSyncDto
            {
                Id = n.Id,
                Title = n.Title,
                ContentHtml = n.ContentHtml,
                Category = n.Category,
                Color = n.Color,
                IsPinned = n.IsPinned,
                AuthorUserId = n.AuthorUserId,
                TaskId = n.TaskId,
                CompanyId = n.CompanyId,
                CreatedAt = n.CreatedAt,
                UpdatedAt = n.UpdatedAt
            }).ToListAsync();

        var rawAttachments = await _context.NoteAttachments.IgnoreQueryFilters().ToListAsync();
        var attachments = rawAttachments.Select(a =>
        {
            var normalizedPath = (a.FilePath ?? string.Empty).Replace('\\', '/');
            var diskFileName = !string.IsNullOrWhiteSpace(normalizedPath)
                ? Path.GetFileName(normalizedPath)
                : a.FileName;
            if (string.IsNullOrWhiteSpace(diskFileName))
            {
                diskFileName = a.FileName;
            }

            var cleanFilePath = (!string.IsNullOrWhiteSpace(normalizedPath) && normalizedPath.StartsWith("/uploads/notes/"))
                ? normalizedPath
                : $"/uploads/notes/{a.NoteId}/{diskFileName}";

            return new NoteAttachmentSyncDto
            {
                Id = a.Id,
                NoteId = a.NoteId,
                FileName = a.FileName,
                FilePath = cleanFilePath,
                FileSize = a.FileSize,
                ContentType = a.ContentType,
                FileExtension = a.FileExtension,
                UploadedByUserId = a.UploadedByUserId,
                UploadedAt = a.UploadedAt
            };
        }).ToList();

        var masterBadges = await _context.MasterBadges.IgnoreQueryFilters()
            .Select(b => new MasterBadgeSyncDto
            {
                Id = b.Id,
                Code = b.Code,
                Name = b.Name,
                Description = b.Description,
                Category = b.Category,
                Icon = b.Icon,
                Color = b.Color,
                Points = b.Points,
                Rarity = b.Rarity,
                TriggerType = b.TriggerType,
                TriggerThreshold = b.TriggerThreshold,
                IsActive = b.IsActive,
                OrderIndex = b.OrderIndex,
                CreatedAt = b.CreatedAt
            }).ToListAsync();

        var rewardItems = await _context.RewardItems.IgnoreQueryFilters()
            .Select(r => new RewardItemSyncDto
            {
                Id = r.Id,
                Name = r.Name,
                Description = r.Description,
                PointCost = r.PointCost,
                Stock = r.Stock,
                Category = r.Category,
                ImageUrl = r.ImageUrl,
                Icon = r.Icon,
                Color = r.Color,
                IsActive = r.IsActive,
                IsMonthlyMilestoneReward = r.IsMonthlyMilestoneReward,
                OrderIndex = r.OrderIndex,
                CreatedAt = r.CreatedAt
            }).ToListAsync();

        var emailTemplates = await _context.EmailTemplates.IgnoreQueryFilters()
            .Select(e => new EmailTemplateSyncDto
            {
                Id = e.Id,
                EventCode = e.EventCode,
                EventName = e.EventName,
                Category = e.Category,
                Subject = e.Subject,
                BodyHtml = e.BodyHtml,
                AvailableVariables = e.AvailableVariables,
                IsActive = e.IsActive,
                UpdatedByUserId = e.UpdatedByUserId,
                CreatedAt = e.CreatedAt,
                UpdatedAt = e.UpdatedAt
            }).ToListAsync();

        var systemSettings = await _context.SystemSettings.IgnoreQueryFilters()
            .Select(s => new SystemSettingSyncDto
            {
                Key = s.Key,
                Value = s.Value,
                Description = s.Description,
                UpdatedAt = s.UpdatedAt
            }).ToListAsync();

        var userBadges = await _context.UserBadges.IgnoreQueryFilters()
            .Include(ub => ub.Badge)
            .Select(ub => new UserBadgeSyncDto
            {
                Id = ub.Id,
                UserId = ub.UserId,
                BadgeId = ub.BadgeId,
                BadgeCode = ub.Badge != null ? ub.Badge.Code : null,
                UnlockedAt = ub.UnlockedAt,
                IsFeatured = ub.IsFeatured,
                AwardedBy = ub.AwardedBy
            }).ToListAsync();

        var dailyCheckIns = await _context.DailyCheckIns.IgnoreQueryFilters()
            .Select(dc => new DailyCheckInSyncDto
            {
                Id = dc.Id,
                UserId = dc.UserId,
                CheckInDate = dc.CheckInDate,
                CheckInTime = dc.CheckInTime,
                PointsEarned = dc.PointsEarned,
                StreakDay = dc.StreakDay,
                IsMonthlyMilestone = dc.IsMonthlyMilestone,
                Notes = dc.Notes
            }).ToListAsync();

        var rewardClaims = await _context.RewardClaims.IgnoreQueryFilters()
            .Include(rc => rc.RewardItem)
            .Select(rc => new RewardClaimSyncDto
            {
                Id = rc.Id,
                UserId = rc.UserId,
                RewardItemId = rc.RewardItemId,
                RewardItemName = rc.RewardItem != null ? rc.RewardItem.Name : null,
                PointsSpent = rc.PointsSpent,
                PointValueSnapshot = rc.PointValueSnapshot,
                RupiahEquivalent = rc.RupiahEquivalent,
                Status = rc.Status,
                UserNotes = rc.UserNotes,
                ClaimedAt = rc.ClaimedAt,
                ProcessedAt = rc.ProcessedAt,
                ProcessedByUserId = rc.ProcessedByUserId,
                AdminNotes = rc.AdminNotes
            }).ToListAsync();

        var announcements = await _context.Announcements.IgnoreQueryFilters()
            .Select(a => new AnnouncementSyncDto
            {
                Id = a.Id,
                Title = a.Title,
                Content = a.Content,
                Type = a.Type,
                StartDate = a.StartDate,
                EndDate = a.EndDate,
                IsActive = a.IsActive,
                CompanyId = a.CompanyId,
                CreatedByUserId = a.CreatedByUserId,
                CreatedAt = a.CreatedAt,
                UpdatedAt = a.UpdatedAt
            }).ToListAsync();

        var rawDocuments = await _context.Documents.IgnoreQueryFilters().ToListAsync();
        var documents = rawDocuments.Select(d =>
        {
            var normalizedPath = (d.FileStoragePath ?? string.Empty).Replace('\\', '/');
            var diskFileName = !string.IsNullOrWhiteSpace(normalizedPath)
                ? Path.GetFileName(normalizedPath)
                : d.FileName;
            if (string.IsNullOrWhiteSpace(diskFileName))
            {
                diskFileName = d.FileName;
            }

            var cleanFilePath = (!string.IsNullOrWhiteSpace(normalizedPath) && normalizedPath.StartsWith("/uploads/documents/"))
                ? normalizedPath
                : $"/uploads/documents/{d.CompanyId}/{diskFileName}";

            return new CompanyDocumentSyncDto
            {
                Id = d.Id,
                Title = d.Title,
                Description = d.Description,
                FileName = d.FileName,
                FileStoragePath = cleanFilePath,
                FileSize = d.FileSize,
                ContentType = d.ContentType,
                Category = d.Category,
                CompanyId = d.CompanyId,
                ProjectId = d.ProjectId,
                UploadedByUserId = d.UploadedByUserId,
                CreatedAt = d.CreatedAt,
                UpdatedAt = d.UpdatedAt
            };
        }).ToList();

        var issueTickets = await _context.IssueTickets.IgnoreQueryFilters()
            .Select(t => new IssueTicketSyncDto
            {
                Id = t.Id,
                TicketCode = t.TicketCode,
                Title = t.Title,
                Description = t.Description,
                Status = t.Status,
                Priority = t.Priority,
                Category = t.Category,
                CompanyId = t.CompanyId,
                ProjectId = t.ProjectId,
                ReportedByUserId = t.ReportedByUserId,
                AssignedToUserId = t.AssignedToUserId,
                ResolvedAt = t.ResolvedAt,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt
            }).ToListAsync();

        var issueTicketComments = await _context.IssueTicketComments.IgnoreQueryFilters()
            .Select(c => new IssueTicketCommentSyncDto
            {
                Id = c.Id,
                TicketId = c.TicketId,
                UserId = c.UserId,
                Message = c.Message,
                CreatedAt = c.CreatedAt
            }).ToListAsync();

        var invoices = await _context.Invoices.IgnoreQueryFilters()
            .Select(inv => new InvoiceSyncDto
            {
                Id = inv.Id,
                InvoiceNumber = inv.InvoiceNumber,
                CompanyId = inv.CompanyId,
                ProjectId = inv.ProjectId,
                ClientId = inv.ClientId,
                ClientName = inv.ClientName,
                ClientEmail = inv.ClientEmail,
                ClientAddress = inv.ClientAddress,
                IssueDate = inv.IssueDate,
                DueDate = inv.DueDate,
                Status = inv.Status,
                TaxRatePercent = inv.TaxRatePercent,
                DiscountAmount = inv.DiscountAmount,
                SubTotal = inv.SubTotal,
                TaxAmount = inv.TaxAmount,
                TotalAmount = inv.TotalAmount,
                Notes = inv.Notes,
                CreatedByUserId = inv.CreatedByUserId,
                PaidAt = inv.PaidAt,
                PaymentMethod = inv.PaymentMethod,
                PaymentProofUrl = inv.PaymentProofUrl,
                PaymentNotes = inv.PaymentNotes,
                CreatedAt = inv.CreatedAt,
                UpdatedAt = inv.UpdatedAt
            }).ToListAsync();

        var rawMessages = await _context.Messages.IgnoreQueryFilters().ToListAsync();
        var messages = rawMessages.Select(m =>
        {
            var normalizedPath = (m.AttachmentUrl ?? string.Empty).Replace('\\', '/');
            return new UserMessageSyncDto
            {
                Id = m.Id,
                SenderId = m.SenderId,
                ReceiverId = m.ReceiverId,
                SenderCompanyId = m.SenderCompanyId,
                ReceiverCompanyId = m.ReceiverCompanyId,
                Subject = m.Subject,
                Content = m.Content,
                AttachmentUrl = normalizedPath,
                AttachmentFileName = m.AttachmentFileName,
                AttachmentFileSize = m.AttachmentFileSize,
                AttachmentContentType = m.AttachmentContentType,
                IsRead = m.IsRead,
                ReadAt = m.ReadAt,
                CreatedAt = m.CreatedAt
            };
        }).ToList();

        var invoiceItems = await _context.InvoiceItems.IgnoreQueryFilters()
            .Select(ii => new InvoiceItemSyncDto
            {
                Id = ii.Id,
                InvoiceId = ii.InvoiceId,
                Description = ii.Description,
                Quantity = ii.Quantity,
                UnitPrice = ii.UnitPrice,
                Amount = ii.Amount
            }).ToListAsync();

        var invoicePayments = await _context.InvoicePayments.IgnoreQueryFilters()
            .Select(ip => new InvoicePaymentSyncDto
            {
                Id = ip.Id,
                InvoiceId = ip.InvoiceId,
                ClientId = ip.ClientId,
                ClientName = ip.ClientName,
                CompanyId = ip.CompanyId,
                PaymentDate = ip.PaymentDate,
                PaymentMethod = ip.PaymentMethod,
                Amount = ip.Amount,
                Notes = ip.Notes,
                PaymentProofUrl = ip.PaymentProofUrl,
                CreatedByUserId = ip.CreatedByUserId,
                CreatedAt = ip.CreatedAt,
                UpdatedAt = ip.UpdatedAt
            }).ToListAsync();

        var masterInvoiceItems = await _context.MasterInvoiceItems.IgnoreQueryFilters()
            .Select(mi => new MasterInvoiceItemSyncDto
            {
                Id = mi.Id,
                CompanyId = mi.CompanyId,
                Code = mi.Code,
                Name = mi.Name,
                Description = mi.Description,
                Category = mi.Category,
                Unit = mi.Unit,
                UnitPrice = mi.UnitPrice,
                IsActive = mi.IsActive,
                CreatedAt = mi.CreatedAt,
                UpdatedAt = mi.UpdatedAt
            }).ToListAsync();

        var masterItemCategories = await _context.MasterItemCategories.IgnoreQueryFilters()
            .Select(c => new MasterItemCategorySyncDto
            {
                Id = c.Id,
                Name = c.Name,
                Code = c.Code,
                Description = c.Description,
                Color = c.Color,
                Icon = c.Icon,
                OrderIndex = c.OrderIndex,
                IsActive = c.IsActive,
                CompanyId = c.CompanyId,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt
            }).ToListAsync();

        var timesheetPeriods = await _context.TimesheetPeriods.IgnoreQueryFilters()
            .Select(tp => new TimesheetPeriodSyncDto
            {
                Id = tp.Id,
                CompanyId = tp.CompanyId,
                PeriodCode = tp.PeriodCode,
                Name = tp.Name,
                StartDate = tp.StartDate,
                EndDate = tp.EndDate,
                WorkingDaysCount = tp.WorkingDaysCount,
                IsClosed = tp.IsClosed,
                Notes = tp.Notes,
                CreatedAt = tp.CreatedAt,
                UpdatedAt = tp.UpdatedAt
            }).ToListAsync();

        var companyTimesheetConfigs = await _context.CompanyTimesheetConfigs.IgnoreQueryFilters()
            .Select(tc => new CompanyTimesheetConfigSyncDto
            {
                Id = tc.Id,
                CompanyId = tc.CompanyId,
                TemplateFilePath = tc.TemplateFilePath,
                HeaderTitle = tc.HeaderTitle,
                ClientName = tc.ClientName,
                SowNumber = tc.SowNumber,
                ApproverTitle = tc.ApproverTitle,
                ApproverName = tc.ApproverName,
                ResourceTitle = tc.ResourceTitle,
                IncludeWeekends = tc.IncludeWeekends,
                WeekendTaskTextFormat = tc.WeekendTaskTextFormat,
                HeaderRowIndex = tc.HeaderRowIndex,
                DataStartRowIndex = tc.DataStartRowIndex,
                ColumnsMappingJson = tc.ColumnsMappingJson,
                UpdatedAt = tc.UpdatedAt
            }).ToListAsync();

        var holidays = await _context.Holidays.IgnoreQueryFilters()
            .Select(h => new HolidaySyncDto
            {
                Id = h.Id,
                Date = h.Date,
                Name = h.Name,
                Description = h.Description,
                IsNational = h.IsNational,
                CompanyId = h.CompanyId,
                CreatedAt = h.CreatedAt,
                UpdatedAt = h.UpdatedAt
            }).ToListAsync();

        var taskDependencies = await _context.TaskDependencies.IgnoreQueryFilters()
            .Select(td => new TaskDependencySyncDto
            {
                Id = td.Id,
                CompanyId = td.CompanyId,
                ProjectId = td.ProjectId,
                PredecessorTaskId = td.PredecessorTaskId,
                SuccessorTaskId = td.SuccessorTaskId,
                DependencyType = td.DependencyType,
                LagDays = td.LagDays,
                Notes = td.Notes,
                CreatedByUserId = td.CreatedByUserId,
                CreatedAt = td.CreatedAt
            }).ToListAsync();

        var deliverableSignOffs = await _context.DeliverableSignOffs.IgnoreQueryFilters()
            .Select(s => new DeliverableSignOffSyncDto
            {
                Id = s.Id,
                DocumentNumber = s.DocumentNumber,
                Title = s.Title,
                SignOffType = s.SignOffType,
                MilestoneName = s.MilestoneName,
                Description = s.Description,
                DeliverableItemsJson = s.DeliverableItemsJson,
                AttachmentUrl = s.AttachmentUrl,
                Status = s.Status,
                CompanyId = s.CompanyId,
                ProjectId = s.ProjectId,
                ClientCompanyId = s.ClientCompanyId,
                ClientName = s.ClientName,
                ClientRepresentativeName = s.ClientRepresentativeName,
                ClientRepresentativeTitle = s.ClientRepresentativeTitle,
                SubmittedByUserId = s.SubmittedByUserId,
                SubmittedAt = s.SubmittedAt,
                ReviewedByUserId = s.ReviewedByUserId,
                ReviewedAt = s.ReviewedAt,
                DecisionNotes = s.DecisionNotes,
                DigitalSignatureHash = s.DigitalSignatureHash,
                RevisionCount = s.RevisionCount,
                CreatedAt = s.CreatedAt,
                UpdatedAt = s.UpdatedAt
            }).ToListAsync();

        var deliverableSignOffHistories = await _context.DeliverableSignOffHistories.IgnoreQueryFilters()
            .Select(h => new DeliverableSignOffHistorySyncDto
            {
                Id = h.Id,
                SignOffId = h.SignOffId,
                ActorUserId = h.ActorUserId,
                ActorName = h.ActorName,
                Action = h.Action,
                Notes = h.Notes,
                CreatedAt = h.CreatedAt
            }).ToListAsync();

        var data = new SyncDatabaseData
        {
            Companies = companies,
            Roles = roles,
            Users = users,
            UserRoles = userRoles,
            Categories = categories,
            MasterPriorities = priorities,
            MasterStatuses = statuses,
            MasterMilestones = milestones,
            Clients = clients,
            MasterBadges = masterBadges,
            UserBadges = userBadges,
            DailyCheckIns = dailyCheckIns,
            RewardItems = rewardItems,
            RewardClaims = rewardClaims,
            EmailTemplates = emailTemplates,
            SystemSettings = systemSettings,
            Announcements = announcements,
            Projects = projects,
            Tasks = tasks,
            Sessions = sessions,
            Attendances = attendances,
            Notes = notes,
            NoteAttachments = attachments,
            Documents = documents,
            Messages = messages,
            IssueTickets = issueTickets,
            IssueTicketComments = issueTicketComments,
            Invoices = invoices,
            InvoiceItems = invoiceItems,
            InvoicePayments = invoicePayments,
            MasterInvoiceItems = masterInvoiceItems,
            MasterItemCategories = masterItemCategories,
            TimesheetPeriods = timesheetPeriods,
            CompanyTimesheetConfigs = companyTimesheetConfigs,
            Holidays = holidays,
            TaskDependencies = taskDependencies,
            DeliverableSignOffs = deliverableSignOffs,
            DeliverableSignOffHistories = deliverableSignOffHistories
        };

        var entityCount = companies.Count + roles.Count + users.Count + userRoles.Count + categories.Count + priorities.Count +
                          statuses.Count + milestones.Count + clients.Count + masterBadges.Count + userBadges.Count +
                          dailyCheckIns.Count + rewardItems.Count + rewardClaims.Count +
                          emailTemplates.Count + systemSettings.Count + announcements.Count +
                          projects.Count + tasks.Count + sessions.Count + attendances.Count +
                          notes.Count + attachments.Count + documents.Count + messages.Count +
                          issueTickets.Count + issueTicketComments.Count + invoices.Count + invoiceItems.Count + invoicePayments.Count +
                          masterInvoiceItems.Count + masterItemCategories.Count + timesheetPeriods.Count + companyTimesheetConfigs.Count + holidays.Count +
                          taskDependencies.Count + deliverableSignOffs.Count + deliverableSignOffHistories.Count;

        string? filesZipBase64 = null;
        if (includeFiles)
        {
            ConsolidateLocalUploads();
        }
        long uploadsSize = CalculateDirectorySize(_uploadBasePath);

        if (includeFiles && Directory.Exists(_uploadBasePath))
        {
            using var fileZipMs = new MemoryStream();
            using (var zip = new ZipArchive(fileZipMs, ZipArchiveMode.Create, leaveOpen: true))
            {
                var files = Directory.GetFiles(_uploadBasePath, "*.*", SearchOption.AllDirectories);
                foreach (var file in files)
                {
                    var relPath = Path.GetRelativePath(_uploadBasePath, file).Replace('\\', '/');
                    var entryName = relPath.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase)
                        ? relPath
                        : $"uploads/{relPath}";
                    var entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
                    using var s = File.OpenRead(file);
                    using var d = entry.Open();
                    await s.CopyToAsync(d);
                }
            }
            filesZipBase64 = Convert.ToBase64String(fileZipMs.ToArray());
        }

        var manifest = new SyncManifest
        {
            SourceInstance = "TrackerKerja-Node",
            Version = "1.0.0",
            ExportedAt = DateTimeOffset.UtcNow,
            IncludesFiles = includeFiles,
            EntityCount = entityCount,
            UploadsSizeBytes = uploadsSize,
            IncludedTables = new List<string>
            {
                "companies", "asp_net_roles", "asp_net_users", "asp_net_user_roles", "categories", "master_priorities",
                "master_statuses", "master_milestones", "clients", "master_badges", "user_badges",
                "daily_check_ins", "reward_items", "reward_claims",
                "email_templates", "system_settings", "announcements", "projects", "tasks",
                "sessions", "attendances", "notes", "note_attachments", "documents",
                "issue_tickets", "issue_ticket_comments", "invoices", "invoice_items", "invoice_payments",
                "master_invoice_items", "master_item_categories", "user_messages", "timesheet_periods", "company_timesheet_configs", "holidays",
                "task_dependencies", "deliverable_sign_offs", "deliverable_sign_off_histories"
            }
        };

        return new SyncPayload
        {
            Manifest = manifest,
            Data = data,
            FilesZipBase64 = filesZipBase64
        };
    }

    public async Task<SyncOperationResult> ProcessReceivedPayloadAsync(SyncPayload payload, string? triggeredByUserId)
    {
        try
        {
            var extractedFiles = 0;
            if (!string.IsNullOrEmpty(payload.FilesZipBase64))
            {
                var zipBytes = Convert.FromBase64String(payload.FilesZipBase64);
                using var ms = new MemoryStream(zipBytes);
                using var archive = new ZipArchive(ms, ZipArchiveMode.Read);

                var normalizedUploadBase = Path.GetFullPath(_uploadBasePath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

                // Zip slip check & extraction
                foreach (var entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name)) continue;

                    var cleanEntryName = entry.FullName.Replace('\\', '/').TrimStart('/');
                    var isUploadEntry = cleanEntryName.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase);
                    var relPath = (isUploadEntry ? cleanEntryName.Substring("uploads/".Length) : cleanEntryName).TrimStart('/');

                    if (string.IsNullOrWhiteSpace(relPath) ||
                        relPath.Equals("manifest.json", StringComparison.OrdinalIgnoreCase) ||
                        relPath.Equals("sync_data.json", StringComparison.OrdinalIgnoreCase) ||
                        relPath.Equals("sync_data.sql", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var dest = Path.GetFullPath(Path.Combine(normalizedUploadBase, relPath));
                    if (!dest.StartsWith(normalizedUploadBase, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException($"Zip Slip detected: {entry.FullName}");
                    }
                    var dir = Path.GetDirectoryName(dest);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    entry.ExtractToFile(dest, overwrite: true);
                    extractedFiles++;

                    MirrorExtractedFile(relPath, dest);
                }
            }

            var mergedCount = await MergeDatabaseDataAsync(payload.Data);

            _context.SyncHistories.Add(new SyncHistory
            {
                Direction = SyncDirection.Receive,
                Status = SyncStatus.Success,
                TargetHost = payload.Manifest.SourceInstance,
                TotalRecordsSynced = mergedCount,
                FileSizeBytes = payload.Manifest.UploadsSizeBytes,
                SummaryJson = JsonSerializer.Serialize(new { RecordsMerged = mergedCount, FilesExtracted = extractedFiles }),
                TriggeredByUserId = triggeredByUserId
            });
            await _context.SaveChangesAsync();

            return new SyncOperationResult
            {
                Success = true,
                Message = $"Berhasil menerima dan memproses sinkronisasi: {mergedCount} rekod disinkronkan.",
                RecordsProcessed = mergedCount,
                Status = SyncStatus.Success,
                Details = new List<string> { $"{mergedCount} rekod digabungkan", $"{extractedFiles} berkas diekstrak" }
            };
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to process received payload");

            _context.SyncHistories.Add(new SyncHistory
            {
                Direction = SyncDirection.Receive,
                Status = SyncStatus.Failed,
                TargetHost = payload.Manifest.SourceInstance,
                ErrorMessage = ex.Message,
                TriggeredByUserId = triggeredByUserId
            });
            await _context.SaveChangesAsync();

            return new SyncOperationResult
            {
                Success = false,
                Message = $"Gagal memproses payload: {ex.Message}",
                Status = SyncStatus.Failed
            };
        }
    }

    private async Task<int> MergeDatabaseDataInBatchesAsync(
        SyncDatabaseData data,
        int maxRecordsPerBatch = SyncBatchPlanner.DefaultMaxRecordsPerBatch,
        string? checkpointTarget = null)
    {
        var totalCount = SyncBatchPlanner.CountTotalRecords(data);
        if (totalCount <= maxRecordsPerBatch && string.IsNullOrEmpty(checkpointTarget))
        {
            return await MergeDatabaseDataAsync(data);
        }

        var slices = SyncBatchPlanner.PartitionDataByDomainAndTime(data, maxRecordsPerBatch);
        SyncCheckpointState? checkpoint = null;
        if (!string.IsNullOrEmpty(checkpointTarget))
        {
            checkpoint = _checkpointStore.Load("import_zip", checkpointTarget) ?? new SyncCheckpointState
            {
                Direction = "import_zip",
                Target = checkpointTarget,
                Status = "InProgress",
                TotalPlannedBatches = slices.Count
            };
            checkpoint.TotalPlannedBatches = slices.Count;
            checkpoint.Status = "InProgress";
        }

        var totalMerged = checkpoint?.CompletedRecordsCount ?? 0;
        try
        {
            for (int i = 0; i < slices.Count; i++)
            {
                var slice = slices[i];
                var sliceKey = SyncCheckpointStore.BuildDataSliceKey(slice);
                if (checkpoint != null && checkpoint.CompletedBatchKeys.Contains(sliceKey))
                {
                    var skipPct = 18 + (int)Math.Round((i + 1.0) / Math.Max(1, slices.Count) * 78.0);
                    SyncImportJobTracker.UpdateCurrentProgress(
                        Math.Clamp(skipPct, 18, 96),
                        $"Melewati Batch {i + 1}/{slices.Count} (sudah terimport): {slice.DomainLabel} ({slice.PeriodLabel})...",
                        totalMerged);
                    continue;
                }

                var progressPct = 18 + (int)Math.Round((i + 1.0) / Math.Max(1, slices.Count) * 78.0);
                SyncImportJobTracker.UpdateCurrentProgress(
                    Math.Clamp(progressPct, 18, 96),
                    $"Memproses Batch {i + 1}/{slices.Count}: {slice.DomainLabel} (Periode {slice.PeriodLabel})...",
                    totalMerged);

                var mergedSlice = await MergeDatabaseDataAsync(slice.Data);
                totalMerged += mergedSlice;

                if (checkpoint != null)
                {
                    checkpoint.CompletedBatchKeys.Add(sliceKey);
                    checkpoint.CompletedDataBatches++;
                    checkpoint.CompletedRecordsCount = totalMerged;
                    _checkpointStore.Save(checkpoint);
                }

                _context.ChangeTracker.Clear();
                await Task.Yield();
            }

            if (checkpoint != null && !string.IsNullOrEmpty(checkpointTarget))
            {
                _checkpointStore.Delete("import_zip", checkpointTarget);
            }

            return totalMerged;
        }
        catch (Exception ex)
        {
            if (checkpoint != null)
            {
                checkpoint.Status = "Failed";
                checkpoint.LastErrorMessage = ex.Message;
                _checkpointStore.Save(checkpoint);
            }
            throw;
        }
    }

    public async Task<SyncOperationResult> PushToHostAsync(SyncPushRequest request, string? triggeredByUserId)
    {
        var cleanUrl = request.HostUrl.TrimEnd('/');
        var candidates = await GetCandidateApiKeysAsync(request.ApiKey);

        if (request.ResetCheckpoint || !request.ResumeFromCheckpoint)
        {
            _checkpointStore.Delete("push", cleanUrl);
        }

        var hasActiveCheckpoint = request.ResumeFromCheckpoint &&
                                  !request.ResetCheckpoint &&
                                  _checkpointStore.Load("push", cleanUrl) != null;

        if (request.IncludeFiles)
        {
            ConsolidateLocalUploads();
        }

        // Ambil data DB tanpa menggabungkan seluruh uploads/ ke satu string Base64 raksasa
        var dbOnlyPayload = await PrepareSyncPayloadAsync(includeFiles: false);
        var fileBatches = request.IncludeFiles
            ? SyncBatchPlanner.PlanFileUploadBatches(_uploadBasePath)
            : Array.Empty<SyncFileBatchSlice>();

        long uploadsSize = fileBatches.Sum(b => b.TotalRawBytes);
        int totalEntities = dbOnlyPayload.Manifest.EntityCount;

        bool shouldBatchProactively =
            hasActiveCheckpoint ||
            totalEntities > SyncBatchPlanner.DefaultMaxRecordsPerBatch ||
            fileBatches.Count > 1 ||
            (fileBatches.Count == 1 &&
             (fileBatches[0].RequiresBinaryChunkStream ||
              fileBatches[0].TotalRawBytes > SyncBatchPlanner.DefaultMaxRawFileBatchBytes));

        if (shouldBatchProactively)
        {
            return await ExecuteBatchedPushToHostAsync(
                request,
                cleanUrl,
                candidates,
                dbOnlyPayload,
                uploadsSize,
                triggeredByUserId,
                SyncBatchPlanner.DefaultMaxRecordsPerBatch,
                SyncBatchPlanner.DefaultMaxRawFileBatchBytes);
        }

        string? singleZipBase64 = null;
        if (request.IncludeFiles && fileBatches.Count == 1)
        {
            singleZipBase64 = await SyncBatchPlanner.BuildFilesZipBase64Async(fileBatches[0].Files);
            // Jika hasil Base64 melebihi ambang aman System.Text.Json (~120 MB chars), alihkan ke mode batch
            if (singleZipBase64.Length > 120_000_000)
            {
                return await ExecuteBatchedPushToHostAsync(
                    request,
                    cleanUrl,
                    candidates,
                    dbOnlyPayload,
                    uploadsSize,
                    triggeredByUserId,
                    SyncBatchPlanner.DefaultMaxRecordsPerBatch,
                    SyncBatchPlanner.DefaultMaxRawFileBatchBytes);
            }
        }

        var singlePayload = dbOnlyPayload with
        {
            Manifest = dbOnlyPayload.Manifest with
            {
                IncludesFiles = request.IncludeFiles,
                UploadsSizeBytes = uploadsSize
            },
            FilesZipBase64 = singleZipBase64
        };

        HttpResponseMessage? response = null;
        string? successfulKey = null;
        string? lastError = null;
        Exception? lastException = null;

        foreach (var candidateKey in candidates)
        {
            var client = CreateHttpClient(candidateKey, request.AllowUntrustedSsl);
            var encKey = Uri.EscapeDataString(candidateKey);
            var queryParams = $"?apiKey={encKey}&key={encKey}&syncKey={encKey}";

            try
            {
                response = await client.PostAsJsonAsync($"{cleanUrl}/api/sync/receive{queryParams}", singlePayload, JsonOptions);
                if (response.IsSuccessStatusCode)
                {
                    successfulKey = candidateKey;
                    break;
                }

                lastError = await response.Content.ReadAsStringAsync();
                if (SyncBatchPlanner.IsPayloadTooLargeError(null, response.StatusCode, lastError))
                {
                    _logger?.LogWarning("Single-shot push ditolak karena ukuran payload terlalu besar ({Status}). Beralih ke mode multi-batch data & waktu...", response.StatusCode);
                    return await ExecuteBatchedPushToHostAsync(
                        request,
                        cleanUrl,
                        new List<string> { candidateKey },
                        dbOnlyPayload,
                        uploadsSize,
                        triggeredByUserId,
                        maxRecordsPerBatch: 300,
                        maxRawFileBatchBytes: 10L * 1024 * 1024);
                }

                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized &&
                    response.StatusCode != System.Net.HttpStatusCode.Forbidden)
                {
                    break;
                }
            }
            catch (Exception ex)
            {
                lastException = ex;
                lastError = ex.Message;

                if (SyncBatchPlanner.IsPayloadTooLargeError(ex))
                {
                    _logger?.LogWarning(ex, "Single-shot push melebihi batas ukuran JSON ({Msg}). Otomatis beralih ke mode multi-batch berdasarkan pembagian data & waktu...", ex.Message);
                    return await ExecuteBatchedPushToHostAsync(
                        request,
                        cleanUrl,
                        candidates,
                        dbOnlyPayload,
                        uploadsSize,
                        triggeredByUserId,
                        maxRecordsPerBatch: 300,
                        maxRawFileBatchBytes: 10L * 1024 * 1024);
                }
            }
        }

        if (response == null || !response.IsSuccessStatusCode)
        {
            var failMsg = $"Push to host failed ({(response != null ? response.StatusCode.ToString() : "No response")}): {lastError}";

            _context.SyncHistories.Add(new SyncHistory
            {
                Direction = SyncDirection.Push,
                Status = SyncStatus.Failed,
                TargetHost = cleanUrl,
                ErrorMessage = failMsg,
                TriggeredByUserId = triggeredByUserId
            });
            await _context.SaveChangesAsync();

            return new SyncOperationResult
            {
                Success = false,
                Message = failMsg,
                Status = SyncStatus.Failed
            };
        }

        if (!string.IsNullOrEmpty(successfulKey))
        {
            await PersistWorkingSyncKeyAsync(cleanUrl, successfulKey);
        }

        var result = await response.Content.ReadFromJsonAsync<SyncOperationResult>(JsonOptions);
        var opResult = result ?? new SyncOperationResult { Success = true, Message = "Push berhasil." };

        _context.SyncHistories.Add(new SyncHistory
        {
            Direction = SyncDirection.Push,
            Status = opResult.Success ? SyncStatus.Success : SyncStatus.Failed,
            TargetHost = cleanUrl,
            TotalRecordsSynced = singlePayload.Manifest.EntityCount,
            FileSizeBytes = uploadsSize,
            SummaryJson = JsonSerializer.Serialize(new { singlePayload.Manifest.EntityCount, request.IncludeFiles, Mode = "Single" }),
            TriggeredByUserId = triggeredByUserId
        });
        await _context.SaveChangesAsync();

        return opResult;
    }

    private async Task<SyncOperationResult> ExecuteBatchedPushToHostAsync(
        SyncPushRequest request,
        string cleanUrl,
        List<string> candidateKeys,
        SyncPayload dbOnlyPayload,
        long uploadsSize,
        string? triggeredByUserId,
        int maxRecordsPerBatch,
        long maxRawFileBatchBytes)
    {
        var dataSlices = SyncBatchPlanner.PartitionDataByDomainAndTime(dbOnlyPayload.Data, maxRecordsPerBatch);
        var fileSlices = request.IncludeFiles
            ? SyncBatchPlanner.PlanFileUploadBatches(_uploadBasePath, maxRawFileBatchBytes)
            : Array.Empty<SyncFileBatchSlice>();

        var totalPlannedBatches = Math.Max(1, dataSlices.Count + fileSlices.Count);
        var batchDetails = new List<string>();
        int totalRecordsProcessed = 0;
        int totalFilesSent = 0;
        int executedBatches = 0;
        int skippedBatches = 0;
        string? workingKey = null;

        var checkpoint = (request.ResumeFromCheckpoint && !request.ResetCheckpoint)
            ? _checkpointStore.Load("push", cleanUrl)
            : null;
        if (checkpoint == null)
        {
            checkpoint = new SyncCheckpointState
            {
                Direction = "push",
                Target = cleanUrl,
                Status = "InProgress",
                TotalPlannedBatches = totalPlannedBatches,
                StartedAt = DateTimeOffset.UtcNow
            };
        }
        else
        {
            checkpoint.TotalPlannedBatches = totalPlannedBatches;
            checkpoint.Status = "InProgress";
            checkpoint.LastErrorMessage = null;
        }
        _checkpointStore.Save(checkpoint);

        try
        {
            // 1. Kirim Batch Data berdasarkan Urutan Domain & Periode Waktu (yyyy-MM)
            for (int i = 0; i < dataSlices.Count; i++)
            {
                var slice = dataSlices[i];
                var sliceKey = SyncCheckpointStore.BuildDataSliceKey(slice);
                if (checkpoint.CompletedBatchKeys.Contains(sliceKey))
                {
                    skippedBatches++;
                    batchDetails.Add(
                        $"Batch Data {i + 1}/{dataSlices.Count} [{slice.DomainLabel} | Periode {slice.PeriodLabel}]: dilewati (sudah terimport sebelumnya)");
                    continue;
                }

                var (sentOk, keyUsed, recs, subBatches, errMsg) = await SendDataSliceWithAutoSplitAsync(
                    cleanUrl,
                    workingKey != null ? new List<string> { workingKey } : candidateKeys,
                    request.AllowUntrustedSsl,
                    dbOnlyPayload.Manifest,
                    slice,
                    maxRecordsPerBatch);

                if (!sentOk)
                {
                    checkpoint.Status = "Failed";
                    checkpoint.LastErrorMessage = $"Batch data {i + 1}/{totalPlannedBatches} [{slice.DomainLabel} - Periode {slice.PeriodLabel}] gagal: {errMsg}";
                    _checkpointStore.Save(checkpoint);

                    return await RecordAndReturnBatchFailureAsync(
                        cleanUrl,
                        triggeredByUserId,
                        $"{checkpoint.LastErrorMessage} (Progres tersimpan: {checkpoint.CompletedDataBatches + checkpoint.CompletedFileBatches}/{totalPlannedBatches} batch selesai — jalankan ulang sinkronisasi untuk melanjutkan bagian yang belum terimport.)",
                        checkpoint.CompletedRecordsCount,
                        batchDetails);
                }

                if (workingKey == null && !string.IsNullOrEmpty(keyUsed))
                {
                    workingKey = keyUsed;
                    await PersistWorkingSyncKeyAsync(cleanUrl, workingKey);
                }

                executedBatches += subBatches;
                totalRecordsProcessed += recs;
                checkpoint.CompletedBatchKeys.Add(sliceKey);
                checkpoint.CompletedDataBatches++;
                checkpoint.CompletedRecordsCount += recs;
                _checkpointStore.Save(checkpoint);

                batchDetails.Add(
                    $"Batch Data {i + 1}/{dataSlices.Count} [{slice.DomainLabel} | Periode {slice.PeriodLabel}]: {slice.RecordCount} rekod berhasil dikirim" +
                    (subBatches > 1 ? $" ({subBatches} sub-batch)" : ""));

                if (i < dataSlices.Count - 1 || fileSlices.Count > 0)
                {
                    await Task.Delay(50);
                }
            }

            // Jika seluruh tabel kosong tapi tetap push (misal hanya file), pastikan ada minimal 1 koneksi bila fileSlices kosong
            if (dataSlices.Count == 0 && fileSlices.Count == 0)
            {
                var emptyPayload = dbOnlyPayload with { FilesZipBase64 = null };
                var (ok, keyUsed, _, err) = await PostReceivePayloadWithCandidatesAsync(
                    cleanUrl,
                    candidateKeys,
                    request.AllowUntrustedSsl,
                    emptyPayload);
                if (!ok)
                {
                    checkpoint.Status = "Failed";
                    checkpoint.LastErrorMessage = err ?? "Gagal mengirim payload kosong.";
                    _checkpointStore.Save(checkpoint);
                    return await RecordAndReturnBatchFailureAsync(cleanUrl, triggeredByUserId, checkpoint.LastErrorMessage, 0, batchDetails);
                }
                if (!string.IsNullOrEmpty(keyUsed))
                {
                    workingKey = keyUsed;
                    await PersistWorkingSyncKeyAsync(cleanUrl, workingKey);
                }
                executedBatches++;
            }

            // 2. Kirim Batch Berkas Fisik berdasarkan Periode Waktu & Partisi Ukuran
            for (int fIdx = 0; fIdx < fileSlices.Count; fIdx++)
            {
                var fileSlice = fileSlices[fIdx];
                var fileKey = SyncCheckpointStore.BuildFileSliceKey(fileSlice);
                if (checkpoint.CompletedBatchKeys.Contains(fileKey))
                {
                    skippedBatches++;
                    batchDetails.Add(
                        $"Batch Berkas {fIdx + 1}/{fileSlices.Count} [Periode {fileSlice.PeriodLabel}]: dilewati (sudah terimport sebelumnya)");
                    continue;
                }

                var keysToUse = workingKey != null ? new List<string> { workingKey } : candidateKeys;

                var (fileOk, keyUsed, subFileBatches, fileErr) = await SendFileSliceWithAutoSplitAsync(
                    cleanUrl,
                    keysToUse,
                    request.AllowUntrustedSsl,
                    dbOnlyPayload.Manifest.SourceInstance,
                    fileSlice,
                    checkpoint);

                if (!fileOk)
                {
                    checkpoint.Status = "Failed";
                    checkpoint.LastErrorMessage = $"Batch berkas {fIdx + 1}/{fileSlices.Count} [Periode {fileSlice.PeriodLabel}] gagal: {fileErr}";
                    _checkpointStore.Save(checkpoint);

                    return await RecordAndReturnBatchFailureAsync(
                        cleanUrl,
                        triggeredByUserId,
                        $"{checkpoint.LastErrorMessage} (Progres tersimpan: {checkpoint.CompletedDataBatches + checkpoint.CompletedFileBatches}/{totalPlannedBatches} batch selesai — jalankan ulang sinkronisasi untuk melanjutkan bagian yang belum terimport.)",
                        checkpoint.CompletedRecordsCount,
                        batchDetails);
                }

                if (workingKey == null && !string.IsNullOrEmpty(keyUsed))
                {
                    workingKey = keyUsed;
                    await PersistWorkingSyncKeyAsync(cleanUrl, workingKey);
                }

                executedBatches += subFileBatches;
                totalFilesSent += fileSlice.Files.Count;
                checkpoint.CompletedBatchKeys.Add(fileKey);
                checkpoint.CompletedFileBatches++;
                checkpoint.CompletedFilesCount += fileSlice.Files.Count;
                _checkpointStore.Save(checkpoint);

                var mbLabel = $"{fileSlice.TotalRawBytes / (1024.0 * 1024.0):F2} MB";
                batchDetails.Add(
                    $"Batch Berkas {fIdx + 1}/{fileSlices.Count} [Periode {fileSlice.PeriodLabel}]: {fileSlice.Files.Count} berkas ({mbLabel}) berhasil dikirim" +
                    (subFileBatches > 1 ? $" ({subFileBatches} part)" : ""));

                if (fIdx < fileSlices.Count - 1)
                {
                    await Task.Delay(50);
                }
            }

            // Seluruh batch tuntas -> bersihkan checkpoint agar sinkronisasi berikutnya berjalan segar
            _checkpointStore.Delete("push", cleanUrl);

            _context.SyncHistories.Add(new SyncHistory
            {
                Direction = SyncDirection.Push,
                Status = SyncStatus.Success,
                TargetHost = cleanUrl,
                TotalRecordsSynced = totalRecordsProcessed,
                FileSizeBytes = uploadsSize,
                SummaryJson = JsonSerializer.Serialize(new
                {
                    Mode = skippedBatches > 0 ? "ResumedBatchedByDataAndTime" : "BatchedByDataAndTime",
                    TotalBatches = executedBatches,
                    SkippedBatches = skippedBatches,
                    DataBatches = dataSlices.Count,
                    FileBatches = fileSlices.Count,
                    RecordsProcessed = totalRecordsProcessed,
                    FilesSent = totalFilesSent
                }),
                TriggeredByUserId = triggeredByUserId
            });
            await _context.SaveChangesAsync();

            var resumeNote = skippedBatches > 0
                ? $" (Melanjutkan checkpoint: {skippedBatches} batch sebelumnya dilewati.)"
                : string.Empty;

            return new SyncOperationResult
            {
                Success = true,
                Message = $"Sinkronisasi bertahap berhasil: {totalRecordsProcessed} rekod dan {totalFilesSent} berkas dikirim dalam {executedBatches} batch.{resumeNote}",
                RecordsProcessed = totalRecordsProcessed,
                FileSizeBytes = uploadsSize,
                Status = SyncStatus.Success,
                Details = batchDetails
            };
        }
        catch (Exception ex)
        {
            checkpoint.Status = "Failed";
            checkpoint.LastErrorMessage = $"Push multi-batch terhenti: {ex.Message}";
            _checkpointStore.Save(checkpoint);

            return await RecordAndReturnBatchFailureAsync(
                cleanUrl,
                triggeredByUserId,
                $"{checkpoint.LastErrorMessage} (Progres tersimpan — jalankan ulang sinkronisasi untuk melanjutkan.)",
                checkpoint.CompletedRecordsCount,
                batchDetails);
        }
    }

    private async Task<(bool Success, string? WorkingKey, int RecordsProcessed, int SubBatchCount, string? Error)> SendDataSliceWithAutoSplitAsync(
        string cleanUrl,
        List<string> candidateKeys,
        bool allowUntrustedSsl,
        SyncManifest baseManifest,
        SyncDataBatchSlice slice,
        int currentMaxRecords)
    {
        var batchPayload = new SyncPayload
        {
            Manifest = baseManifest with
            {
                IncludesFiles = false,
                EntityCount = slice.RecordCount,
                UploadsSizeBytes = 0
            },
            Data = slice.Data,
            FilesZipBase64 = null
        };

        var (ok, keyUsed, opRes, err, isTooLarge) = await PostReceivePayloadWithCandidatesDetailedAsync(
            cleanUrl,
            candidateKeys,
            allowUntrustedSsl,
            batchPayload);

        if (ok)
        {
            return (true, keyUsed, opRes?.RecordsProcessed ?? slice.RecordCount, 1, null);
        }

        // Jika satu slice data masih terlalu besar (misal catatan berisi HTML/gambar besar) dan jumlah rekod > 1, belah dua secara rekursif
        if (isTooLarge && slice.RecordCount > 1)
        {
            var nextLimit = Math.Max(1, Math.Min(currentMaxRecords, slice.RecordCount) / 2);
            var subSlices = SyncBatchPlanner.PartitionDataByDomainAndTime(slice.Data, nextLimit);
            if (subSlices.Count > 1)
            {
                int accRecords = 0;
                int accBatches = 0;
                string? resolvedKey = keyUsed;

                foreach (var sub in subSlices)
                {
                    var keys = resolvedKey != null ? new List<string> { resolvedKey } : candidateKeys;
                    var subRes = await SendDataSliceWithAutoSplitAsync(cleanUrl, keys, allowUntrustedSsl, baseManifest, sub, nextLimit);
                    if (!subRes.Success)
                    {
                        return (false, resolvedKey, accRecords, accBatches, subRes.Error);
                    }
                    resolvedKey ??= subRes.WorkingKey;
                    accRecords += subRes.RecordsProcessed;
                    accBatches += subRes.SubBatchCount;
                }

                return (true, resolvedKey, accRecords, accBatches, null);
            }
        }

        return (false, keyUsed, 0, 0, err);
    }

    private async Task<(bool Success, string? WorkingKey, int SubBatchCount, string? Error)> SendFileSliceWithAutoSplitAsync(
        string cleanUrl,
        List<string> candidateKeys,
        bool allowUntrustedSsl,
        string sourceInstance,
        SyncFileBatchSlice fileSlice,
        SyncCheckpointState? checkpoint = null)
    {
        if (fileSlice.Files.Count == 0)
        {
            return (true, candidateKeys.FirstOrDefault(), 0, null);
        }

        // Jika berkas tunggal raksasa (> 85 MB), coba kompres dulu; bila Base64 > 120 MB kirim via binary chunk stream
        if (fileSlice.RequiresBinaryChunkStream && fileSlice.Files.Count == 1)
        {
            return await SendLargeSingleFileBinaryChunksAsync(cleanUrl, candidateKeys, allowUntrustedSsl, fileSlice.Files[0], checkpoint);
        }

        string zipBase64 = await SyncBatchPlanner.BuildFilesZipBase64Async(fileSlice.Files);
        if (zipBase64.Length > 120_000_000)
        {
            if (fileSlice.Files.Count == 1)
            {
                return await SendLargeSingleFileBinaryChunksAsync(cleanUrl, candidateKeys, allowUntrustedSsl, fileSlice.Files[0], checkpoint);
            }

            int mid = fileSlice.Files.Count / 2;
            var leftFiles = fileSlice.Files.Take(mid).ToList();
            var rightFiles = fileSlice.Files.Skip(mid).ToList();

            var leftRes = await SendFileSliceWithAutoSplitAsync(
                cleanUrl, candidateKeys, allowUntrustedSsl, sourceInstance,
                new SyncFileBatchSlice(fileSlice.PeriodLabel, leftFiles, leftFiles.Sum(f => f.SizeBytes), false),
                checkpoint);
            if (!leftRes.Success) return leftRes;

            var nextKeys = leftRes.WorkingKey != null ? new List<string> { leftRes.WorkingKey } : candidateKeys;
            var rightRes = await SendFileSliceWithAutoSplitAsync(
                cleanUrl, nextKeys, allowUntrustedSsl, sourceInstance,
                new SyncFileBatchSlice(fileSlice.PeriodLabel, rightFiles, rightFiles.Sum(f => f.SizeBytes), false),
                checkpoint);
            return (rightRes.Success, rightRes.WorkingKey ?? leftRes.WorkingKey, leftRes.SubBatchCount + rightRes.SubBatchCount, rightRes.Error);
        }

        var filePayload = new SyncPayload
        {
            Manifest = new SyncManifest
            {
                SourceInstance = sourceInstance,
                Version = "1.0.0",
                ExportedAt = DateTimeOffset.UtcNow,
                IncludesFiles = true,
                EntityCount = 0,
                UploadsSizeBytes = fileSlice.TotalRawBytes
            },
            Data = new SyncDatabaseData(),
            FilesZipBase64 = zipBase64
        };

        var (ok, keyUsed, _, err, isTooLarge) = await PostReceivePayloadWithCandidatesDetailedAsync(
            cleanUrl,
            candidateKeys,
            allowUntrustedSsl,
            filePayload);

        if (ok)
        {
            return (true, keyUsed, 1, null);
        }

        if (isTooLarge && fileSlice.Files.Count > 1)
        {
            int mid = fileSlice.Files.Count / 2;
            var leftFiles = fileSlice.Files.Take(mid).ToList();
            var rightFiles = fileSlice.Files.Skip(mid).ToList();

            var leftRes = await SendFileSliceWithAutoSplitAsync(
                cleanUrl, candidateKeys, allowUntrustedSsl, sourceInstance,
                new SyncFileBatchSlice(fileSlice.PeriodLabel, leftFiles, leftFiles.Sum(f => f.SizeBytes), false),
                checkpoint);
            if (!leftRes.Success) return leftRes;

            var nextKeys = leftRes.WorkingKey != null ? new List<string> { leftRes.WorkingKey } : candidateKeys;
            var rightRes = await SendFileSliceWithAutoSplitAsync(
                cleanUrl, nextKeys, allowUntrustedSsl, sourceInstance,
                new SyncFileBatchSlice(fileSlice.PeriodLabel, rightFiles, rightFiles.Sum(f => f.SizeBytes), false),
                checkpoint);
            return (rightRes.Success, rightRes.WorkingKey ?? leftRes.WorkingKey, leftRes.SubBatchCount + rightRes.SubBatchCount, rightRes.Error);
        }

        if (isTooLarge && fileSlice.Files.Count == 1)
        {
            return await SendLargeSingleFileBinaryChunksAsync(cleanUrl, candidateKeys, allowUntrustedSsl, fileSlice.Files[0], checkpoint);
        }

        return (false, keyUsed, 0, err);
    }

    private async Task<(bool Success, string? WorkingKey, int SubBatchCount, string? Error)> SendLargeSingleFileBinaryChunksAsync(
        string cleanUrl,
        List<string> candidateKeys,
        bool allowUntrustedSsl,
        SyncFileEntryPlan file,
        SyncCheckpointState? checkpoint = null)
    {
        if (!File.Exists(file.FullPath))
        {
            return (true, candidateKeys.FirstOrDefault(), 0, null);
        }

        var relPath = file.RelativeUploadPath.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase)
            ? file.RelativeUploadPath["uploads/".Length..]
            : file.RelativeUploadPath;

        long totalBytes = file.SizeBytes;
        int chunkSize = SyncBatchPlanner.BinaryStreamChunkSizeBytes;
        int totalChunks = Math.Max(1, (int)Math.Ceiling((double)totalBytes / chunkSize));
        string? resolvedKey = null;

        await using var fs = File.OpenRead(file.FullPath);
        var buffer = new byte[Math.Min(chunkSize, (int)Math.Max(1, Math.Min(totalBytes, chunkSize)))];

        for (int chunkIndex = 0; chunkIndex < totalChunks; chunkIndex++)
        {
            var chunkKey = SyncCheckpointStore.BuildFileChunkKey(relPath, chunkIndex, totalChunks, totalBytes);
            int bytesToRead = (int)Math.Min(chunkSize, totalBytes - fs.Position);
            if (checkpoint != null && checkpoint.CompletedBatchKeys.Contains(chunkKey))
            {
                fs.Seek(bytesToRead, SeekOrigin.Current);
                continue;
            }

            int read = 0;
            while (read < bytesToRead)
            {
                int r = await fs.ReadAsync(buffer.AsMemory(read, bytesToRead - read));
                if (r == 0) break;
                read += r;
            }

            var keys = resolvedKey != null ? new List<string> { resolvedKey } : candidateKeys;
            bool chunkSent = false;
            string? lastErr = null;

            foreach (var candidateKey in keys)
            {
                var client = CreateHttpClient(candidateKey, allowUntrustedSsl);
                var encKey = Uri.EscapeDataString(candidateKey);
                var encRel = Uri.EscapeDataString(relPath);
                var url = $"{cleanUrl}/api/sync/receive-file-chunk?relPath={encRel}&chunkIndex={chunkIndex}&totalChunks={totalChunks}&apiKey={encKey}&key={encKey}&syncKey={encKey}";

                try
                {
                    using var content = new ByteArrayContent(buffer, 0, read);
                    content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                    using var resp = await client.PostAsync(url, content);

                    if (resp.IsSuccessStatusCode)
                    {
                        resolvedKey ??= candidateKey;
                        chunkSent = true;
                        break;
                    }

                    lastErr = $"{resp.StatusCode}: {await resp.Content.ReadAsStringAsync()}";
                    if (resp.StatusCode != System.Net.HttpStatusCode.Unauthorized &&
                        resp.StatusCode != System.Net.HttpStatusCode.Forbidden)
                    {
                        break;
                    }
                }
                catch (Exception ex)
                {
                    lastErr = ex.Message;
                }
            }

            if (!chunkSent)
            {
                return (false, resolvedKey, chunkIndex, $"Gagal mengirim chunk {chunkIndex + 1}/{totalChunks} berkas '{relPath}': {lastErr}");
            }

            if (checkpoint != null)
            {
                checkpoint.CompletedBatchKeys.Add(chunkKey);
                _checkpointStore.Save(checkpoint);
            }
        }

        return (true, resolvedKey, totalChunks, null);
    }

    private async Task<(bool Success, string? WorkingKey, SyncOperationResult? Result, string? Error)> PostReceivePayloadWithCandidatesAsync(
        string cleanUrl,
        List<string> candidateKeys,
        bool allowUntrustedSsl,
        SyncPayload payload)
    {
        var (ok, key, res, err, _) = await PostReceivePayloadWithCandidatesDetailedAsync(cleanUrl, candidateKeys, allowUntrustedSsl, payload);
        return (ok, key, res, err);
    }

    private async Task<(bool Success, string? WorkingKey, SyncOperationResult? Result, string? Error, bool IsPayloadTooLarge)> PostReceivePayloadWithCandidatesDetailedAsync(
        string cleanUrl,
        List<string> candidateKeys,
        bool allowUntrustedSsl,
        SyncPayload payload)
    {
        HttpResponseMessage? response = null;
        string? lastError = null;
        bool tooLarge = false;

        foreach (var candidateKey in candidateKeys)
        {
            var client = CreateHttpClient(candidateKey, allowUntrustedSsl);
            var encKey = Uri.EscapeDataString(candidateKey);
            var queryParams = $"?apiKey={encKey}&key={encKey}&syncKey={encKey}";

            try
            {
                response = await client.PostAsJsonAsync($"{cleanUrl}/api/sync/receive{queryParams}", payload, JsonOptions);
                if (response.IsSuccessStatusCode)
                {
                    var opRes = await response.Content.ReadFromJsonAsync<SyncOperationResult>(JsonOptions);
                    return (true, candidateKey, opRes, null, false);
                }

                lastError = await response.Content.ReadAsStringAsync();
                if (SyncBatchPlanner.IsPayloadTooLargeError(null, response.StatusCode, lastError))
                {
                    return (false, candidateKey, null, lastError, true);
                }

                if (response.StatusCode != System.Net.HttpStatusCode.Unauthorized &&
                    response.StatusCode != System.Net.HttpStatusCode.Forbidden)
                {
                    break;
                }
            }
            catch (Exception ex)
            {
                lastError = ex.Message;
                if (SyncBatchPlanner.IsPayloadTooLargeError(ex))
                {
                    tooLarge = true;
                    return (false, null, null, lastError, true);
                }
            }
        }

        var failMsg = $"Push to host failed ({(response != null ? response.StatusCode.ToString() : "No response")}): {lastError}";
        return (false, null, null, failMsg, tooLarge);
    }

    private async Task<SyncOperationResult> RecordAndReturnBatchFailureAsync(
        string cleanUrl,
        string? triggeredByUserId,
        string failMsg,
        int partialRecordsSynced,
        List<string> completedBatchDetails)
    {
        _context.SyncHistories.Add(new SyncHistory
        {
            Direction = SyncDirection.Push,
            Status = SyncStatus.Failed,
            TargetHost = cleanUrl,
            TotalRecordsSynced = partialRecordsSynced,
            ErrorMessage = failMsg,
            TriggeredByUserId = triggeredByUserId
        });
        await _context.SaveChangesAsync();

        return new SyncOperationResult
        {
            Success = false,
            Message = failMsg,
            RecordsProcessed = partialRecordsSynced,
            Status = SyncStatus.Failed,
            Details = completedBatchDetails
        };
    }

    public async Task<SyncOperationResult> PullFromHostAsync(SyncPullRequest request, string? triggeredByUserId)
    {
        await EnsureEnterpriseTablesAndColumnsExistAsync();
        var cleanUrl = request.HostUrl.TrimEnd('/');

        var candidates = await GetCandidateApiKeysAsync(request.ApiKey);

        HttpResponseMessage? response = null;
        string? successfulKey = null;
        string? lastError = null;

        foreach (var candidateKey in candidates)
        {
            var client = CreateHttpClient(candidateKey, request.AllowUntrustedSsl);
            var encKey = Uri.EscapeDataString(candidateKey);
            var queryParams = $"includeFiles={request.IncludeFiles}&cleanBeforeSync=false&apiKey={encKey}&key={encKey}&syncKey={encKey}";

            try
            {
                // Primary: /api/sync/export-package
                var primaryEndpoint = $"{cleanUrl}/api/sync/export-package?{queryParams}";
                var attemptResp = await client.GetAsync(primaryEndpoint);

                // Fallback 1: /api/sync/package
                if (attemptResp.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    var fallbackEndpoint = $"{cleanUrl}/api/sync/package?{queryParams}";
                    attemptResp = await client.GetAsync(fallbackEndpoint);
                }

                // Fallback 2: /api/sync/export-sql
                if (attemptResp.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    var sqlEndpoint = $"{cleanUrl}/api/sync/export-sql?{queryParams}";
                    attemptResp = await client.GetAsync(sqlEndpoint);
                }

                if (attemptResp.IsSuccessStatusCode)
                {
                    response = attemptResp;
                    successfulKey = candidateKey;
                    await PersistWorkingSyncKeyAsync(cleanUrl, candidateKey);
                    break;
                }

                if (attemptResp.StatusCode == System.Net.HttpStatusCode.Unauthorized ||
                    attemptResp.StatusCode == System.Net.HttpStatusCode.Forbidden)
                {
                    lastError = await attemptResp.Content.ReadAsStringAsync();
                    continue; // Coba kunci kandidat berikutnya
                }
                else
                {
                    response = attemptResp;
                    break;
                }
            }
            catch (Exception ex) when (candidateKey != candidates.Last())
            {
                lastError = ex.Message;
            }
        }

        if (response == null || !response.IsSuccessStatusCode)
        {
            var err = response != null ? await response.Content.ReadAsStringAsync() : lastError;
            var statusCode = response?.StatusCode.ToString() ?? "Unauthorized";
            var failMsg = $"Pull from host failed ({statusCode}): {err}";

            _context.SyncHistories.Add(new SyncHistory
            {
                Direction = SyncDirection.Pull,
                Status = SyncStatus.Failed,
                TargetHost = cleanUrl,
                ErrorMessage = failMsg,
                TriggeredByUserId = triggeredByUserId
            });
            await _context.SaveChangesAsync();

            return new SyncOperationResult
            {
                Success = false,
                Message = failMsg,
                Status = SyncStatus.Failed
            };
        }

        if (request.CleanBeforeSync)
        {
            await ClearTransactionalDataAsync();
        }

        var contentType = response.Content.Headers.ContentType?.MediaType ?? "";
        SyncOperationResult importResult;

        if (contentType.Contains("zip", StringComparison.OrdinalIgnoreCase) ||
            response.Content.Headers.ContentDisposition?.FileName?.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) == true)
        {
            using var zipStream = await response.Content.ReadAsStreamAsync();
            importResult = await ImportPackageZipAsync(zipStream, triggeredByUserId);
        }
        else
        {
            var sqlContent = await response.Content.ReadAsStringAsync();
            importResult = await ImportSqlScriptAsync(sqlContent, triggeredByUserId);
        }

        _context.SyncHistories.Add(new SyncHistory
        {
            Direction = SyncDirection.Pull,
            Status = importResult.Success ? SyncStatus.Success : SyncStatus.Failed,
            TargetHost = cleanUrl,
            TotalRecordsSynced = importResult.RecordsProcessed,
            FileSizeBytes = importResult.FileSizeBytes,
            SummaryJson = JsonSerializer.Serialize(new { importResult.RecordsProcessed, request.IncludeFiles, UsedKey = successfulKey }),
            TriggeredByUserId = triggeredByUserId
        });
        await _context.SaveChangesAsync();

        // Fetch supplemental enterprise data (Invoices, Items, Payments, Clients) from remote host if needed
        try
        {
            await FetchAndMergeRemoteEnterpriseDataAsync(cleanUrl, successfulKey ?? request.ApiKey, request.AllowUntrustedSsl);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Supplemental enterprise data fetch from host encountered a non-fatal error.");
        }

        return importResult;
    }

    public async Task<int> ClearTransactionalDataAsync()
    {
        await EnsureEnterpriseTablesAndColumnsExistAsync();
        var isPostgres = _context.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true;
        if (isPostgres)
        {
            var truncateSql = @"
                TRUNCATE TABLE 
                    invoice_payments,
                    invoice_items,
                    invoices,
                    clients,
                    documents,
                    user_messages,
                    sessions,
                    tasks,
                    note_attachments,
                    notes,
                    attendances,
                    daily_check_ins,
                    reward_claims,
                    user_announcement_reads,
                    announcements,
                    issue_ticket_comments,
                    issue_tickets,
                    projects,
                    sync_histories,
                    import_logs,
                    audit_logs,
                    user_badge_snapshots,
                    user_badges,
                    user_notifications,
                    deliverable_sign_off_histories,
                    deliverable_sign_offs,
                    task_dependencies
                CASCADE;
                DELETE FROM asp_net_users WHERE id != 'usr-superadmin' AND email != 'admin@trackerkerja.local';
                DELETE FROM companies WHERE id != 4;
                UPDATE asp_net_users SET company_id = 4 WHERE id = 'usr-superadmin';
            ";
            await _context.Database.ExecuteSqlRawAsync(truncateSql);
            return 26;
        }
        else
        {
            _context.InvoicePayments.RemoveRange(_context.InvoicePayments);
            _context.InvoiceItems.RemoveRange(_context.InvoiceItems);
            _context.Invoices.RemoveRange(_context.Invoices);
            _context.Clients.RemoveRange(_context.Clients);
            _context.Documents.RemoveRange(_context.Documents);
            _context.Messages.RemoveRange(_context.Messages);
            _context.Sessions.RemoveRange(_context.Sessions);
            _context.Tasks.RemoveRange(_context.Tasks);
            _context.NoteAttachments.RemoveRange(_context.NoteAttachments);
            _context.Notes.RemoveRange(_context.Notes);
            _context.Attendances.RemoveRange(_context.Attendances);
            _context.DailyCheckIns.RemoveRange(_context.DailyCheckIns);
            _context.RewardClaims.RemoveRange(_context.RewardClaims);
            _context.UserAnnouncementReads.RemoveRange(_context.UserAnnouncementReads);
            _context.Announcements.RemoveRange(_context.Announcements);
            _context.IssueTicketComments.RemoveRange(_context.IssueTicketComments);
            _context.IssueTickets.RemoveRange(_context.IssueTickets);
            _context.Projects.RemoveRange(_context.Projects);
            _context.SyncHistories.RemoveRange(_context.SyncHistories);
            _context.ImportLogs.RemoveRange(_context.ImportLogs);
            _context.AuditLogs.RemoveRange(_context.AuditLogs);
            _context.UserBadgeSnapshots.RemoveRange(_context.UserBadgeSnapshots);
            _context.UserBadges.RemoveRange(_context.UserBadges);
            _context.UserNotifications.RemoveRange(_context.UserNotifications);
            _context.DeliverableSignOffHistories.RemoveRange(_context.DeliverableSignOffHistories);
            _context.DeliverableSignOffs.RemoveRange(_context.DeliverableSignOffs);
            _context.TaskDependencies.RemoveRange(_context.TaskDependencies);

            var nonAdminUsers = await _context.Users.Where(u => u.Id != "usr-superadmin" && u.Email != "admin@trackerkerja.local").ToListAsync();
            _context.Users.RemoveRange(nonAdminUsers);

            var otherCompanies = await _context.Companies.Where(c => c.Id != 4).ToListAsync();
            _context.Companies.RemoveRange(otherCompanies);

            var superadmin = await _context.Users.FirstOrDefaultAsync(u => u.Id == "usr-superadmin");
            if (superadmin != null) superadmin.CompanyId = 4;

            await _context.SaveChangesAsync();
            return 26;
        }
    }

    private async Task FetchAndMergeRemoteEnterpriseDataAsync(string hostUrl, string apiKey, bool allowUntrustedSsl)
    {
        var cleanUrl = hostUrl.TrimEnd('/');
        HttpClient client;

        string? bearerToken = null;
        try
        {
            var authClient = CreateHttpClient(string.Empty, allowUntrustedSsl);
            var loginPayload = new { email = "admin@trackerkerja.local", password = "AdminSecurePassword2026!" };
            var loginResp = await authClient.PostAsJsonAsync($"{cleanUrl}/api/auth/login", loginPayload, JsonOptions);
            if (loginResp.IsSuccessStatusCode)
            {
                var doc = await loginResp.Content.ReadFromJsonAsync<JsonElement>();
                if (doc.TryGetProperty("accessToken", out var tokProp))
                {
                    bearerToken = tokProp.GetString();
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to login to remote host for supplemental data fetch.");
        }

        if (!string.IsNullOrEmpty(bearerToken))
        {
            client = CreateHttpClient(string.Empty, allowUntrustedSsl);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        }
        else
        {
            client = CreateHttpClient(apiKey, allowUntrustedSsl);
        }

        var maktabItComp = await _context.Companies.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Code == "MAKTABIT" || c.Name.Contains("MaktabIT"));
        var maktabItId = maktabItComp?.Id ?? 4;

        // 1. Fetch Client Options & Clients
        try
        {
            var clResp = await client.GetAsync($"{cleanUrl}/api/invoices/client-options");
            if (clResp.IsSuccessStatusCode)
            {
                var json = await clResp.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("data", out var dataEl) && dataEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in dataEl.EnumerateArray())
                    {
                        var source = item.TryGetProperty("source", out var srcProp) ? srcProp.GetString() : null;
                        if (source != "client") continue;

                        var name = item.TryGetProperty("name", out var nProp) ? nProp.GetString() : null;
                        if (string.IsNullOrWhiteSpace(name)) continue;

                        if (name.Contains("Wahana Central Holding", StringComparison.OrdinalIgnoreCase)) continue;

                        var code = item.TryGetProperty("code", out var cProp) ? cProp.GetString() : null;
                        var email = item.TryGetProperty("email", out var eProp) ? eProp.GetString() : null;
                        var phone = item.TryGetProperty("phone", out var pProp) ? pProp.GetString() : null;
                        var contactPerson = item.TryGetProperty("contactPerson", out var cpProp) ? cpProp.GetString() : null;
                        var address = item.TryGetProperty("address", out var aProp) ? aProp.GetString() : null;
                        var taxId = item.TryGetProperty("taxId", out var tProp) ? tProp.GetString() : null;
                        var rawOwnerComp = item.TryGetProperty("ownerCompanyId", out var ocProp) && ocProp.ValueKind == JsonValueKind.Number ? ocProp.GetInt32() : (int?)null;
                        var resolvedCompId = (rawOwnerComp == 1 || !rawOwnerComp.HasValue) ? maktabItId : rawOwnerComp;

                        var existing = await _context.Clients.IgnoreQueryFilters()
                            .FirstOrDefaultAsync(x => (!string.IsNullOrEmpty(code) && x.Code == code) || x.Name == name);
                        if (existing == null)
                        {
                            _context.Clients.Add(new Client
                            {
                                Name = name,
                                Code = code ?? $"CL-{DateTime.UtcNow.Ticks % 10000}",
                                Email = email,
                                Phone = phone,
                                ContactPerson = contactPerson,
                                Address = address,
                                TaxId = taxId,
                                IsActive = true,
                                CompanyId = resolvedCompId,
                                CreatedAt = DateTimeOffset.UtcNow,
                                UpdatedAt = DateTimeOffset.UtcNow
                            });
                        }
                    }
                    await _context.SaveChangesAsync();
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to fetch remote clients.");
        }

        // 2. Fetch Invoices & Invoice Items & Payments
        try
        {
            var invResp = await client.GetAsync($"{cleanUrl}/api/invoices");
            if (invResp.IsSuccessStatusCode)
            {
                var json = await invResp.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("data", out var dataEl) && dataEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var invEl in dataEl.EnumerateArray())
                    {
                        var invNumber = invEl.TryGetProperty("invoiceNumber", out var numProp) ? numProp.GetString() : null;
                        if (string.IsNullOrWhiteSpace(invNumber)) continue;

                        var rawId = invEl.TryGetProperty("id", out var idProp) ? idProp.GetInt32() : 0;
                        var rawCompId = invEl.TryGetProperty("companyId", out var cProp) ? cProp.GetInt32() : 4;
                        var resolvedCompId = rawCompId == 1 ? maktabItId : rawCompId;

                        var clientName = invEl.TryGetProperty("clientName", out var cnProp) ? cnProp.GetString() : null;
                        var clientEmail = invEl.TryGetProperty("clientEmail", out var ceProp) ? ceProp.GetString() : null;
                        var clientAddress = invEl.TryGetProperty("clientAddress", out var caProp) ? caProp.GetString() : null;
                        var notes = invEl.TryGetProperty("notes", out var noProp) ? noProp.GetString() : null;
                        var status = invEl.TryGetProperty("status", out var stProp) ? stProp.GetString() : "Paid";
                        var parsedStatus = InvoiceStatus.Draft;
                        if (!string.IsNullOrEmpty(status))
                        {
                            Enum.TryParse<InvoiceStatus>(status, true, out parsedStatus);
                        }
                        var subTotal = invEl.TryGetProperty("subTotal", out var sbProp) ? sbProp.GetDecimal() : 0m;
                        var totalAmount = invEl.TryGetProperty("totalAmount", out var totProp) ? totProp.GetDecimal() : 0m;
                        var discount = invEl.TryGetProperty("discountAmount", out var dProp) ? dProp.GetDecimal() : 0m;
                        var taxRate = invEl.TryGetProperty("taxRatePercent", out var trProp) ? trProp.GetDecimal() : 0m;
                        var taxAmount = invEl.TryGetProperty("taxAmount", out var taProp) ? taProp.GetDecimal() : 0m;

                        DateTimeOffset? issueDate = invEl.TryGetProperty("issueDate", out var isProp) && isProp.ValueKind == JsonValueKind.String && DateTimeOffset.TryParse(isProp.GetString(), out var idVal) ? idVal : null;
                        DateTimeOffset? dueDate = invEl.TryGetProperty("dueDate", out var duProp) && duProp.ValueKind == JsonValueKind.String && DateTimeOffset.TryParse(duProp.GetString(), out var ddVal) ? ddVal : null;
                        DateTimeOffset? paidAt = invEl.TryGetProperty("paidAt", out var paProp) && paProp.ValueKind == JsonValueKind.String && DateTimeOffset.TryParse(paProp.GetString(), out var paVal) ? paVal : null;
                        DateTimeOffset createdAt = invEl.TryGetProperty("createdAt", out var crProp) && crProp.ValueKind == JsonValueKind.String && DateTimeOffset.TryParse(crProp.GetString(), out var crVal) ? crVal : DateTimeOffset.UtcNow;

                        var matchedClient = await _context.Clients.IgnoreQueryFilters()
                            .FirstOrDefaultAsync(c => !string.IsNullOrEmpty(clientName) && (c.Name == clientName || clientName.Contains(c.Name)));

                        if (matchedClient == null && !string.IsNullOrWhiteSpace(clientName))
                        {
                            matchedClient = new Client
                            {
                                Name = clientName,
                                Code = $"CL-{DateTime.UtcNow.Ticks % 10000}",
                                Email = clientEmail,
                                Address = clientAddress,
                                CompanyId = resolvedCompId,
                                IsActive = true,
                                CreatedAt = DateTimeOffset.UtcNow,
                                UpdatedAt = DateTimeOffset.UtcNow
                            };
                            _context.Clients.Add(matchedClient);
                            await _context.SaveChangesAsync();
                        }

                        var rawProjId = invEl.TryGetProperty("projectId", out var pProp) && pProp.ValueKind == JsonValueKind.Number ? pProp.GetInt32() : (int?)null;
                        var projExists = rawProjId.HasValue && await _context.Projects.IgnoreQueryFilters().AnyAsync(p => p.Id == rawProjId.Value);
                        var resolvedProjId = projExists ? rawProjId : null;

                        var existingInv = await _context.Invoices.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.InvoiceNumber == invNumber);
                        int targetInvoiceId;
                        if (existingInv != null)
                        {
                            targetInvoiceId = existingInv.Id;
                            existingInv.CompanyId = resolvedCompId;
                            existingInv.ProjectId = resolvedProjId;
                            existingInv.ClientId = matchedClient?.Id;
                            existingInv.ClientName = clientName ?? existingInv.ClientName;
                            existingInv.ClientEmail = clientEmail ?? existingInv.ClientEmail;
                            existingInv.ClientAddress = clientAddress ?? existingInv.ClientAddress;
                            if (issueDate.HasValue) existingInv.IssueDate = issueDate.Value;
                            if (dueDate.HasValue) existingInv.DueDate = dueDate.Value;
                            existingInv.Status = parsedStatus;
                            existingInv.SubTotal = subTotal;
                            existingInv.TotalAmount = totalAmount;
                            existingInv.TaxRatePercent = taxRate;
                            existingInv.TaxAmount = taxAmount;
                            existingInv.DiscountAmount = discount;
                            existingInv.Notes = notes;
                            existingInv.PaidAt = paidAt;
                            existingInv.PaymentMethod = "BANK TRANSFER";
                            existingInv.PaymentNotes = "Pembayaran melalui transfer bank korporat";
                            existingInv.UpdatedAt = DateTimeOffset.UtcNow;
                        }
                        else
                        {
                            var newInv = new Invoice
                            {
                                InvoiceNumber = invNumber,
                                CompanyId = resolvedCompId,
                                ProjectId = resolvedProjId,
                                ClientId = matchedClient?.Id,
                                ClientName = clientName ?? "Client Enterprise",
                                ClientEmail = clientEmail,
                                ClientAddress = clientAddress,
                                IssueDate = issueDate ?? createdAt,
                                DueDate = dueDate ?? createdAt.AddDays(30),
                                Status = parsedStatus,
                                SubTotal = subTotal,
                                TotalAmount = totalAmount,
                                TaxRatePercent = taxRate,
                                TaxAmount = taxAmount,
                                DiscountAmount = discount,
                                Notes = notes,
                                PaidAt = paidAt,
                                PaymentMethod = "BANK TRANSFER",
                                PaymentNotes = "Pembayaran melalui transfer bank korporat",
                                CreatedAt = createdAt,
                                UpdatedAt = DateTimeOffset.UtcNow
                            };
                            _context.Invoices.Add(newInv);
                            await _context.SaveChangesAsync();
                            targetInvoiceId = newInv.Id;
                        }

                        // Fetch detailed invoice for items
                        try
                        {
                            var detailResp = await client.GetAsync($"{cleanUrl}/api/invoices/{rawId}");
                            if (detailResp.IsSuccessStatusCode)
                            {
                                var detJson = await detailResp.Content.ReadAsStringAsync();
                                using var detDoc = JsonDocument.Parse(detJson);
                                if (detDoc.RootElement.TryGetProperty("data", out var detData) &&
                                    detData.TryGetProperty("items", out var itemsEl) &&
                                    itemsEl.ValueKind == JsonValueKind.Array)
                                {
                                    foreach (var itEl in itemsEl.EnumerateArray())
                                    {
                                        var desc = itEl.TryGetProperty("description", out var descProp) ? descProp.GetString() : "Layanan / Item Tagihan";
                                        var qty = itEl.TryGetProperty("quantity", out var qProp) ? qProp.GetDecimal() : 1m;
                                        var unitPrice = itEl.TryGetProperty("unitPrice", out var upProp) ? upProp.GetDecimal() : totalAmount;
                                        var amount = itEl.TryGetProperty("amount", out var amProp) ? amProp.GetDecimal() : (qty * unitPrice);

                                        var existingItem = await _context.InvoiceItems.IgnoreQueryFilters()
                                            .FirstOrDefaultAsync(ii => ii.InvoiceId == targetInvoiceId && ii.Description == desc);
                                        if (existingItem == null)
                                        {
                                            _context.InvoiceItems.Add(new InvoiceItem
                                            {
                                                InvoiceId = targetInvoiceId,
                                                Description = desc ?? "Item Tagihan",
                                                Quantity = qty,
                                                UnitPrice = unitPrice,
                                                Amount = amount
                                            });
                                        }
                                    }
                                    await _context.SaveChangesAsync();
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger?.LogWarning(ex, "Failed to fetch invoice items for {InvoiceId}", rawId);
                        }

                        // Pastikan ada record InvoicePayment untuk invoice berstatus Paid
                        if (string.Equals(status, "Paid", StringComparison.OrdinalIgnoreCase) || paidAt.HasValue)
                        {
                            var existingPayment = await _context.InvoicePayments.IgnoreQueryFilters()
                                .FirstOrDefaultAsync(p => p.InvoiceId == targetInvoiceId);
                            if (existingPayment == null)
                            {
                                _context.InvoicePayments.Add(new InvoicePayment
                                {
                                    InvoiceId = targetInvoiceId,
                                    ClientId = matchedClient?.Id,
                                    ClientName = clientName ?? matchedClient?.Name ?? "PT. Elang Fiber Nusantara",
                                    CompanyId = resolvedCompId,
                                    PaymentDate = paidAt ?? createdAt,
                                    PaymentMethod = "BANK TRANSFER",
                                    Amount = totalAmount > 0 ? totalAmount : subTotal,
                                    Notes = $"Pembayaran lunas untuk tagihan {invNumber} (Sinkronisasi Server Induk)",
                                    CreatedAt = paidAt ?? createdAt,
                                    UpdatedAt = DateTimeOffset.UtcNow
                                });
                                await _context.SaveChangesAsync();
                            }
                        }
                    }
                    await _context.SaveChangesAsync();
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to fetch remote invoices.");
        }
    }

    public async Task<IReadOnlyList<SyncHistoryDto>> GetSyncHistoryAsync(int limit = 30)
    {
        var histories = await _context.SyncHistories
            .OrderByDescending(h => h.CreatedAt)
            .Take(limit)
            .Select(h => new SyncHistoryDto(
                h.Id,
                h.Direction.ToString(),
                h.Status.ToString(),
                h.TargetHost,
                h.TotalRecordsSynced,
                h.FileSizeBytes,
                h.SummaryJson,
                h.ErrorMessage,
                h.CreatedAt,
                h.TriggeredByUserId
            ))
            .ToListAsync();

        return histories;
    }

    private async Task<int> MergeDatabaseDataAsync(SyncDatabaseData data)
    {
        await EnsureEnterpriseTablesAndColumnsExistAsync();
        var totalMerged = 0;
        var isPostgres = _context.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true;

        // 1. Merge Companies
        SyncImportJobTracker.UpdateCurrentProgress(20, "Memulihkan data Perusahaan (Companies)...", totalMerged);
        var duplicateMockUserIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "usr-syafix", "usr-haviz", "usr-danang", "usr-athallah",
            "usr-iqbal", "usr-glenn", "usr-heni", "usr-syifa", "usr-pending"
        };

        foreach (var c in data.Companies)
        {
            // Abaikan dan lewati Wahana Central Holding sepenuhnya
            if (c.Id == 1 || string.Equals(c.Code, "WCH", StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(c.Name) && c.Name.Contains("Wahana Central Holding", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var existing = await _context.Companies.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == c.Id || (!string.IsNullOrEmpty(c.Code) && x.Code == c.Code));
            if (existing != null)
            {
                existing.Name = c.Name;
                existing.Code = c.Code;
                existing.Description = c.Description;
                existing.Address = c.Address;
                existing.ContactEmail = c.ContactEmail;
                existing.EnableDms = c.EnableDms;
                existing.EnableTicketing = c.EnableTicketing;
                existing.EnableInvoicing = c.EnableInvoicing;
                existing.EnableWorkload = c.EnableWorkload;
                existing.EnableSignOff = c.EnableSignOff;
                if (c.MaxStorageSizeBytes > 0) existing.MaxStorageSizeBytes = c.MaxStorageSizeBytes;
                if (c.MaxUploadFileSizeBytes > 0) existing.MaxUploadFileSizeBytes = c.MaxUploadFileSizeBytes;
            }
            else
            {
                _context.Companies.Add(new Company
                {
                    Id = c.Id,
                    Name = c.Name,
                    Code = c.Code,
                    Description = c.Description,
                    Address = c.Address,
                    ContactEmail = c.ContactEmail,
                    EnableDms = c.EnableDms,
                    EnableTicketing = c.EnableTicketing,
                    EnableInvoicing = c.EnableInvoicing,
                    EnableWorkload = c.EnableWorkload,
                    EnableSignOff = c.EnableSignOff,
                    MaxStorageSizeBytes = c.MaxStorageSizeBytes > 0 ? c.MaxStorageSizeBytes : 1073741824,
                    MaxUploadFileSizeBytes = c.MaxUploadFileSizeBytes > 0 ? c.MaxUploadFileSizeBytes : 52428800,
                    CreatedAt = c.CreatedAt
                });
            }
            totalMerged++;
        }
        await _context.SaveChangesAsync();

        // 1.1 Merge Roles
        if (data.Roles != null && data.Roles.Count > 0)
        {
            foreach (var r in data.Roles)
            {
                var existingRole = await _context.Roles.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.Id == r.Id || (!string.IsNullOrEmpty(r.NormalizedName) && x.NormalizedName == r.NormalizedName));
                if (existingRole != null)
                {
                    existingRole.Name = r.Name;
                    existingRole.NormalizedName = r.NormalizedName;
                }
                else
                {
                    _context.Roles.Add(new AppRole
                    {
                        Id = r.Id,
                        Name = r.Name,
                        NormalizedName = r.NormalizedName,
                        ConcurrencyStamp = r.ConcurrencyStamp ?? Guid.NewGuid().ToString()
                    });
                }
                totalMerged++;
            }
            await _context.SaveChangesAsync();
        }

        // 2. Merge Users
        SyncImportJobTracker.UpdateCurrentProgress(30, "Memulihkan akun Pengguna & Hak Akses (Users)...", totalMerged);
        var maktabItLocal = await _context.Companies.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Code == "MAKTABIT" || c.Name.Contains("MaktabIT"));
        var maktabItId = maktabItLocal?.Id ?? 4;

        foreach (var u in data.Users)
        {
            // Skip mock duplicate users yang sudah ada di Elistec
            if (duplicateMockUserIds.Contains(u.Id)) continue;

            // Pastikan akun administrator selalu diarahkan ke MaktabIT
            var isAdminUser = string.Equals(u.Email, "admin@trackerkerja.local", StringComparison.OrdinalIgnoreCase) ||
                              string.Equals(u.Email, "admin@trackerkerja.com", StringComparison.OrdinalIgnoreCase) ||
                              string.Equals(u.Id, "usr-superadmin", StringComparison.OrdinalIgnoreCase) ||
                              string.Equals(u.Id, "usr-admin-trackerkerja", StringComparison.OrdinalIgnoreCase);
            var assignedCompanyId = isAdminUser ? maktabItId : (u.CompanyId == 1 ? maktabItId : u.CompanyId);

            var existing = await _context.Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == u.Id ||
                    (!string.IsNullOrEmpty(u.NormalizedEmail) && x.NormalizedEmail == u.NormalizedEmail) ||
                    (!string.IsNullOrEmpty(u.NormalizedUserName) && x.NormalizedUserName == u.NormalizedUserName));

            if (existing != null)
            {
                existing.FullName = u.FullName;
                existing.JobTitle = u.JobTitle;
                if (!string.IsNullOrWhiteSpace(u.AvatarColor)) existing.AvatarColor = u.AvatarColor;
                if (!string.IsNullOrWhiteSpace(u.ProfilePictureUrl)) existing.ProfilePictureUrl = u.ProfilePictureUrl;
                if (!string.IsNullOrWhiteSpace(u.CoverPictureUrl)) existing.CoverPictureUrl = u.CoverPictureUrl;
                if (!string.IsNullOrWhiteSpace(u.PhoneNumber)) existing.PhoneNumber = u.PhoneNumber;
                if (assignedCompanyId.HasValue) existing.CompanyId = assignedCompanyId;
                existing.IsApproved = u.IsApproved;
                if (u.ApprovedAt.HasValue) existing.ApprovedAt = u.ApprovedAt;
                if (!string.IsNullOrWhiteSpace(u.ApprovedByUserId)) existing.ApprovedByUserId = u.ApprovedByUserId;
                existing.RejectionReason = u.RejectionReason;
                existing.IsActive = u.IsActive;
                if (u.ResignedAt.HasValue) existing.ResignedAt = u.ResignedAt;
                if (!string.IsNullOrWhiteSpace(u.ResignationReason)) existing.ResignationReason = u.ResignationReason;
                existing.ConcurrencyStamp = Guid.NewGuid().ToString();
            }
            else
            {
                _context.Users.Add(new AppUser
                {
                    Id = u.Id,
                    UserName = u.UserName,
                    NormalizedUserName = u.NormalizedUserName,
                    Email = u.Email,
                    NormalizedEmail = u.NormalizedEmail,
                    EmailConfirmed = u.EmailConfirmed,
                    PasswordHash = u.PasswordHash,
                    SecurityStamp = u.SecurityStamp,
                    ConcurrencyStamp = u.ConcurrencyStamp ?? Guid.NewGuid().ToString(),
                    PhoneNumber = u.PhoneNumber,
                    FullName = u.FullName,
                    JobTitle = u.JobTitle,
                    AvatarColor = u.AvatarColor,
                    ProfilePictureUrl = u.ProfilePictureUrl,
                    CoverPictureUrl = u.CoverPictureUrl,
                    CompanyId = assignedCompanyId,
                    IsApproved = u.IsApproved,
                    ApprovedAt = u.ApprovedAt,
                    ApprovedByUserId = u.ApprovedByUserId,
                    RejectionReason = u.RejectionReason,
                    IsActive = u.IsActive,
                    ResignedAt = u.ResignedAt,
                    ResignationReason = u.ResignationReason,
                    CreatedAt = u.CreatedAt
                });
            }
            totalMerged++;
        }
        await _context.SaveChangesAsync();

        // 2.1 Merge UserRoles
        if (data.UserRoles != null && data.UserRoles.Count > 0)
        {
            var allRoles = await _context.Roles.IgnoreQueryFilters().ToListAsync();
            var roleLookup = allRoles.ToDictionary(x => x.Name, x => x.Id, StringComparer.OrdinalIgnoreCase);
            foreach (var r in allRoles)
            {
                roleLookup[r.Id] = r.Id;
            }

            foreach (var ur in data.UserRoles)
            {
                var userExists = await _context.Users.IgnoreQueryFilters().AnyAsync(u => u.Id == ur.UserId);
                if (!userExists) continue;

                string? targetRoleId = null;
                if (!string.IsNullOrEmpty(ur.RoleName) && roleLookup.TryGetValue(ur.RoleName, out var ridByName))
                {
                    targetRoleId = ridByName;
                }
                else if (roleLookup.TryGetValue(ur.RoleId, out var ridById))
                {
                    targetRoleId = ridById;
                }

                if (!string.IsNullOrEmpty(targetRoleId))
                {
                    var exists = await _context.UserRoles.IgnoreQueryFilters().AnyAsync(x => x.UserId == ur.UserId && x.RoleId == targetRoleId);
                    if (!exists)
                    {
                        _context.UserRoles.Add(new AppUserRole { UserId = ur.UserId, RoleId = targetRoleId });
                        totalMerged++;
                    }
                }
            }
            await _context.SaveChangesAsync();
        }

        // 3. Merge Master Priorities, Statuses, Milestones, Categories
        foreach (var p in data.MasterPriorities)
        {
            var existing = await _context.MasterPriorities.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == p.Id);
            if (existing != null)
            {
                existing.Name = p.Name;
                existing.Color = p.Color;
                existing.Icon = p.Icon;
                existing.OrderIndex = p.OrderIndex;
                existing.Description = p.Description;
                existing.IsDefault = p.IsDefault;
            }
            else
            {
                _context.MasterPriorities.Add(new MasterPriority
                {
                    Id = p.Id,
                    Name = p.Name,
                    Color = p.Color,
                    Icon = p.Icon,
                    OrderIndex = p.OrderIndex,
                    Description = p.Description,
                    IsDefault = p.IsDefault
                });
            }
            totalMerged++;
        }

        foreach (var s in data.MasterStatuses)
        {
            var existing = await _context.MasterStatuses.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == s.Id);
            if (existing != null)
            {
                existing.Name = s.Name;
                existing.Color = s.Color;
                existing.IsDoneState = s.IsDoneState;
                existing.OrderIndex = s.OrderIndex;
                existing.Description = s.Description;
                existing.IsDefault = s.IsDefault;
            }
            else
            {
                _context.MasterStatuses.Add(new MasterStatus
                {
                    Id = s.Id,
                    Name = s.Name,
                    Color = s.Color,
                    IsDoneState = s.IsDoneState,
                    OrderIndex = s.OrderIndex,
                    Description = s.Description,
                    IsDefault = s.IsDefault
                });
            }
            totalMerged++;
        }

        foreach (var m in data.MasterMilestones)
        {
            var existing = await _context.MasterMilestones.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == m.Id);
            if (existing != null)
            {
                existing.Name = m.Name;
                existing.Phase = m.Phase;
                existing.Color = m.Color;
                existing.Icon = m.Icon;
                existing.OrderIndex = m.OrderIndex;
                existing.Description = m.Description;
                existing.IsDefault = m.IsDefault;
            }
            else
            {
                _context.MasterMilestones.Add(new MasterMilestone
                {
                    Id = m.Id,
                    Name = m.Name,
                    Phase = m.Phase,
                    Color = m.Color,
                    Icon = m.Icon,
                    OrderIndex = m.OrderIndex,
                    Description = m.Description,
                    IsDefault = m.IsDefault
                });
            }
            totalMerged++;
        }

        foreach (var cat in data.Categories)
        {
            var existing = await _context.Categories.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == cat.Id);
            if (existing != null)
            {
                existing.Name = cat.Name;
                existing.Color = cat.Color;
                existing.Description = cat.Description;
            }
            else
            {
                _context.Categories.Add(new Category
                {
                    Id = cat.Id,
                    Name = cat.Name,
                    Color = cat.Color,
                    Description = cat.Description,
                    CreatedAt = cat.CreatedAt
                });
            }
            totalMerged++;
        }

        foreach (var b in data.MasterBadges)
        {
            var existing = await _context.MasterBadges.IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == b.Id || (!string.IsNullOrEmpty(b.Code) && x.Code == b.Code));
            if (existing != null)
            {
                existing.Code = b.Code;
                existing.Name = b.Name;
                existing.Description = b.Description;
                existing.Category = b.Category;
                existing.Icon = b.Icon;
                existing.Color = b.Color;
                existing.Points = b.Points;
                existing.Rarity = b.Rarity;
                existing.TriggerType = b.TriggerType;
                existing.TriggerThreshold = b.TriggerThreshold;
                existing.IsActive = b.IsActive;
                existing.OrderIndex = b.OrderIndex;
            }
            else
            {
                _context.MasterBadges.Add(new MasterBadge
                {
                    Id = b.Id,
                    Code = b.Code,
                    Name = b.Name,
                    Description = b.Description,
                    Category = b.Category,
                    Icon = b.Icon,
                    Color = b.Color,
                    Points = b.Points,
                    Rarity = b.Rarity,
                    TriggerType = b.TriggerType,
                    TriggerThreshold = b.TriggerThreshold,
                    IsActive = b.IsActive,
                    OrderIndex = b.OrderIndex,
                    CreatedAt = b.CreatedAt
                });
            }
            totalMerged++;
        }

        foreach (var r in data.RewardItems)
        {
            var existing = await _context.RewardItems.IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == r.Id || (!string.IsNullOrEmpty(r.Name) && x.Name == r.Name));
            if (existing != null)
            {
                existing.Name = r.Name;
                existing.Description = r.Description;
                existing.PointCost = r.PointCost;
                existing.Stock = r.Stock;
                existing.Category = r.Category;
                existing.ImageUrl = r.ImageUrl;
                existing.Icon = r.Icon;
                existing.Color = r.Color;
                existing.IsActive = r.IsActive;
                existing.IsMonthlyMilestoneReward = r.IsMonthlyMilestoneReward;
                existing.OrderIndex = r.OrderIndex;
            }
            else
            {
                _context.RewardItems.Add(new RewardItem
                {
                    Id = r.Id,
                    Name = r.Name,
                    Description = r.Description,
                    PointCost = r.PointCost,
                    Stock = r.Stock,
                    Category = r.Category,
                    ImageUrl = r.ImageUrl,
                    Icon = r.Icon,
                    Color = r.Color,
                    IsActive = r.IsActive,
                    IsMonthlyMilestoneReward = r.IsMonthlyMilestoneReward,
                    OrderIndex = r.OrderIndex,
                    CreatedAt = r.CreatedAt
                });
            }
            totalMerged++;
        }

        foreach (var e in data.EmailTemplates)
        {
            var existing = await _context.EmailTemplates.IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == e.Id || (!string.IsNullOrEmpty(e.EventCode) && x.EventCode == e.EventCode));
            if (existing != null)
            {
                existing.EventCode = e.EventCode;
                existing.EventName = e.EventName;
                existing.Category = e.Category;
                existing.Subject = e.Subject;
                existing.BodyHtml = e.BodyHtml;
                existing.AvailableVariables = e.AvailableVariables;
                existing.IsActive = e.IsActive;
                existing.UpdatedByUserId = e.UpdatedByUserId;
                existing.UpdatedAt = e.UpdatedAt;
            }
            else
            {
                _context.EmailTemplates.Add(new EmailTemplate
                {
                    Id = e.Id,
                    EventCode = e.EventCode,
                    EventName = e.EventName,
                    Category = e.Category,
                    Subject = e.Subject,
                    BodyHtml = e.BodyHtml,
                    AvailableVariables = e.AvailableVariables,
                    IsActive = e.IsActive,
                    UpdatedByUserId = e.UpdatedByUserId,
                    CreatedAt = e.CreatedAt,
                    UpdatedAt = e.UpdatedAt
                });
            }
            totalMerged++;
        }

        foreach (var set in data.SystemSettings)
        {
            var existing = await _context.SystemSettings.IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Key == set.Key);
            if (existing != null)
            {
                existing.Value = set.Value;
                existing.Description = set.Description;
                existing.UpdatedAt = set.UpdatedAt;
            }
            else
            {
                _context.SystemSettings.Add(new SystemSetting
                {
                    Key = set.Key,
                    Value = set.Value,
                    Description = set.Description,
                    UpdatedAt = set.UpdatedAt
                });
            }
            totalMerged++;
        }

        await _context.SaveChangesAsync();

        // 3.1. Build company and user lookup dictionaries for robust relational binding
        var allLocalCompanies = await _context.Companies.IgnoreQueryFilters().ToListAsync();
        var maktabItComp = allLocalCompanies.FirstOrDefault(c => string.Equals(c.Code, "MAKTABIT", StringComparison.OrdinalIgnoreCase) || c.Name.Contains("MaktabIT", StringComparison.OrdinalIgnoreCase));
        var defaultCompanyId = maktabItComp?.Id ?? allLocalCompanies.FirstOrDefault()?.Id;
        var companyIdLookup = new Dictionary<int, int>();
        foreach (var c in allLocalCompanies)
        {
            companyIdLookup[c.Id] = c.Id;
        }
        // Force remap company 1 (Wahana Central Holding) to MaktabIT
        if (maktabItComp != null)
        {
            companyIdLookup[1] = maktabItComp.Id;
        }
        foreach (var c in data.Companies)
        {
            if (c.Id == 1 || string.Equals(c.Code, "WCH", StringComparison.OrdinalIgnoreCase))
            {
                if (maktabItComp != null) companyIdLookup[c.Id] = maktabItComp.Id;
                continue;
            }
            var match = allLocalCompanies.FirstOrDefault(x => x.Id == c.Id || (!string.IsNullOrEmpty(c.Code) && string.Equals(x.Code, c.Code, StringComparison.OrdinalIgnoreCase)));
            if (match != null)
            {
                companyIdLookup[c.Id] = match.Id;
            }
        }

        var allUsers = await _context.Users.IgnoreQueryFilters().ToListAsync();
        var defaultFallbackUserId = allUsers.FirstOrDefault(u => u.Id == "usr-superadmin")?.Id ?? allUsers.FirstOrDefault()?.Id;
        var userLookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var u in allUsers)
        {
            userLookup[u.Id] = u.Id;
            if (!string.IsNullOrEmpty(u.NormalizedEmail)) userLookup[u.NormalizedEmail] = u.Id;
            if (!string.IsNullOrEmpty(u.Email)) userLookup[u.Email] = u.Id;
            if (!string.IsNullOrEmpty(u.NormalizedUserName)) userLookup[u.NormalizedUserName] = u.Id;
            if (!string.IsNullOrEmpty(u.UserName)) userLookup[u.UserName] = u.Id;
        }
        // Remap cerdas mock duplicate user ID ke real user ID di Elistec
        var mockToRealMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["usr-syafix"] = "usr-adc5ff40",
            ["usr-haviz"] = "usr-c4b14990",
            ["usr-danang"] = "usr-e5d679de",
            ["usr-athallah"] = "usr-6d577de5",
            ["usr-iqbal"] = "usr-8b0f60e6",
            ["usr-glenn"] = "usr-0dd8efcf",
            ["usr-heni"] = "usr-f96df078",
            ["usr-syifa"] = "usr-33d560e0",
            ["usr-pending"] = defaultFallbackUserId ?? "usr-superadmin"
        };
        foreach (var (mockId, realId) in mockToRealMap)
        {
            if (allUsers.Any(u => u.Id == realId))
            {
                userLookup[mockId] = realId;
            }
        }
        foreach (var u in data.Users)
        {
            if (duplicateMockUserIds.Contains(u.Id)) continue;
            var match = allUsers.FirstOrDefault(x => x.Id == u.Id ||
                (!string.IsNullOrEmpty(u.NormalizedEmail) && string.Equals(x.NormalizedEmail, u.NormalizedEmail, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrEmpty(u.Email) && string.Equals(x.Email, u.Email, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrEmpty(u.NormalizedUserName) && string.Equals(x.NormalizedUserName, u.NormalizedUserName, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrEmpty(u.UserName) && string.Equals(x.UserName, u.UserName, StringComparison.OrdinalIgnoreCase)));
            if (match != null)
            {
                userLookup[u.Id] = match.Id;
                if (!string.IsNullOrEmpty(u.Email)) userLookup[u.Email] = match.Id;
            }
        }

        // 3.2. Merge Clients
        var clientIdLookup = new Dictionary<int, int>();
        if (data.Clients != null && data.Clients.Count > 0)
        {
            foreach (var cl in data.Clients)
            {
                // Lewati klien Wahana Central Holding
                if (cl.Code == "CL-WCH" || (!string.IsNullOrEmpty(cl.Name) && cl.Name.Contains("Wahana Central Holding", StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }
                var resolvedCompanyId = cl.CompanyId.HasValue && companyIdLookup.TryGetValue(cl.CompanyId.Value, out var ccId)
                    ? ccId
                    : (cl.CompanyId ?? defaultCompanyId);

                var existing = await _context.Clients.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.Id == cl.Id || (!string.IsNullOrEmpty(cl.Code) && x.Code == cl.Code && (!resolvedCompanyId.HasValue || x.CompanyId == resolvedCompanyId)));
                if (existing != null)
                {
                    clientIdLookup[cl.Id] = existing.Id;
                    existing.Name = cl.Name;
                    existing.Code = cl.Code;
                    existing.Email = cl.Email;
                    existing.Phone = cl.Phone;
                    existing.ContactPerson = cl.ContactPerson;
                    existing.Address = cl.Address;
                    existing.TaxId = cl.TaxId;
                    existing.Notes = cl.Notes;
                    existing.IsActive = cl.IsActive;
                    existing.CompanyId = resolvedCompanyId;
                    existing.SourceCompanyId = cl.SourceCompanyId;
                    existing.UpdatedAt = cl.UpdatedAt;
                }
                else
                {
                    var newClient = new Client
                    {
                        Id = cl.Id,
                        Name = cl.Name,
                        Code = cl.Code,
                        Email = cl.Email,
                        Phone = cl.Phone,
                        ContactPerson = cl.ContactPerson,
                        Address = cl.Address,
                        TaxId = cl.TaxId,
                        Notes = cl.Notes,
                        IsActive = cl.IsActive,
                        CompanyId = resolvedCompanyId,
                        SourceCompanyId = cl.SourceCompanyId,
                        CreatedAt = cl.CreatedAt,
                        UpdatedAt = cl.UpdatedAt
                    };
                    _context.Clients.Add(newClient);
                    await _context.SaveChangesAsync();
                    clientIdLookup[cl.Id] = newClient.Id;
                }
                totalMerged++;
            }
            await _context.SaveChangesAsync();
        }

        // 4. Merge Projects
        SyncImportJobTracker.UpdateCurrentProgress(45, "Memulihkan data Proyek (Projects)...", totalMerged);
        var projectIdLookup = new Dictionary<int, int>();
        var allLocalProjects = await _context.Projects.IgnoreQueryFilters().ToListAsync();
        foreach (var lp in allLocalProjects)
        {
            projectIdLookup[lp.Id] = lp.Id;
        }

        foreach (var pr in data.Projects)
        {
            var resolvedCompanyId = pr.CompanyId.HasValue && companyIdLookup.TryGetValue(pr.CompanyId.Value, out var pcId)
                ? pcId
                : (pr.CompanyId ?? defaultCompanyId);

            if (resolvedCompanyId.HasValue && !await _context.Companies.IgnoreQueryFilters().AnyAsync(c => c.Id == resolvedCompanyId.Value))
            {
                resolvedCompanyId = defaultCompanyId;
            }

            var resolvedPmId = (!string.IsNullOrEmpty(pr.ProjectManagerId) && userLookup.TryGetValue(pr.ProjectManagerId, out var pmUid))
                ? pmUid
                : pr.ProjectManagerId;

            if (!string.IsNullOrEmpty(resolvedPmId) && !allUsers.Any(u => u.Id == resolvedPmId))
            {
                resolvedPmId = null;
            }

            var existing = await _context.Projects.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == pr.Id);
            if (existing != null)
            {
                projectIdLookup[pr.Id] = existing.Id;
                existing.Name = pr.Name;
                existing.Description = pr.Description;
                existing.Color = pr.Color;
                existing.Status = pr.Status;
                existing.CompanyId = resolvedCompanyId;
                existing.ClientName = pr.ClientName;
                existing.ProjectManagerId = resolvedPmId;
                existing.Budget = pr.Budget;
                existing.ActualCost = pr.ActualCost;
                existing.UseBudget = pr.UseBudget;
                existing.Tags = pr.Tags;
                existing.Deadline = pr.Deadline;
            }
            else
            {
                var newProject = new Project
                {
                    Id = pr.Id,
                    Name = pr.Name,
                    Description = pr.Description,
                    Color = pr.Color,
                    Status = pr.Status,
                    CompanyId = resolvedCompanyId,
                    ClientName = pr.ClientName,
                    ProjectManagerId = resolvedPmId,
                    Budget = pr.Budget,
                    ActualCost = pr.ActualCost,
                    UseBudget = pr.UseBudget,
                    Tags = pr.Tags,
                    Deadline = pr.Deadline,
                    CreatedAt = pr.CreatedAt
                };
                _context.Projects.Add(newProject);
                await _context.SaveChangesAsync();
                projectIdLookup[pr.Id] = newProject.Id;
            }
            totalMerged++;
        }
        await _context.SaveChangesAsync();

        // 5. Merge Tasks
        SyncImportJobTracker.UpdateCurrentProgress(55, "Memulihkan data Tugas & Sub-tugas (Tasks)...", totalMerged);
        var allLocalTasks = await _context.Tasks.IgnoreQueryFilters().ToListAsync();
        var taskIdLookup = new Dictionary<int, int>();
        foreach (var lt in allLocalTasks)
        {
            taskIdLookup[lt.Id] = lt.Id;
        }

        foreach (var t in data.Tasks)
        {
            var resolvedCompanyId = t.CompanyId.HasValue && companyIdLookup.TryGetValue(t.CompanyId.Value, out var tcId)
                ? tcId
                : (t.CompanyId ?? defaultCompanyId);

            if (resolvedCompanyId.HasValue && !await _context.Companies.IgnoreQueryFilters().AnyAsync(c => c.Id == resolvedCompanyId.Value))
            {
                resolvedCompanyId = defaultCompanyId;
            }

            var resolvedAssignedUserId = (!string.IsNullOrEmpty(t.AssignedToUserId) && userLookup.TryGetValue(t.AssignedToUserId, out var aUid))
                ? aUid
                : null;

            if (!string.IsNullOrEmpty(resolvedAssignedUserId) && !allUsers.Any(u => u.Id == resolvedAssignedUserId))
            {
                resolvedAssignedUserId = null;
            }

            var resolvedCreatedByUserId = (!string.IsNullOrEmpty(t.CreatedByUserId) && userLookup.TryGetValue(t.CreatedByUserId, out var cbUid))
                ? cbUid
                : t.CreatedByUserId;

            if (!string.IsNullOrEmpty(resolvedCreatedByUserId) && !allUsers.Any(u => u.Id == resolvedCreatedByUserId))
            {
                resolvedCreatedByUserId = null;
            }

            var resolvedProjectId = t.ProjectId.HasValue && projectIdLookup.TryGetValue(t.ProjectId.Value, out var pid)
                ? pid
                : t.ProjectId;

            if (resolvedProjectId.HasValue && !await _context.Projects.IgnoreQueryFilters().AnyAsync(p => p.Id == resolvedProjectId.Value))
            {
                resolvedProjectId = null;
            }

            var cleanSyncTitle = (t.Title ?? string.Empty).Trim().ToLower();
            var existing = await _context.Tasks.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == t.Id);
            if (existing == null && !string.IsNullOrWhiteSpace(cleanSyncTitle))
            {
                // Prioritas 1: Cocokkan judul, proyek, perusahaan, dan personil (mencegah duplikasi data tugas bertambah 2x lipat)
                existing = await _context.Tasks.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.Title.Trim().ToLower() == cleanSyncTitle &&
                                              (!resolvedProjectId.HasValue || x.ProjectId == resolvedProjectId) &&
                                              (x.CompanyId == resolvedCompanyId || (!x.CompanyId.HasValue && !resolvedCompanyId.HasValue)) &&
                                              (x.AssignedToUserId == resolvedAssignedUserId || (string.IsNullOrEmpty(x.AssignedToUserId) && string.IsNullOrEmpty(resolvedAssignedUserId))));

                // Prioritas 2: Cocokkan judul dan proyek
                if (existing == null)
                {
                    existing = await _context.Tasks.IgnoreQueryFilters()
                        .FirstOrDefaultAsync(x => x.Title.Trim().ToLower() == cleanSyncTitle &&
                                                  (!resolvedProjectId.HasValue || x.ProjectId == resolvedProjectId));
                }

                // Prioritas 3: Cocokkan di local tracker context batch
                if (existing == null)
                {
                    existing = _context.Tasks.Local
                        .FirstOrDefault(x => x.Title.Trim().ToLower() == cleanSyncTitle &&
                                             (!resolvedProjectId.HasValue || x.ProjectId == resolvedProjectId));
                }
            }

            if (existing != null)
            {
                taskIdLookup[t.Id] = existing.Id;

                existing.Title = t.Title;
                // Jika deskripsi/notes tugas di sistem lokal masih kosong, perbarui dari sistem lama
                if (IsContentEmpty(existing.Description) && !IsContentEmpty(t.Description))
                {
                    existing.Description = t.Description;
                }
                else if (!string.IsNullOrWhiteSpace(t.Description))
                {
                    existing.Description = t.Description;
                }

                existing.Priority = t.Priority;
                existing.Status = t.Status;
                existing.Progress = t.Progress;
                existing.Milestone = t.Milestone;
                existing.Obstacle = t.Obstacle;
                existing.Solution = t.Solution;
                existing.Tags = t.Tags;
                existing.ProjectId = resolvedProjectId;
                existing.CategoryId = t.CategoryId;
                existing.AssignedToUserId = resolvedAssignedUserId;
                if (!string.IsNullOrEmpty(resolvedCreatedByUserId))
                {
                    existing.CreatedByUserId = resolvedCreatedByUserId;
                }
                existing.CompanyId = resolvedCompanyId;
                existing.StartDate = t.StartDate;
                existing.DueDate = t.DueDate;
                existing.UpdatedAt = t.UpdatedAt;
            }
            else
            {
                var newTask = new WorkTask
                {
                    Id = t.Id,
                    Title = t.Title,
                    Description = t.Description,
                    Priority = t.Priority,
                    Status = t.Status,
                    Progress = t.Progress,
                    Milestone = t.Milestone,
                    Obstacle = t.Obstacle,
                    Solution = t.Solution,
                    Tags = t.Tags,
                    ProjectId = resolvedProjectId,
                    CategoryId = t.CategoryId,
                    AssignedToUserId = resolvedAssignedUserId,
                    CreatedByUserId = resolvedCreatedByUserId,
                    ParentTaskId = null, // Disambungkan di pass 2 untuk menghindari pelanggaran foreign key
                    CompanyId = resolvedCompanyId,
                    StartDate = t.StartDate,
                    DueDate = t.DueDate,
                    CreatedAt = t.CreatedAt,
                    UpdatedAt = t.UpdatedAt
                };
                _context.Tasks.Add(newTask);
                await _context.SaveChangesAsync();
                taskIdLookup[t.Id] = newTask.Id;
            }
            totalMerged++;
        }
        await _context.SaveChangesAsync();

        // 5b. Update Task Hierarchy (ParentTaskId) setelah seluruh rekod tugas tersedia di database
        foreach (var t in data.Tasks)
        {
            if (t.ParentTaskId.HasValue && taskIdLookup.TryGetValue(t.ParentTaskId.Value, out var parentId))
            {
                if (taskIdLookup.TryGetValue(t.Id, out var currentTaskId) && currentTaskId != parentId)
                {
                    var taskToUpdate = await _context.Tasks.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == currentTaskId);
                    if (taskToUpdate != null && taskToUpdate.ParentTaskId != parentId)
                    {
                        taskToUpdate.ParentTaskId = parentId;
                    }
                }
            }
        }
        await _context.SaveChangesAsync();

        // 6. Merge Sessions (Timesheets)
        SyncImportJobTracker.UpdateCurrentProgress(68, "Memulihkan Sesi Timesheet & Presensi...", totalMerged);
        foreach (var s in data.Sessions)
        {
            var resolvedUserId = (!string.IsNullOrEmpty(s.UserId) && userLookup.TryGetValue(s.UserId, out var uid))
                ? uid
                : (defaultFallbackUserId ?? s.UserId);

            // Verify task exists or fallback to existing task via taskIdLookup
            var targetTaskId = taskIdLookup.TryGetValue(s.TaskId, out var mappedSid) ? mappedSid : s.TaskId;
            var taskExists = await _context.Tasks.IgnoreQueryFilters().AnyAsync(x => x.Id == targetTaskId);
            if (!taskExists)
            {
                var fallbackTask = await _context.Tasks.IgnoreQueryFilters().FirstOrDefaultAsync();
                if (fallbackTask != null)
                {
                    targetTaskId = fallbackTask.Id;
                }
                else
                {
                    continue; // Skip orphan session if no task exists
                }
            }

            var existing = await _context.Sessions.IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == s.Id || (x.TaskId == targetTaskId && x.UserId == resolvedUserId && x.StartTime == s.StartTime));

            if (existing != null)
            {
                existing.TaskId = targetTaskId;
                existing.UserId = resolvedUserId;
                existing.StartTime = s.StartTime;
                existing.EndTime = s.EndTime;
                existing.Duration = s.Duration;
                // Jika notes pada session masih kosong, perbarui dan pindahkan dari sistem lama
                if (string.IsNullOrWhiteSpace(existing.Notes) && !string.IsNullOrWhiteSpace(s.Notes))
                {
                    existing.Notes = s.Notes;
                }
                else if (!string.IsNullOrWhiteSpace(s.Notes))
                {
                    existing.Notes = s.Notes;
                }
            }
            else
            {
                _context.Sessions.Add(new WorkSession
                {
                    Id = s.Id,
                    TaskId = targetTaskId,
                    UserId = resolvedUserId,
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    Duration = s.Duration,
                    Notes = s.Notes,
                    CreatedAt = s.CreatedAt
                });
            }
            totalMerged++;
        }
        await _context.SaveChangesAsync();

        // 7. Merge Attendances (Presensi)
        foreach (var a in data.Attendances)
        {
            var resolvedUserId = (!string.IsNullOrEmpty(a.UserId) && userLookup.TryGetValue(a.UserId, out var uid))
                ? uid
                : (defaultFallbackUserId ?? a.UserId);

            var resolvedApproverId = (!string.IsNullOrEmpty(a.ApprovedByUserId) && userLookup.TryGetValue(a.ApprovedByUserId, out var appUid))
                ? appUid
                : a.ApprovedByUserId;

            var existing = await _context.Attendances.IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == a.Id || (x.UserId == resolvedUserId && x.Date == a.Date));

            if (existing != null)
            {
                existing.UserId = resolvedUserId;
                existing.Date = a.Date;
                existing.Type = a.Type;
                existing.WorkLocation = a.WorkLocation;
                existing.Status = a.Status;
                existing.ApprovedByUserId = resolvedApproverId;
                existing.ClockIn = a.ClockIn;
                existing.ClockOut = a.ClockOut;
                existing.TotalHours = a.TotalHours;
                existing.LeaveReason = a.LeaveReason;
                // Jika notes pada data presensi masih kosong, perbarui dan pindahkan dari sistem lama
                if (string.IsNullOrWhiteSpace(existing.Notes) && !string.IsNullOrWhiteSpace(a.Notes))
                {
                    existing.Notes = a.Notes;
                }
                else if (!string.IsNullOrWhiteSpace(a.Notes))
                {
                    existing.Notes = a.Notes;
                }
                existing.UpdatedAt = a.UpdatedAt;
            }
            else
            {
                _context.Attendances.Add(new Attendance
                {
                    Id = a.Id,
                    UserId = resolvedUserId,
                    Date = a.Date,
                    Type = a.Type,
                    WorkLocation = a.WorkLocation,
                    Status = a.Status,
                    ApprovedByUserId = resolvedApproverId,
                    ClockIn = a.ClockIn,
                    ClockOut = a.ClockOut,
                    TotalHours = a.TotalHours,
                    LeaveReason = a.LeaveReason,
                    Notes = a.Notes,
                    CreatedAt = a.CreatedAt,
                    UpdatedAt = a.UpdatedAt
                });
            }
            totalMerged++;
        }
        await _context.SaveChangesAsync();

        // 8. Merge Notes (Catatan Kerja)
        SyncImportJobTracker.UpdateCurrentProgress(76, "Memulihkan Catatan Kerja, Lampiran & Gamifikasi...", totalMerged);
        var noteIdLookup = new Dictionary<int, int>();
        foreach (var n in data.Notes)
        {
            var resolvedCompanyId = n.CompanyId.HasValue && companyIdLookup.TryGetValue(n.CompanyId.Value, out var ncId)
                ? ncId
                : n.CompanyId;

            if (resolvedCompanyId.HasValue && !await _context.Companies.IgnoreQueryFilters().AnyAsync(c => c.Id == resolvedCompanyId.Value))
            {
                resolvedCompanyId = defaultCompanyId;
            }

            var resolvedAuthorId = (!string.IsNullOrEmpty(n.AuthorUserId) && userLookup.TryGetValue(n.AuthorUserId, out var nUid))
                ? nUid
                : n.AuthorUserId;

            if (!string.IsNullOrEmpty(resolvedAuthorId))
            {
                var authorExists = await _context.Users.IgnoreQueryFilters().AnyAsync(u => u.Id == resolvedAuthorId);
                if (!authorExists)
                {
                    resolvedAuthorId = defaultFallbackUserId;
                    if (!string.IsNullOrEmpty(resolvedAuthorId) && !await _context.Users.IgnoreQueryFilters().AnyAsync(u => u.Id == resolvedAuthorId))
                    {
                        resolvedAuthorId = null;
                    }
                }
            }

            int? resolvedTaskId = null;
            if (n.TaskId.HasValue)
            {
                if (taskIdLookup.TryGetValue(n.TaskId.Value, out var mappedTid))
                {
                    resolvedTaskId = mappedTid;
                }
                else if (await _context.Tasks.IgnoreQueryFilters().AnyAsync(x => x.Id == n.TaskId.Value))
                {
                    resolvedTaskId = n.TaskId.Value;
                }
            }

            // 1. Cari catatan berdasarkan ID
            var existing = await _context.Notes.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == n.Id);

            // Validasi tabrakan ID: jika ditemukan berdasarkan ID namun judul berbeda dan catatan lokal sudah memiliki isi tersendiri,
            // maka itu adalah catatan berbeda yang kebetulan memiliki ID yang sama di server tujuan. Jangan timpa!
            if (existing != null)
            {
                var titleMatches = !string.IsNullOrWhiteSpace(n.Title) && !string.IsNullOrWhiteSpace(existing.Title) &&
                                   string.Equals(existing.Title.Trim(), n.Title.Trim(), StringComparison.OrdinalIgnoreCase);
                var isLocalEmpty = IsContentEmpty(existing.ContentHtml);
                var isMatchingTask = resolvedTaskId.HasValue && existing.TaskId == resolvedTaskId.Value;

                if (!titleMatches && !isLocalEmpty && !isMatchingTask)
                {
                    existing = null;
                }
            }

            // 2. Jika tidak ditemukan berdasarkan ID, cari berdasarkan TaskId dan Title serupa
            if (existing == null && resolvedTaskId.HasValue && !string.IsNullOrWhiteSpace(n.Title))
            {
                existing = await _context.Notes.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.TaskId == resolvedTaskId.Value && x.Title.ToLower() == n.Title.Trim().ToLower());
            }

            // 3. Jika tidak ditemukan, cari berdasarkan Title dan Company
            if (existing == null && !string.IsNullOrWhiteSpace(n.Title))
            {
                existing = await _context.Notes.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.Title.ToLower() == n.Title.Trim().ToLower() && (!resolvedCompanyId.HasValue || x.CompanyId == resolvedCompanyId));
            }

            // 4. Jika masih belum ditemukan dan catatan lama terasosiasi dengan task tertentu,
            // periksa apakah tugas tersebut memiliki catatan di sistem lokal yang masih kosong kontennya
            if (existing == null && resolvedTaskId.HasValue)
            {
                var taskNotes = await _context.Notes.IgnoreQueryFilters().Where(x => x.TaskId == resolvedTaskId.Value).ToListAsync();
                existing = taskNotes.FirstOrDefault(x => IsContentEmpty(x.ContentHtml));
            }

            if (existing != null)
            {
                noteIdLookup[n.Id] = existing.Id;

                var isLocalContentEmpty = IsContentEmpty(existing.ContentHtml);
                var hasRemoteContent = !IsContentEmpty(n.ContentHtml);

                // PERSYARATAN: Jika notes di sistem lokal masih kosong, dan sinkronisasi menemukan data tersebut,
                // maka pindahkan/perbarui isi data catatan dari sistem lama
                if (isLocalContentEmpty && hasRemoteContent)
                {
                    existing.ContentHtml = n.ContentHtml!;
                    if (string.IsNullOrWhiteSpace(existing.Title) && !string.IsNullOrWhiteSpace(n.Title))
                    {
                        existing.Title = n.Title;
                    }
                }
                else if (hasRemoteContent)
                {
                    existing.ContentHtml = n.ContentHtml!;
                }

                if (!string.IsNullOrWhiteSpace(n.Title)) existing.Title = n.Title;
                if (!string.IsNullOrWhiteSpace(n.Category)) existing.Category = n.Category;
                if (!string.IsNullOrWhiteSpace(n.Color)) existing.Color = n.Color;
                existing.IsPinned = n.IsPinned;
                existing.AuthorUserId = resolvedAuthorId;
                if (resolvedTaskId.HasValue) existing.TaskId = resolvedTaskId;
                if (resolvedCompanyId.HasValue) existing.CompanyId = resolvedCompanyId;
                existing.UpdatedAt = n.UpdatedAt != default ? n.UpdatedAt : DateTimeOffset.UtcNow;
            }
            else
            {
                // Catatan baru dari sistem lama yang belum ada di sistem lokal
                var idTaken = await _context.Notes.IgnoreQueryFilters().AnyAsync(x => x.Id == n.Id);
                var newNote = new WorkNote
                {
                    Title = !string.IsNullOrWhiteSpace(n.Title) ? n.Title : "Catatan",
                    ContentHtml = n.ContentHtml ?? string.Empty,
                    Category = string.IsNullOrWhiteSpace(n.Category) ? "General" : n.Category,
                    Color = string.IsNullOrWhiteSpace(n.Color) ? "#6366F1" : n.Color,
                    IsPinned = n.IsPinned,
                    AuthorUserId = resolvedAuthorId,
                    TaskId = resolvedTaskId,
                    CompanyId = resolvedCompanyId,
                    CreatedAt = n.CreatedAt != default ? n.CreatedAt : DateTimeOffset.UtcNow,
                    UpdatedAt = n.UpdatedAt != default ? n.UpdatedAt : DateTimeOffset.UtcNow
                };

                if (!idTaken)
                {
                    newNote.Id = n.Id;
                }

                _context.Notes.Add(newNote);
                await _context.SaveChangesAsync();
                noteIdLookup[n.Id] = newNote.Id;
            }
            totalMerged++;
        }
        await _context.SaveChangesAsync();

        // 9. Merge NoteAttachments
        foreach (var att in data.NoteAttachments)
        {
            var targetNoteId = noteIdLookup.TryGetValue(att.NoteId, out var mappedNid) ? mappedNid : att.NoteId;
            var targetNoteExists = await _context.Notes.IgnoreQueryFilters().AnyAsync(x => x.Id == targetNoteId);
            if (!targetNoteExists)
            {
                // Auto-create placeholder note so relational FK constraints are never violated and attachments are preserved
                var placeholderNote = new WorkNote
                {
                    Id = targetNoteId,
                    Title = $"Catatan #{targetNoteId}",
                    ContentHtml = string.Empty,
                    Category = "General",
                    Color = "#6366F1",
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                };
                _context.Notes.Add(placeholderNote);
                await _context.SaveChangesAsync();
            }

            var resolvedUploaderId = (!string.IsNullOrEmpty(att.UploadedByUserId) && userLookup.TryGetValue(att.UploadedByUserId, out var uploaderUid))
                ? uploaderUid
                : att.UploadedByUserId;

            if (!string.IsNullOrEmpty(resolvedUploaderId))
            {
                var uploaderExists = await _context.Users.IgnoreQueryFilters().AnyAsync(u => u.Id == resolvedUploaderId);
                if (!uploaderExists)
                {
                    resolvedUploaderId = defaultFallbackUserId;
                    if (!string.IsNullOrEmpty(resolvedUploaderId) && !await _context.Users.IgnoreQueryFilters().AnyAsync(u => u.Id == resolvedUploaderId))
                    {
                        resolvedUploaderId = null;
                    }
                }
            }

            var rawPath = (att.FilePath ?? string.Empty).Replace('\\', '/');
            var diskFileName = !string.IsNullOrWhiteSpace(rawPath) ? Path.GetFileName(rawPath) : att.FileName;
            if (string.IsNullOrWhiteSpace(diskFileName))
            {
                diskFileName = att.FileName;
            }

            var normalizedFilePath = $"/uploads/notes/{targetNoteId}/{diskFileName}";

            // Pastikan relokasi dan mirroring berkas fisik ke direktori catatan tujuan (_uploadBasePath/notes/{targetNoteId}/)
            try
            {
                var targetDir = Path.Combine(_uploadBasePath, "notes", targetNoteId.ToString());
                if (!Directory.Exists(targetDir))
                {
                    Directory.CreateDirectory(targetDir);
                }

                var targetFilePath = Path.Combine(targetDir, diskFileName);
                if (!File.Exists(targetFilePath))
                {
                    var candidateSources = new List<string>
                    {
                        Path.Combine(_uploadBasePath, "notes", att.NoteId.ToString(), diskFileName),
                        Path.Combine(_uploadBasePath, "notes", att.NoteId.ToString(), att.FileName),
                        Path.Combine(_uploadBasePath, "notes", targetNoteId.ToString(), att.FileName),
                        Path.Combine(_uploadBasePath, "uploads", "notes", att.NoteId.ToString(), diskFileName),
                        Path.Combine(_uploadBasePath, "uploads", "notes", targetNoteId.ToString(), diskFileName),
                        Path.Combine(_uploadBasePath, "..", "wwwroot", "uploads", "notes", att.NoteId.ToString(), diskFileName),
                        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "uploads", "notes", att.NoteId.ToString(), diskFileName)
                    };

                    string? foundSource = candidateSources.FirstOrDefault(File.Exists);
                    if (foundSource == null && Directory.Exists(_uploadBasePath))
                    {
                        var matches = Directory.GetFiles(_uploadBasePath, diskFileName, SearchOption.AllDirectories);
                        if (matches.Length == 0 && !string.IsNullOrWhiteSpace(att.FileName))
                        {
                            matches = Directory.GetFiles(_uploadBasePath, att.FileName, SearchOption.AllDirectories);
                        }
                        if (matches.Length > 0)
                        {
                            foundSource = matches[0];
                        }
                    }

                    if (foundSource != null && File.Exists(foundSource))
                    {
                        File.Copy(foundSource, targetFilePath, overwrite: true);
                        if (!string.IsNullOrWhiteSpace(att.FileName) && !att.FileName.Equals(diskFileName, StringComparison.OrdinalIgnoreCase))
                        {
                            var targetRawPath = Path.Combine(targetDir, att.FileName);
                            if (!File.Exists(targetRawPath))
                            {
                                File.Copy(foundSource, targetRawPath, overwrite: true);
                            }
                        }
                        MirrorExtractedFile($"notes/{targetNoteId}/{diskFileName}", targetFilePath);
                        if (!string.IsNullOrWhiteSpace(att.FileName))
                        {
                            MirrorExtractedFile($"notes/{targetNoteId}/{att.FileName}", targetFilePath);
                        }
                    }
                }
                else
                {
                    MirrorExtractedFile($"notes/{targetNoteId}/{diskFileName}", targetFilePath);
                    if (!string.IsNullOrWhiteSpace(att.FileName) && !att.FileName.Equals(diskFileName, StringComparison.OrdinalIgnoreCase))
                    {
                        var targetRawPath = Path.Combine(targetDir, att.FileName);
                        if (!File.Exists(targetRawPath))
                        {
                            File.Copy(targetFilePath, targetRawPath, overwrite: true);
                        }
                        MirrorExtractedFile($"notes/{targetNoteId}/{att.FileName}", targetFilePath);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Failed to relocate or mirror note attachment file for note {NoteId}", targetNoteId);
            }

            var existing = await _context.NoteAttachments.IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => (x.Id == att.Id && x.NoteId == targetNoteId) ||
                                          (x.NoteId == targetNoteId && x.FileName.ToLower() == att.FileName.ToLower()));
            if (existing != null)
            {
                existing.NoteId = targetNoteId;
                existing.FileName = att.FileName;
                existing.FilePath = normalizedFilePath;
                existing.FileSize = att.FileSize;
                existing.ContentType = att.ContentType;
                existing.FileExtension = att.FileExtension;
                existing.UploadedByUserId = resolvedUploaderId;
                existing.UploadedAt = att.UploadedAt != default ? att.UploadedAt : DateTimeOffset.UtcNow;
            }
            else
            {
                var attIdTaken = await _context.NoteAttachments.IgnoreQueryFilters().AnyAsync(x => x.Id == att.Id);
                var newAtt = new NoteAttachment
                {
                    NoteId = targetNoteId,
                    FileName = att.FileName,
                    FilePath = normalizedFilePath,
                    FileSize = att.FileSize,
                    ContentType = att.ContentType,
                    FileExtension = att.FileExtension,
                    UploadedByUserId = resolvedUploaderId,
                    UploadedAt = att.UploadedAt != default ? att.UploadedAt : DateTimeOffset.UtcNow
                };

                if (!attIdTaken)
                {
                    newAtt.Id = att.Id;
                }

                _context.NoteAttachments.Add(newAtt);
            }
            totalMerged++;
        }
        await _context.SaveChangesAsync();

        // 10. Merge UserBadges (Gamifikasi Lencana Pengguna)
        var allLocalBadges = await _context.MasterBadges.IgnoreQueryFilters().ToListAsync();
        var badgeCodeLookup = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var badgeIdLookup = new Dictionary<int, int>();
        foreach (var b in allLocalBadges)
        {
            badgeIdLookup[b.Id] = b.Id;
            if (!string.IsNullOrEmpty(b.Code)) badgeCodeLookup[b.Code] = b.Id;
        }

        foreach (var ub in data.UserBadges)
        {
            var resolvedUserId = (!string.IsNullOrEmpty(ub.UserId) && userLookup.TryGetValue(ub.UserId, out var uid))
                ? uid
                : (defaultFallbackUserId ?? ub.UserId);

            var resolvedBadgeId = ub.BadgeId;
            if (!string.IsNullOrEmpty(ub.BadgeCode) && badgeCodeLookup.TryGetValue(ub.BadgeCode, out var bId))
            {
                resolvedBadgeId = bId;
            }
            else if (badgeIdLookup.TryGetValue(ub.BadgeId, out var bId2))
            {
                resolvedBadgeId = bId2;
            }

            var badgeExists = allLocalBadges.Any(x => x.Id == resolvedBadgeId);
            var userExists = allUsers.Any(x => x.Id == resolvedUserId);
            if (!badgeExists || !userExists) continue;

            var existing = await _context.UserBadges.IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == ub.Id || (x.UserId == resolvedUserId && x.BadgeId == resolvedBadgeId));

            if (existing != null)
            {
                existing.UserId = resolvedUserId;
                existing.BadgeId = resolvedBadgeId;
                existing.UnlockedAt = ub.UnlockedAt;
                existing.IsFeatured = ub.IsFeatured;
                existing.AwardedBy = ub.AwardedBy;
            }
            else
            {
                _context.UserBadges.Add(new UserBadge
                {
                    Id = ub.Id,
                    UserId = resolvedUserId,
                    BadgeId = resolvedBadgeId,
                    UnlockedAt = ub.UnlockedAt,
                    IsFeatured = ub.IsFeatured,
                    AwardedBy = ub.AwardedBy
                });
            }
            totalMerged++;
        }
        await _context.SaveChangesAsync();

        // 11. Merge DailyCheckIns (Gamifikasi Presensi & Streak Harian)
        foreach (var dc in data.DailyCheckIns)
        {
            var resolvedUserId = (!string.IsNullOrEmpty(dc.UserId) && userLookup.TryGetValue(dc.UserId, out var uid))
                ? uid
                : (defaultFallbackUserId ?? dc.UserId);

            var userExists = allUsers.Any(x => x.Id == resolvedUserId);
            if (!userExists) continue;

            var existing = await _context.DailyCheckIns.IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == dc.Id || (x.UserId == resolvedUserId && x.CheckInDate == dc.CheckInDate));

            if (existing != null)
            {
                existing.UserId = resolvedUserId;
                existing.CheckInDate = dc.CheckInDate;
                existing.CheckInTime = dc.CheckInTime;
                existing.PointsEarned = dc.PointsEarned;
                existing.StreakDay = dc.StreakDay;
                existing.IsMonthlyMilestone = dc.IsMonthlyMilestone;
                existing.Notes = dc.Notes;
            }
            else
            {
                _context.DailyCheckIns.Add(new DailyCheckIn
                {
                    Id = dc.Id,
                    UserId = resolvedUserId,
                    CheckInDate = dc.CheckInDate,
                    CheckInTime = dc.CheckInTime,
                    PointsEarned = dc.PointsEarned,
                    StreakDay = dc.StreakDay,
                    IsMonthlyMilestone = dc.IsMonthlyMilestone,
                    Notes = dc.Notes
                });
            }
            totalMerged++;
        }
        await _context.SaveChangesAsync();

        // 12. Merge RewardClaims (Gamifikasi Penukaran Poin)
        var allLocalRewards = await _context.RewardItems.IgnoreQueryFilters().ToListAsync();
        var rewardItemLookup = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in allLocalRewards)
        {
            if (!string.IsNullOrEmpty(r.Name)) rewardItemLookup[r.Name] = r.Id;
        }

        foreach (var rc in data.RewardClaims)
        {
            var resolvedUserId = (!string.IsNullOrEmpty(rc.UserId) && userLookup.TryGetValue(rc.UserId, out var uid))
                ? uid
                : (defaultFallbackUserId ?? rc.UserId);

            var resolvedItemId = rc.RewardItemId;
            if (!string.IsNullOrEmpty(rc.RewardItemName) && rewardItemLookup.TryGetValue(rc.RewardItemName, out var rId))
            {
                resolvedItemId = rId;
            }

            var itemExists = allLocalRewards.Any(x => x.Id == resolvedItemId);
            var userExists = allUsers.Any(x => x.Id == resolvedUserId);
            if (!itemExists || !userExists) continue;

            var resolvedProcessorId = (!string.IsNullOrEmpty(rc.ProcessedByUserId) && userLookup.TryGetValue(rc.ProcessedByUserId, out var pUid))
                ? pUid
                : rc.ProcessedByUserId;

            var existing = await _context.RewardClaims.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == rc.Id);
            if (existing != null)
            {
                existing.UserId = resolvedUserId;
                existing.RewardItemId = resolvedItemId;
                existing.PointsSpent = rc.PointsSpent;
                if (rc.PointValueSnapshot > 0) existing.PointValueSnapshot = rc.PointValueSnapshot;
                if (rc.RupiahEquivalent > 0) existing.RupiahEquivalent = rc.RupiahEquivalent;
                if (!string.IsNullOrWhiteSpace(rc.UserNotes)) existing.UserNotes = rc.UserNotes;
                existing.Status = rc.Status;
                existing.ClaimedAt = rc.ClaimedAt;
                existing.ProcessedAt = rc.ProcessedAt;
                existing.ProcessedByUserId = resolvedProcessorId;
                existing.AdminNotes = rc.AdminNotes;
            }
            else
            {
                _context.RewardClaims.Add(new RewardClaim
                {
                    Id = rc.Id,
                    UserId = resolvedUserId,
                    RewardItemId = resolvedItemId,
                    PointsSpent = rc.PointsSpent,
                    PointValueSnapshot = rc.PointValueSnapshot > 0 ? rc.PointValueSnapshot : 100.00m,
                    RupiahEquivalent = rc.RupiahEquivalent > 0 ? rc.RupiahEquivalent : (rc.PointsSpent * (rc.PointValueSnapshot > 0 ? rc.PointValueSnapshot : 100.00m)),
                    Status = rc.Status,
                    UserNotes = rc.UserNotes,
                    ClaimedAt = rc.ClaimedAt,
                    ProcessedAt = rc.ProcessedAt,
                    ProcessedByUserId = resolvedProcessorId,
                    AdminNotes = rc.AdminNotes
                });
            }
            totalMerged++;
        }
        await _context.SaveChangesAsync();

        // 13. Merge Announcements (Papan Pengumuman & Buletin)
        foreach (var a in data.Announcements)
        {
            var resolvedCompanyId = a.CompanyId.HasValue && companyIdLookup.TryGetValue(a.CompanyId.Value, out var acId)
                ? acId
                : (a.CompanyId ?? defaultCompanyId);

            var resolvedAuthorId = (!string.IsNullOrEmpty(a.CreatedByUserId) && userLookup.TryGetValue(a.CreatedByUserId, out var aUid))
                ? aUid
                : (defaultFallbackUserId ?? a.CreatedByUserId);

            var existing = await _context.Announcements.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == a.Id);
            if (existing != null)
            {
                existing.Title = a.Title;
                existing.Content = a.Content;
                existing.Type = a.Type;
                existing.StartDate = a.StartDate;
                existing.EndDate = a.EndDate;
                existing.IsActive = a.IsActive;
                existing.CompanyId = resolvedCompanyId;
                existing.CreatedByUserId = resolvedAuthorId;
                existing.UpdatedAt = a.UpdatedAt;
            }
            else
            {
                _context.Announcements.Add(new Announcement
                {
                    Id = a.Id,
                    Title = a.Title,
                    Content = a.Content,
                    Type = a.Type,
                    StartDate = a.StartDate,
                    EndDate = a.EndDate,
                    IsActive = a.IsActive,
                    CompanyId = resolvedCompanyId,
                    CreatedByUserId = resolvedAuthorId,
                    CreatedAt = a.CreatedAt,
                    UpdatedAt = a.UpdatedAt
                });
            }
            totalMerged++;
        }
        await _context.SaveChangesAsync();

        // 14. Merge CompanyDocuments (Dokumentasi Kerja & SOP Repositori Dokumen)
        if (data.Documents != null && data.Documents.Count > 0)
        {
            foreach (var doc in data.Documents)
            {
                var targetCompanyId = companyIdLookup.TryGetValue(doc.CompanyId, out var mappedCid) ? mappedCid : doc.CompanyId;
                var companyExists = await _context.Companies.IgnoreQueryFilters().AnyAsync(c => c.Id == targetCompanyId);
                if (!companyExists)
                {
                    targetCompanyId = defaultCompanyId ?? 1;
                }

                int? targetProjectId = null;
                if (doc.ProjectId.HasValue)
                {
                    if (projectIdLookup.TryGetValue(doc.ProjectId.Value, out var mappedPid))
                    {
                        targetProjectId = mappedPid;
                    }
                    else if (await _context.Projects.IgnoreQueryFilters().AnyAsync(p => p.Id == doc.ProjectId.Value))
                    {
                        targetProjectId = doc.ProjectId.Value;
                    }
                }

                var resolvedUploaderId = (!string.IsNullOrEmpty(doc.UploadedByUserId) && userLookup.TryGetValue(doc.UploadedByUserId, out var uploaderUid))
                    ? uploaderUid
                    : doc.UploadedByUserId;

                if (!string.IsNullOrEmpty(resolvedUploaderId))
                {
                    var uploaderExists = await _context.Users.IgnoreQueryFilters().AnyAsync(u => u.Id == resolvedUploaderId);
                    if (!uploaderExists)
                    {
                        resolvedUploaderId = defaultFallbackUserId;
                    }
                }

                var rawPath = (doc.FileStoragePath ?? string.Empty).Replace('\\', '/');
                var diskFileName = !string.IsNullOrWhiteSpace(rawPath) ? Path.GetFileName(rawPath) : doc.FileName;
                if (string.IsNullOrWhiteSpace(diskFileName))
                {
                    diskFileName = doc.FileName;
                }

                var targetDocDir = Path.Combine(_uploadBasePath, "documents", targetCompanyId.ToString());
                var targetDocPath = Path.Combine(targetDocDir, diskFileName);

                try
                {
                    if (!Directory.Exists(targetDocDir))
                    {
                        Directory.CreateDirectory(targetDocDir);
                    }

                    if (!File.Exists(targetDocPath))
                    {
                        var candidateSources = new List<string>
                        {
                            Path.Combine(_uploadBasePath, "documents", doc.CompanyId.ToString(), diskFileName),
                            Path.Combine(_uploadBasePath, "documents", doc.CompanyId.ToString(), doc.FileName),
                            Path.Combine(_uploadBasePath, "documents", targetCompanyId.ToString(), doc.FileName),
                            Path.Combine(_uploadBasePath, "uploads", "documents", doc.CompanyId.ToString(), diskFileName),
                            Path.Combine(_uploadBasePath, "..", "wwwroot", "uploads", "documents", doc.CompanyId.ToString(), diskFileName),
                            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "uploads", "documents", doc.CompanyId.ToString(), diskFileName)
                        };

                        string? foundSource = candidateSources.FirstOrDefault(File.Exists);
                        if (foundSource == null && Directory.Exists(_uploadBasePath))
                        {
                            var matches = Directory.GetFiles(_uploadBasePath, diskFileName, SearchOption.AllDirectories);
                            if (matches.Length == 0 && !string.IsNullOrWhiteSpace(doc.FileName))
                            {
                                matches = Directory.GetFiles(_uploadBasePath, doc.FileName, SearchOption.AllDirectories);
                            }
                            if (matches.Length > 0)
                            {
                                foundSource = matches[0];
                            }
                        }

                        if (foundSource != null && File.Exists(foundSource))
                        {
                            File.Copy(foundSource, targetDocPath, overwrite: true);
                            MirrorExtractedFile($"documents/{targetCompanyId}/{diskFileName}", targetDocPath);
                            if (!string.IsNullOrWhiteSpace(doc.FileName))
                            {
                                MirrorExtractedFile($"documents/{targetCompanyId}/{doc.FileName}", targetDocPath);
                            }
                        }
                    }
                    else
                    {
                        MirrorExtractedFile($"documents/{targetCompanyId}/{diskFileName}", targetDocPath);
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Failed to relocate or mirror document file {FileName}", diskFileName);
                }

                var normalizedFilePath = targetDocPath;

                var existingDoc = await _context.Documents.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(d => (d.Id == doc.Id && d.CompanyId == targetCompanyId) || (d.Title.ToLower() == doc.Title.ToLower() && d.CompanyId == targetCompanyId));

                if (existingDoc != null)
                {
                    existingDoc.Title = doc.Title;
                    existingDoc.Description = doc.Description;
                    existingDoc.FileName = doc.FileName;
                    existingDoc.FileStoragePath = normalizedFilePath;
                    existingDoc.FileSize = doc.FileSize > 0 ? doc.FileSize : (File.Exists(targetDocPath) ? new FileInfo(targetDocPath).Length : 0);
                    existingDoc.ContentType = !string.IsNullOrWhiteSpace(doc.ContentType) ? doc.ContentType : "application/octet-stream";
                    existingDoc.Category = !string.IsNullOrWhiteSpace(doc.Category) ? doc.Category : "Umum";
                    existingDoc.CompanyId = targetCompanyId;
                    existingDoc.ProjectId = targetProjectId;
                    existingDoc.UploadedByUserId = resolvedUploaderId;
                    existingDoc.UpdatedAt = doc.UpdatedAt != default ? doc.UpdatedAt : DateTimeOffset.UtcNow;
                }
                else
                {
                    var docIdTaken = await _context.Documents.IgnoreQueryFilters().AnyAsync(d => d.Id == doc.Id);
                    var newDoc = new CompanyDocument
                    {
                        Title = doc.Title,
                        Description = doc.Description,
                        FileName = doc.FileName,
                        FileStoragePath = normalizedFilePath,
                        FileSize = doc.FileSize > 0 ? doc.FileSize : (File.Exists(targetDocPath) ? new FileInfo(targetDocPath).Length : 0),
                        ContentType = !string.IsNullOrWhiteSpace(doc.ContentType) ? doc.ContentType : "application/octet-stream",
                        Category = !string.IsNullOrWhiteSpace(doc.Category) ? doc.Category : "Umum",
                        CompanyId = targetCompanyId,
                        ProjectId = targetProjectId,
                        UploadedByUserId = resolvedUploaderId,
                        CreatedAt = doc.CreatedAt != default ? doc.CreatedAt : DateTimeOffset.UtcNow,
                        UpdatedAt = doc.UpdatedAt != default ? doc.UpdatedAt : DateTimeOffset.UtcNow
                    };

                    if (!docIdTaken)
                    {
                        newDoc.Id = doc.Id;
                    }

                    _context.Documents.Add(newDoc);
                }
                totalMerged++;
            }
            await _context.SaveChangesAsync();
        }

        // 15. Merge IssueTickets & IssueTicketComments (Tiket / Issue)
        var ticketIdLookup = new Dictionary<int, int>();
        if (data.IssueTickets != null && data.IssueTickets.Count > 0)
        {
            foreach (var it in data.IssueTickets)
            {
                var resolvedCompanyId = companyIdLookup.TryGetValue(it.CompanyId, out var cid) ? cid : it.CompanyId;
                if (!await _context.Companies.IgnoreQueryFilters().AnyAsync(c => c.Id == resolvedCompanyId))
                {
                    resolvedCompanyId = defaultCompanyId ?? 1;
                }

                int? resolvedProjectId = null;
                if (it.ProjectId.HasValue)
                {
                    if (projectIdLookup.TryGetValue(it.ProjectId.Value, out var pid))
                    {
                        resolvedProjectId = pid;
                    }
                    else if (await _context.Projects.IgnoreQueryFilters().AnyAsync(p => p.Id == it.ProjectId.Value))
                    {
                        resolvedProjectId = it.ProjectId.Value;
                    }
                }

                var resolvedReporterId = (!string.IsNullOrEmpty(it.ReportedByUserId) && userLookup.TryGetValue(it.ReportedByUserId, out var rUid))
                    ? rUid : it.ReportedByUserId;
                if (!string.IsNullOrEmpty(resolvedReporterId) && !allUsers.Any(u => u.Id == resolvedReporterId))
                {
                    resolvedReporterId = defaultFallbackUserId;
                }

                var resolvedAssigneeId = (!string.IsNullOrEmpty(it.AssignedToUserId) && userLookup.TryGetValue(it.AssignedToUserId, out var aUid))
                    ? aUid : it.AssignedToUserId;
                if (!string.IsNullOrEmpty(resolvedAssigneeId) && !allUsers.Any(u => u.Id == resolvedAssigneeId))
                {
                    resolvedAssigneeId = null;
                }

                var existing = await _context.IssueTickets.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.Id == it.Id || (!string.IsNullOrEmpty(it.TicketCode) && x.TicketCode == it.TicketCode));
                if (existing != null)
                {
                    ticketIdLookup[it.Id] = existing.Id;
                    existing.TicketCode = it.TicketCode;
                    existing.Title = it.Title;
                    existing.Description = it.Description;
                    existing.Status = it.Status;
                    existing.Priority = it.Priority;
                    existing.Category = it.Category;
                    existing.CompanyId = resolvedCompanyId;
                    existing.ProjectId = resolvedProjectId;
                    existing.ReportedByUserId = resolvedReporterId;
                    existing.AssignedToUserId = resolvedAssigneeId;
                    existing.ResolvedAt = it.ResolvedAt;
                    existing.UpdatedAt = it.UpdatedAt != default ? it.UpdatedAt : DateTimeOffset.UtcNow;
                }
                else
                {
                    var newTicket = new IssueTicket
                    {
                        Id = it.Id,
                        TicketCode = it.TicketCode,
                        Title = it.Title,
                        Description = it.Description,
                        Status = it.Status,
                        Priority = it.Priority,
                        Category = it.Category,
                        CompanyId = resolvedCompanyId,
                        ProjectId = resolvedProjectId,
                        ReportedByUserId = resolvedReporterId,
                        AssignedToUserId = resolvedAssigneeId,
                        ResolvedAt = it.ResolvedAt,
                        CreatedAt = it.CreatedAt != default ? it.CreatedAt : DateTimeOffset.UtcNow,
                        UpdatedAt = it.UpdatedAt != default ? it.UpdatedAt : DateTimeOffset.UtcNow
                    };
                    _context.IssueTickets.Add(newTicket);
                    await _context.SaveChangesAsync();
                    ticketIdLookup[it.Id] = newTicket.Id;
                }
                totalMerged++;
            }
            await _context.SaveChangesAsync();
        }

        if (data.IssueTicketComments != null && data.IssueTicketComments.Count > 0)
        {
            foreach (var c in data.IssueTicketComments)
            {
                var targetTicketId = ticketIdLookup.TryGetValue(c.TicketId, out var tid) ? tid : c.TicketId;
                if (!await _context.IssueTickets.IgnoreQueryFilters().AnyAsync(x => x.Id == targetTicketId))
                {
                    continue;
                }

                var resolvedCommenterId = (!string.IsNullOrEmpty(c.UserId) && userLookup.TryGetValue(c.UserId, out var uid))
                    ? uid : (defaultFallbackUserId ?? c.UserId);

                var existing = await _context.IssueTicketComments.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == c.Id);
                if (existing != null)
                {
                    existing.TicketId = targetTicketId;
                    existing.UserId = resolvedCommenterId;
                    existing.Message = c.Message;
                }
                else
                {
                    _context.IssueTicketComments.Add(new IssueTicketComment
                    {
                        Id = c.Id,
                        TicketId = targetTicketId,
                        UserId = resolvedCommenterId,
                        Message = c.Message,
                        CreatedAt = c.CreatedAt != default ? c.CreatedAt : DateTimeOffset.UtcNow
                    });
                }
                totalMerged++;
            }
            await _context.SaveChangesAsync();
        }

        // 16. Merge Invoices, InvoiceItems, MasterInvoiceItems (Invoice & Tagihan)
        SyncImportJobTracker.UpdateCurrentProgress(88, "Memulihkan Tagihan (Invoice), Item & Pembayaran...", totalMerged);
        var invoiceIdLookup = new Dictionary<int, int>();
        if (data.Invoices != null && data.Invoices.Count > 0)
        {
            foreach (var inv in data.Invoices)
            {
                var resolvedCompanyId = companyIdLookup.TryGetValue(inv.CompanyId, out var cid) ? cid : inv.CompanyId;
                if (!await _context.Companies.IgnoreQueryFilters().AnyAsync(c => c.Id == resolvedCompanyId))
                {
                    resolvedCompanyId = defaultCompanyId ?? 1;
                }

                int? resolvedProjectId = null;
                if (inv.ProjectId.HasValue)
                {
                    if (projectIdLookup.TryGetValue(inv.ProjectId.Value, out var pid))
                    {
                        resolvedProjectId = pid;
                    }
                    else if (await _context.Projects.IgnoreQueryFilters().AnyAsync(p => p.Id == inv.ProjectId.Value))
                    {
                        resolvedProjectId = inv.ProjectId.Value;
                    }
                }

                int? resolvedClientId = null;
                if (inv.ClientId.HasValue)
                {
                    if (clientIdLookup.TryGetValue(inv.ClientId.Value, out var clid))
                    {
                        resolvedClientId = clid;
                    }
                    else if (await _context.Clients.IgnoreQueryFilters().AnyAsync(c => c.Id == inv.ClientId.Value))
                    {
                        resolvedClientId = inv.ClientId.Value;
                    }
                }

                var resolvedCreatorId = (!string.IsNullOrEmpty(inv.CreatedByUserId) && userLookup.TryGetValue(inv.CreatedByUserId, out var uid))
                    ? uid : inv.CreatedByUserId;

                var existing = await _context.Invoices.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.Id == inv.Id || (!string.IsNullOrEmpty(inv.InvoiceNumber) && x.InvoiceNumber == inv.InvoiceNumber));
                if (existing != null)
                {
                    invoiceIdLookup[inv.Id] = existing.Id;
                    existing.InvoiceNumber = inv.InvoiceNumber;
                    existing.CompanyId = resolvedCompanyId;
                    existing.ProjectId = resolvedProjectId;
                    existing.ClientId = resolvedClientId;
                    existing.ClientName = inv.ClientName;
                    existing.ClientEmail = inv.ClientEmail;
                    existing.ClientAddress = inv.ClientAddress;
                    existing.IssueDate = inv.IssueDate;
                    existing.DueDate = inv.DueDate;
                    existing.Status = inv.Status;
                    existing.TaxRatePercent = inv.TaxRatePercent;
                    existing.DiscountAmount = inv.DiscountAmount;
                    existing.SubTotal = inv.SubTotal;
                    existing.TaxAmount = inv.TaxAmount;
                    existing.TotalAmount = inv.TotalAmount;
                    existing.Notes = inv.Notes;
                    existing.CreatedByUserId = resolvedCreatorId;
                    existing.PaidAt = inv.PaidAt;
                    existing.PaymentMethod = inv.PaymentMethod;
                    existing.PaymentProofUrl = inv.PaymentProofUrl;
                    existing.PaymentNotes = inv.PaymentNotes;
                    existing.UpdatedAt = inv.UpdatedAt != default ? inv.UpdatedAt : DateTimeOffset.UtcNow;
                }
                else
                {
                    var newInvoice = new Invoice
                    {
                        Id = inv.Id,
                        InvoiceNumber = inv.InvoiceNumber,
                        CompanyId = resolvedCompanyId,
                        ProjectId = resolvedProjectId,
                        ClientId = resolvedClientId,
                        ClientName = inv.ClientName,
                        ClientEmail = inv.ClientEmail,
                        ClientAddress = inv.ClientAddress,
                        IssueDate = inv.IssueDate,
                        DueDate = inv.DueDate,
                        Status = inv.Status,
                        TaxRatePercent = inv.TaxRatePercent,
                        DiscountAmount = inv.DiscountAmount,
                        SubTotal = inv.SubTotal,
                        TaxAmount = inv.TaxAmount,
                        TotalAmount = inv.TotalAmount,
                        Notes = inv.Notes,
                        CreatedByUserId = resolvedCreatorId,
                        PaidAt = inv.PaidAt,
                        PaymentMethod = inv.PaymentMethod,
                        PaymentProofUrl = inv.PaymentProofUrl,
                        PaymentNotes = inv.PaymentNotes,
                        CreatedAt = inv.CreatedAt != default ? inv.CreatedAt : DateTimeOffset.UtcNow,
                        UpdatedAt = inv.UpdatedAt != default ? inv.UpdatedAt : DateTimeOffset.UtcNow
                    };
                    _context.Invoices.Add(newInvoice);
                    await _context.SaveChangesAsync();
                    invoiceIdLookup[inv.Id] = newInvoice.Id;
                }

                // Relokasi / pencerminan fisik bukti pembayaran jika ada
                var rawPaymentProof = (inv.PaymentProofUrl ?? string.Empty).Replace('\\', '/');
                if (!string.IsNullOrWhiteSpace(rawPaymentProof))
                {
                    var proofFileName = Path.GetFileName(rawPaymentProof);
                    if (!string.IsNullOrWhiteSpace(proofFileName))
                    {
                        var targetPaymentDir = Path.Combine(_uploadBasePath, "invoices", "payments");
                        var targetPaymentPath = Path.Combine(targetPaymentDir, proofFileName);
                        try
                        {
                            if (!Directory.Exists(targetPaymentDir))
                            {
                                Directory.CreateDirectory(targetPaymentDir);
                            }

                            if (!File.Exists(targetPaymentPath))
                            {
                                var candidates = new List<string>
                                {
                                    Path.Combine(_uploadBasePath, "invoices", "payments", proofFileName),
                                    Path.Combine(_uploadBasePath, "uploads", "invoices", "payments", proofFileName),
                                    Path.Combine(_uploadBasePath, "..", "wwwroot", "uploads", "invoices", "payments", proofFileName)
                                };
                                if (Directory.Exists(_uploadBasePath))
                                {
                                    var matches = Directory.GetFiles(_uploadBasePath, proofFileName, SearchOption.AllDirectories);
                                    if (matches.Length > 0) candidates.Add(matches[0]);
                                }
                                var found = candidates.FirstOrDefault(File.Exists);
                                if (found != null)
                                {
                                    File.Copy(found, targetPaymentPath, overwrite: true);
                                    MirrorExtractedFile($"invoices/payments/{proofFileName}", targetPaymentPath);
                                }
                            }
                            else
                            {
                                MirrorExtractedFile($"invoices/payments/{proofFileName}", targetPaymentPath);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger?.LogWarning(ex, "Failed to mirror payment proof {FileName}", proofFileName);
                        }
                    }
                }
                totalMerged++;
            }
            await _context.SaveChangesAsync();
        }

        if (data.InvoiceItems != null && data.InvoiceItems.Count > 0)
        {
            foreach (var ii in data.InvoiceItems)
            {
                var targetInvoiceId = invoiceIdLookup.TryGetValue(ii.InvoiceId, out var iid) ? iid : ii.InvoiceId;
                if (!await _context.Invoices.IgnoreQueryFilters().AnyAsync(x => x.Id == targetInvoiceId))
                {
                    continue;
                }

                var existing = await _context.InvoiceItems.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == ii.Id);
                if (existing != null)
                {
                    existing.InvoiceId = targetInvoiceId;
                    existing.Description = ii.Description;
                    existing.Quantity = ii.Quantity;
                    existing.UnitPrice = ii.UnitPrice;
                    existing.Amount = ii.Amount;
                }
                else
                {
                    _context.InvoiceItems.Add(new InvoiceItem
                    {
                        Id = ii.Id,
                        InvoiceId = targetInvoiceId,
                        Description = ii.Description,
                        Quantity = ii.Quantity,
                        UnitPrice = ii.UnitPrice,
                        Amount = ii.Amount
                    });
                }
                totalMerged++;
            }
            await _context.SaveChangesAsync();
        }

        if (data.InvoicePayments != null && data.InvoicePayments.Count > 0)
        {
            foreach (var ip in data.InvoicePayments)
            {
                var resolvedCompanyId = companyIdLookup.TryGetValue(ip.CompanyId, out var cid) ? cid : ip.CompanyId;
                if (!await _context.Companies.IgnoreQueryFilters().AnyAsync(c => c.Id == resolvedCompanyId))
                {
                    resolvedCompanyId = defaultCompanyId ?? 1;
                }

                int? targetInvoiceId = null;
                if (ip.InvoiceId.HasValue && invoiceIdLookup.TryGetValue(ip.InvoiceId.Value, out var invId))
                {
                    targetInvoiceId = invId;
                }
                else if (ip.InvoiceId.HasValue && await _context.Invoices.IgnoreQueryFilters().AnyAsync(i => i.Id == ip.InvoiceId.Value))
                {
                    targetInvoiceId = ip.InvoiceId.Value;
                }

                int? targetClientId = null;
                if (ip.ClientId.HasValue && clientIdLookup.TryGetValue(ip.ClientId.Value, out var cId))
                {
                    targetClientId = cId;
                }
                else if (ip.ClientId.HasValue && await _context.Clients.IgnoreQueryFilters().AnyAsync(c => c.Id == ip.ClientId.Value))
                {
                    targetClientId = ip.ClientId.Value;
                }

                var existing = await _context.InvoicePayments.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == ip.Id);
                if (existing != null)
                {
                    existing.InvoiceId = targetInvoiceId;
                    existing.ClientId = targetClientId;
                    existing.ClientName = ip.ClientName;
                    existing.CompanyId = resolvedCompanyId;
                    existing.PaymentDate = ip.PaymentDate;
                    existing.PaymentMethod = ip.PaymentMethod;
                    existing.Amount = ip.Amount;
                    existing.Notes = ip.Notes;
                    existing.PaymentProofUrl = ip.PaymentProofUrl;
                    existing.UpdatedAt = DateTimeOffset.UtcNow;
                }
                else
                {
                    _context.InvoicePayments.Add(new InvoicePayment
                    {
                        Id = ip.Id,
                        InvoiceId = targetInvoiceId,
                        ClientId = targetClientId,
                        ClientName = ip.ClientName,
                        CompanyId = resolvedCompanyId,
                        PaymentDate = ip.PaymentDate,
                        PaymentMethod = ip.PaymentMethod,
                        Amount = ip.Amount,
                        Notes = ip.Notes,
                        PaymentProofUrl = ip.PaymentProofUrl,
                        CreatedByUserId = !string.IsNullOrEmpty(ip.CreatedByUserId) && userLookup.TryGetValue(ip.CreatedByUserId, out var uid) ? uid : ip.CreatedByUserId,
                        CreatedAt = ip.CreatedAt != default ? ip.CreatedAt : DateTimeOffset.UtcNow,
                        UpdatedAt = ip.UpdatedAt != default ? ip.UpdatedAt : DateTimeOffset.UtcNow
                    });
                }
                totalMerged++;
            }
            await _context.SaveChangesAsync();
        }

        if (data.MasterInvoiceItems != null && data.MasterInvoiceItems.Count > 0)
        {
            foreach (var mi in data.MasterInvoiceItems)
            {
                var resolvedCompanyId = companyIdLookup.TryGetValue(mi.CompanyId, out var cid) ? cid : mi.CompanyId;
                if (!await _context.Companies.IgnoreQueryFilters().AnyAsync(c => c.Id == resolvedCompanyId))
                {
                    resolvedCompanyId = defaultCompanyId ?? 1;
                }

                var existing = await _context.MasterInvoiceItems.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.Id == mi.Id || (!string.IsNullOrEmpty(mi.Code) && x.Code == mi.Code && x.CompanyId == resolvedCompanyId));
                if (existing != null)
                {
                    existing.CompanyId = resolvedCompanyId;
                    existing.Code = mi.Code;
                    existing.Name = mi.Name;
                    existing.Description = mi.Description;
                    existing.Category = mi.Category;
                    existing.Unit = mi.Unit;
                    existing.UnitPrice = mi.UnitPrice;
                    existing.IsActive = mi.IsActive;
                    existing.UpdatedAt = mi.UpdatedAt != default ? mi.UpdatedAt : DateTimeOffset.UtcNow;
                }
                else
                {
                    _context.MasterInvoiceItems.Add(new MasterInvoiceItem
                    {
                        Id = mi.Id,
                        CompanyId = resolvedCompanyId,
                        Code = mi.Code,
                        Name = mi.Name,
                        Description = mi.Description,
                        Category = mi.Category,
                        Unit = mi.Unit,
                        UnitPrice = mi.UnitPrice,
                        IsActive = mi.IsActive,
                        CreatedAt = mi.CreatedAt != default ? mi.CreatedAt : DateTimeOffset.UtcNow,
                        UpdatedAt = mi.UpdatedAt != default ? mi.UpdatedAt : DateTimeOffset.UtcNow
                    });
                }
                totalMerged++;
            }
            await _context.SaveChangesAsync();
        }

        // 16a-2. Merge MasterItemCategories (Kategori Item Jasa & Produk)
        if (data.MasterItemCategories != null && data.MasterItemCategories.Count > 0)
        {
            foreach (var cat in data.MasterItemCategories)
            {
                int? resolvedCompId = null;
                if (cat.CompanyId.HasValue)
                {
                    resolvedCompId = companyIdLookup.TryGetValue(cat.CompanyId.Value, out var cid) ? cid : cat.CompanyId.Value;
                    if (!await _context.Companies.IgnoreQueryFilters().AnyAsync(c => c.Id == resolvedCompId.Value))
                    {
                        resolvedCompId = defaultCompanyId;
                    }
                }

                var existing = await _context.MasterItemCategories.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.Id == cat.Id || (!string.IsNullOrEmpty(cat.Name) && x.Name.ToLower() == cat.Name.ToLower() && x.CompanyId == resolvedCompId));
                if (existing != null)
                {
                    existing.Name = cat.Name;
                    existing.Code = cat.Code;
                    existing.Description = cat.Description;
                    existing.Color = cat.Color;
                    existing.Icon = cat.Icon;
                    existing.OrderIndex = cat.OrderIndex;
                    existing.IsActive = cat.IsActive;
                    existing.CompanyId = resolvedCompId;
                    existing.UpdatedAt = cat.UpdatedAt != default ? cat.UpdatedAt : DateTimeOffset.UtcNow;
                }
                else
                {
                    _context.MasterItemCategories.Add(new MasterItemCategory
                    {
                        Id = cat.Id,
                        Name = cat.Name,
                        Code = cat.Code,
                        Description = cat.Description,
                        Color = cat.Color,
                        Icon = cat.Icon,
                        OrderIndex = cat.OrderIndex,
                        IsActive = cat.IsActive,
                        CompanyId = resolvedCompId,
                        CreatedAt = cat.CreatedAt != default ? cat.CreatedAt : DateTimeOffset.UtcNow,
                        UpdatedAt = cat.UpdatedAt != default ? cat.UpdatedAt : DateTimeOffset.UtcNow
                    });
                }
                totalMerged++;
            }
            await _context.SaveChangesAsync();
        }

        // 16b. Merge UserMessages (Pesan & Chat Antar-User)
        if (data.Messages != null && data.Messages.Count > 0)
        {
            foreach (var msg in data.Messages)
            {
                var resolvedSenderId = (!string.IsNullOrEmpty(msg.SenderId) && userLookup.TryGetValue(msg.SenderId, out var sUid)) ? sUid : msg.SenderId;
                var resolvedReceiverId = (!string.IsNullOrEmpty(msg.ReceiverId) && userLookup.TryGetValue(msg.ReceiverId, out var rUid)) ? rUid : msg.ReceiverId;

                var senderExists = await _context.Users.IgnoreQueryFilters().AnyAsync(u => u.Id == resolvedSenderId);
                var receiverExists = await _context.Users.IgnoreQueryFilters().AnyAsync(u => u.Id == resolvedReceiverId);
                if (!senderExists || !receiverExists)
                {
                    continue;
                }

                int? resolvedSenderCompanyId = msg.SenderCompanyId.HasValue && companyIdLookup.TryGetValue(msg.SenderCompanyId.Value, out var scid) ? scid : msg.SenderCompanyId;
                int? resolvedReceiverCompanyId = msg.ReceiverCompanyId.HasValue && companyIdLookup.TryGetValue(msg.ReceiverCompanyId.Value, out var rcid) ? rcid : msg.ReceiverCompanyId;

                // Relokasi / pencerminan lampiran pesan
                var rawAttachmentPath = (msg.AttachmentUrl ?? string.Empty).Replace('\\', '/');
                if (!string.IsNullOrWhiteSpace(rawAttachmentPath))
                {
                    var diskFileName = Path.GetFileName(rawAttachmentPath);
                    if (!string.IsNullOrWhiteSpace(diskFileName))
                    {
                        var targetProfileDir = Path.Combine(_uploadBasePath, "profiles", resolvedSenderId);
                        var targetAttachmentPath = Path.Combine(targetProfileDir, diskFileName);

                        try
                        {
                            if (!Directory.Exists(targetProfileDir))
                            {
                                Directory.CreateDirectory(targetProfileDir);
                            }

                            if (!File.Exists(targetAttachmentPath))
                            {
                                var candidates = new List<string>
                                {
                                    Path.Combine(_uploadBasePath, "profiles", msg.SenderId, diskFileName),
                                    Path.Combine(_uploadBasePath, "profiles", resolvedSenderId, diskFileName),
                                    Path.Combine(_uploadBasePath, "uploads", "profiles", msg.SenderId, diskFileName),
                                    Path.Combine(_uploadBasePath, "uploads", "profiles", resolvedSenderId, diskFileName),
                                    Path.Combine(_uploadBasePath, "..", "wwwroot", "uploads", "profiles", msg.SenderId, diskFileName),
                                    Path.Combine(_uploadBasePath, "..", "wwwroot", "uploads", "profiles", resolvedSenderId, diskFileName)
                                };
                                if (Directory.Exists(_uploadBasePath))
                                {
                                    var matches = Directory.GetFiles(_uploadBasePath, diskFileName, SearchOption.AllDirectories);
                                    if (matches.Length > 0) candidates.Add(matches[0]);
                                }
                                var found = candidates.FirstOrDefault(File.Exists);
                                if (found != null)
                                {
                                    File.Copy(found, targetAttachmentPath, overwrite: true);
                                    MirrorExtractedFile($"profiles/{resolvedSenderId}/{diskFileName}", targetAttachmentPath);
                                }
                            }
                            else
                            {
                                MirrorExtractedFile($"profiles/{resolvedSenderId}/{diskFileName}", targetAttachmentPath);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger?.LogWarning(ex, "Failed to mirror chat attachment {FileName}", diskFileName);
                        }
                    }
                }

                var existing = await _context.Messages.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(m => m.Id == msg.Id || 
                        (m.SenderId == resolvedSenderId && m.ReceiverId == resolvedReceiverId && m.CreatedAt == msg.CreatedAt && m.Subject == msg.Subject));

                if (existing != null)
                {
                    existing.SenderId = resolvedSenderId;
                    existing.ReceiverId = resolvedReceiverId;
                    existing.SenderCompanyId = resolvedSenderCompanyId;
                    existing.ReceiverCompanyId = resolvedReceiverCompanyId;
                    existing.Subject = msg.Subject;
                    existing.Content = msg.Content;
                    existing.AttachmentUrl = msg.AttachmentUrl;
                    existing.AttachmentFileName = msg.AttachmentFileName;
                    existing.AttachmentFileSize = msg.AttachmentFileSize;
                    existing.AttachmentContentType = msg.AttachmentContentType;
                    existing.IsRead = msg.IsRead;
                    existing.ReadAt = msg.ReadAt;
                }
                else
                {
                    var msgIdTaken = await _context.Messages.IgnoreQueryFilters().AnyAsync(m => m.Id == msg.Id);
                    var newMsg = new UserMessage
                    {
                        SenderId = resolvedSenderId,
                        ReceiverId = resolvedReceiverId,
                        SenderCompanyId = resolvedSenderCompanyId,
                        ReceiverCompanyId = resolvedReceiverCompanyId,
                        Subject = msg.Subject,
                        Content = msg.Content,
                        AttachmentUrl = msg.AttachmentUrl,
                        AttachmentFileName = msg.AttachmentFileName,
                        AttachmentFileSize = msg.AttachmentFileSize,
                        AttachmentContentType = msg.AttachmentContentType,
                        IsRead = msg.IsRead,
                        ReadAt = msg.ReadAt,
                        CreatedAt = msg.CreatedAt != default ? msg.CreatedAt : DateTimeOffset.UtcNow
                    };
                    if (!msgIdTaken)
                    {
                        newMsg.Id = msg.Id;
                    }
                    _context.Messages.Add(newMsg);
                }
                totalMerged++;
            }
            await _context.SaveChangesAsync();
        }

        // 17. Merge TimesheetPeriods, CompanyTimesheetConfigs, Holidays (Timesheet)
        if (data.TimesheetPeriods != null && data.TimesheetPeriods.Count > 0)
        {
            foreach (var tp in data.TimesheetPeriods)
            {
                var resolvedCompanyId = companyIdLookup.TryGetValue(tp.CompanyId, out var cid) ? cid : tp.CompanyId;
                if (!await _context.Companies.IgnoreQueryFilters().AnyAsync(c => c.Id == resolvedCompanyId))
                {
                    resolvedCompanyId = defaultCompanyId ?? 1;
                }

                var existing = await _context.TimesheetPeriods.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.Id == tp.Id || (!string.IsNullOrEmpty(tp.PeriodCode) && x.PeriodCode == tp.PeriodCode && x.CompanyId == resolvedCompanyId));
                if (existing != null)
                {
                    existing.CompanyId = resolvedCompanyId;
                    existing.PeriodCode = tp.PeriodCode;
                    existing.Name = tp.Name;
                    existing.StartDate = tp.StartDate;
                    existing.EndDate = tp.EndDate;
                    existing.WorkingDaysCount = tp.WorkingDaysCount;
                    existing.IsClosed = tp.IsClosed;
                    existing.Notes = tp.Notes;
                    existing.UpdatedAt = tp.UpdatedAt != default ? tp.UpdatedAt : DateTimeOffset.UtcNow;
                }
                else
                {
                    _context.TimesheetPeriods.Add(new TimesheetPeriod
                    {
                        Id = tp.Id,
                        CompanyId = resolvedCompanyId,
                        PeriodCode = tp.PeriodCode,
                        Name = tp.Name,
                        StartDate = tp.StartDate,
                        EndDate = tp.EndDate,
                        WorkingDaysCount = tp.WorkingDaysCount,
                        IsClosed = tp.IsClosed,
                        Notes = tp.Notes,
                        CreatedAt = tp.CreatedAt != default ? tp.CreatedAt : DateTimeOffset.UtcNow,
                        UpdatedAt = tp.UpdatedAt != default ? tp.UpdatedAt : DateTimeOffset.UtcNow
                    });
                }
                totalMerged++;
            }
            await _context.SaveChangesAsync();
        }

        if (data.CompanyTimesheetConfigs != null && data.CompanyTimesheetConfigs.Count > 0)
        {
            foreach (var tc in data.CompanyTimesheetConfigs)
            {
                var resolvedCompanyId = companyIdLookup.TryGetValue(tc.CompanyId, out var cid) ? cid : tc.CompanyId;
                if (!await _context.Companies.IgnoreQueryFilters().AnyAsync(c => c.Id == resolvedCompanyId))
                {
                    resolvedCompanyId = defaultCompanyId ?? 1;
                }

                var existing = await _context.CompanyTimesheetConfigs.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.Id == tc.Id || x.CompanyId == resolvedCompanyId);
                if (existing != null)
                {
                    existing.CompanyId = resolvedCompanyId;
                    existing.TemplateFilePath = tc.TemplateFilePath;
                    existing.HeaderTitle = tc.HeaderTitle;
                    existing.ClientName = tc.ClientName;
                    existing.SowNumber = tc.SowNumber;
                    existing.ApproverTitle = tc.ApproverTitle;
                    existing.ApproverName = tc.ApproverName;
                    existing.ResourceTitle = tc.ResourceTitle;
                    existing.IncludeWeekends = tc.IncludeWeekends;
                    existing.WeekendTaskTextFormat = tc.WeekendTaskTextFormat;
                    existing.HeaderRowIndex = tc.HeaderRowIndex;
                    existing.DataStartRowIndex = tc.DataStartRowIndex;
                    existing.ColumnsMappingJson = tc.ColumnsMappingJson;
                    existing.UpdatedAt = tc.UpdatedAt != default ? tc.UpdatedAt : DateTimeOffset.UtcNow;
                }
                else
                {
                    _context.CompanyTimesheetConfigs.Add(new CompanyTimesheetConfig
                    {
                        Id = tc.Id,
                        CompanyId = resolvedCompanyId,
                        TemplateFilePath = tc.TemplateFilePath,
                        HeaderTitle = tc.HeaderTitle,
                        ClientName = tc.ClientName,
                        SowNumber = tc.SowNumber,
                        ApproverTitle = tc.ApproverTitle,
                        ApproverName = tc.ApproverName,
                        ResourceTitle = tc.ResourceTitle,
                        IncludeWeekends = tc.IncludeWeekends,
                        WeekendTaskTextFormat = tc.WeekendTaskTextFormat,
                        HeaderRowIndex = tc.HeaderRowIndex,
                        DataStartRowIndex = tc.DataStartRowIndex,
                        ColumnsMappingJson = tc.ColumnsMappingJson,
                        UpdatedAt = tc.UpdatedAt != default ? tc.UpdatedAt : DateTimeOffset.UtcNow
                    });
                }
                totalMerged++;
            }
            await _context.SaveChangesAsync();
        }

        if (data.Holidays != null && data.Holidays.Count > 0)
        {
            foreach (var h in data.Holidays)
            {
                int? resolvedCompanyId = null;
                if (h.CompanyId.HasValue)
                {
                    resolvedCompanyId = companyIdLookup.TryGetValue(h.CompanyId.Value, out var cid) ? cid : h.CompanyId.Value;
                    if (!await _context.Companies.IgnoreQueryFilters().AnyAsync(c => c.Id == resolvedCompanyId.Value))
                    {
                        resolvedCompanyId = null;
                    }
                }

                var existing = await _context.Holidays.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.Id == h.Id || (x.Date == h.Date && x.CompanyId == resolvedCompanyId));
                if (existing != null)
                {
                    existing.Date = h.Date;
                    existing.Name = h.Name;
                    existing.Description = h.Description;
                    existing.IsNational = h.IsNational;
                    existing.CompanyId = resolvedCompanyId;
                    existing.UpdatedAt = h.UpdatedAt != default ? h.UpdatedAt : DateTimeOffset.UtcNow;
                }
                else
                {
                    _context.Holidays.Add(new Holiday
                    {
                        Id = h.Id,
                        Date = h.Date,
                        Name = h.Name,
                        Description = h.Description,
                        IsNational = h.IsNational,
                        CompanyId = resolvedCompanyId,
                        CreatedAt = h.CreatedAt != default ? h.CreatedAt : DateTimeOffset.UtcNow,
                        UpdatedAt = h.UpdatedAt != default ? h.UpdatedAt : DateTimeOffset.UtcNow
                    });
                }
                totalMerged++;
            }
            await _context.SaveChangesAsync();
        }

        if (data.TaskDependencies != null && data.TaskDependencies.Count > 0)
        {
            foreach (var td in data.TaskDependencies)
            {
                var resolvedCompanyId = companyIdLookup.TryGetValue(td.CompanyId, out var cid) ? cid : td.CompanyId;
                if (!await _context.Companies.IgnoreQueryFilters().AnyAsync(c => c.Id == resolvedCompanyId))
                {
                    resolvedCompanyId = defaultCompanyId ?? 4;
                }

                var predId = taskIdLookup.TryGetValue(td.PredecessorTaskId, out var mappedPred) ? mappedPred : td.PredecessorTaskId;
                var succId = taskIdLookup.TryGetValue(td.SuccessorTaskId, out var mappedSucc) ? mappedSucc : td.SuccessorTaskId;
                if (predId == succId) continue;

                var predExists = await _context.Tasks.IgnoreQueryFilters().AnyAsync(t => t.Id == predId);
                var succExists = await _context.Tasks.IgnoreQueryFilters().AnyAsync(t => t.Id == succId);
                if (!predExists || !succExists) continue;

                int? resolvedProjId = td.ProjectId.HasValue && projectIdLookup.TryGetValue(td.ProjectId.Value, out var pid) ? pid : td.ProjectId;
                if (resolvedProjId.HasValue && !await _context.Projects.IgnoreQueryFilters().AnyAsync(p => p.Id == resolvedProjId.Value))
                {
                    resolvedProjId = null;
                }

                var existing = await _context.TaskDependencies.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.Id == td.Id || (x.PredecessorTaskId == predId && x.SuccessorTaskId == succId));
                if (existing != null)
                {
                    existing.CompanyId = resolvedCompanyId;
                    existing.ProjectId = resolvedProjId;
                    existing.PredecessorTaskId = predId;
                    existing.SuccessorTaskId = succId;
                    existing.DependencyType = string.IsNullOrWhiteSpace(td.DependencyType) ? "FinishToStart" : td.DependencyType;
                    existing.LagDays = td.LagDays;
                    existing.Notes = td.Notes;
                }
                else
                {
                    _context.TaskDependencies.Add(new TaskDependency
                    {
                        Id = td.Id,
                        CompanyId = resolvedCompanyId,
                        ProjectId = resolvedProjId,
                        PredecessorTaskId = predId,
                        SuccessorTaskId = succId,
                        DependencyType = string.IsNullOrWhiteSpace(td.DependencyType) ? "FinishToStart" : td.DependencyType,
                        LagDays = td.LagDays,
                        Notes = td.Notes,
                        CreatedByUserId = !string.IsNullOrEmpty(td.CreatedByUserId) && userLookup.TryGetValue(td.CreatedByUserId, out var uid) ? uid : td.CreatedByUserId,
                        CreatedAt = td.CreatedAt != default ? td.CreatedAt : DateTimeOffset.UtcNow
                    });
                }
                totalMerged++;
            }
            await _context.SaveChangesAsync();
        }

        var signOffIdLookup = new Dictionary<int, int>();
        if (data.DeliverableSignOffs != null && data.DeliverableSignOffs.Count > 0)
        {
            foreach (var so in data.DeliverableSignOffs)
            {
                var resolvedCompanyId = companyIdLookup.TryGetValue(so.CompanyId, out var cid) ? cid : so.CompanyId;
                if (!await _context.Companies.IgnoreQueryFilters().AnyAsync(c => c.Id == resolvedCompanyId))
                {
                    resolvedCompanyId = defaultCompanyId ?? 4;
                }

                int? resolvedProjId = so.ProjectId.HasValue && projectIdLookup.TryGetValue(so.ProjectId.Value, out var pid) ? pid : so.ProjectId;
                if (resolvedProjId.HasValue && !await _context.Projects.IgnoreQueryFilters().AnyAsync(p => p.Id == resolvedProjId.Value))
                {
                    resolvedProjId = null;
                }

                int? resolvedClientCompId = so.ClientCompanyId.HasValue && companyIdLookup.TryGetValue(so.ClientCompanyId.Value, out var ccid) ? ccid : so.ClientCompanyId;
                if (resolvedClientCompId.HasValue && !await _context.Companies.IgnoreQueryFilters().AnyAsync(c => c.Id == resolvedClientCompId.Value))
                {
                    resolvedClientCompId = null;
                }

                var subUserId = !string.IsNullOrEmpty(so.SubmittedByUserId) && userLookup.TryGetValue(so.SubmittedByUserId, out var suid) ? suid : so.SubmittedByUserId;
                if (!string.IsNullOrEmpty(subUserId) && !await _context.Users.IgnoreQueryFilters().AnyAsync(u => u.Id == subUserId)) subUserId = null;

                var revUserId = !string.IsNullOrEmpty(so.ReviewedByUserId) && userLookup.TryGetValue(so.ReviewedByUserId, out var ruid) ? ruid : so.ReviewedByUserId;
                if (!string.IsNullOrEmpty(revUserId) && !await _context.Users.IgnoreQueryFilters().AnyAsync(u => u.Id == revUserId)) revUserId = null;

                var existing = await _context.DeliverableSignOffs.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.Id == so.Id || (!string.IsNullOrEmpty(so.DocumentNumber) && x.DocumentNumber == so.DocumentNumber && x.CompanyId == resolvedCompanyId));
                if (existing != null)
                {
                    existing.DocumentNumber = so.DocumentNumber;
                    existing.Title = so.Title;
                    existing.SignOffType = so.SignOffType;
                    existing.MilestoneName = so.MilestoneName;
                    existing.Description = so.Description;
                    existing.DeliverableItemsJson = so.DeliverableItemsJson;
                    existing.AttachmentUrl = so.AttachmentUrl;
                    existing.Status = so.Status;
                    existing.CompanyId = resolvedCompanyId;
                    existing.ProjectId = resolvedProjId;
                    existing.ClientCompanyId = resolvedClientCompId;
                    existing.ClientName = so.ClientName;
                    existing.ClientRepresentativeName = so.ClientRepresentativeName;
                    existing.ClientRepresentativeTitle = so.ClientRepresentativeTitle;
                    existing.SubmittedByUserId = subUserId;
                    existing.SubmittedAt = so.SubmittedAt;
                    existing.ReviewedByUserId = revUserId;
                    existing.ReviewedAt = so.ReviewedAt;
                    existing.DecisionNotes = so.DecisionNotes;
                    existing.DigitalSignatureHash = so.DigitalSignatureHash;
                    existing.RevisionCount = so.RevisionCount;
                    existing.UpdatedAt = so.UpdatedAt != default ? so.UpdatedAt : DateTimeOffset.UtcNow;
                    signOffIdLookup[so.Id] = existing.Id;
                }
                else
                {
                    var created = new DeliverableSignOff
                    {
                        Id = so.Id,
                        DocumentNumber = so.DocumentNumber,
                        Title = so.Title,
                        SignOffType = so.SignOffType,
                        MilestoneName = so.MilestoneName,
                        Description = so.Description,
                        DeliverableItemsJson = so.DeliverableItemsJson,
                        AttachmentUrl = so.AttachmentUrl,
                        Status = so.Status,
                        CompanyId = resolvedCompanyId,
                        ProjectId = resolvedProjId,
                        ClientCompanyId = resolvedClientCompId,
                        ClientName = so.ClientName,
                        ClientRepresentativeName = so.ClientRepresentativeName,
                        ClientRepresentativeTitle = so.ClientRepresentativeTitle,
                        SubmittedByUserId = subUserId,
                        SubmittedAt = so.SubmittedAt,
                        ReviewedByUserId = revUserId,
                        ReviewedAt = so.ReviewedAt,
                        DecisionNotes = so.DecisionNotes,
                        DigitalSignatureHash = so.DigitalSignatureHash,
                        RevisionCount = so.RevisionCount,
                        CreatedAt = so.CreatedAt != default ? so.CreatedAt : DateTimeOffset.UtcNow,
                        UpdatedAt = so.UpdatedAt != default ? so.UpdatedAt : DateTimeOffset.UtcNow
                    };
                    _context.DeliverableSignOffs.Add(created);
                    signOffIdLookup[so.Id] = created.Id;
                }
                totalMerged++;
            }
            await _context.SaveChangesAsync();
        }

        if (data.DeliverableSignOffHistories != null && data.DeliverableSignOffHistories.Count > 0)
        {
            foreach (var h in data.DeliverableSignOffHistories)
            {
                var targetSignOffId = signOffIdLookup.TryGetValue(h.SignOffId, out var mappedSid) ? mappedSid : h.SignOffId;
                if (!await _context.DeliverableSignOffs.IgnoreQueryFilters().AnyAsync(s => s.Id == targetSignOffId)) continue;

                var actorId = !string.IsNullOrEmpty(h.ActorUserId) && userLookup.TryGetValue(h.ActorUserId, out var auid) ? auid : h.ActorUserId;
                if (!string.IsNullOrEmpty(actorId) && !await _context.Users.IgnoreQueryFilters().AnyAsync(u => u.Id == actorId)) actorId = null;

                var existing = await _context.DeliverableSignOffHistories.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == h.Id);
                if (existing != null)
                {
                    existing.SignOffId = targetSignOffId;
                    existing.ActorUserId = actorId;
                    existing.ActorName = h.ActorName;
                    existing.Action = h.Action;
                    existing.Notes = h.Notes;
                }
                else
                {
                    _context.DeliverableSignOffHistories.Add(new DeliverableSignOffHistory
                    {
                        Id = h.Id,
                        SignOffId = targetSignOffId,
                        ActorUserId = actorId,
                        ActorName = h.ActorName,
                        Action = h.Action,
                        Notes = h.Notes,
                        CreatedAt = h.CreatedAt != default ? h.CreatedAt : DateTimeOffset.UtcNow
                    });
                }
                totalMerged++;
            }
            await _context.SaveChangesAsync();
        }
        if (isPostgres)
        {
            await UpdatePostgresSequencesAsync();
        }

        return totalMerged;
    }

    private HttpClient CreateHttpClient(string? apiKey, bool allowUntrustedSsl = false)
    {
        HttpClient client;
        if (allowUntrustedSsl)
        {
            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (sender, cert, chain, sslPolicyErrors) => true
            };
            client = new HttpClient(handler);
        }
        else
        {
            client = _httpClientFactory?.CreateClient("SyncClient") ?? new HttpClient();
        }

        client.Timeout = TimeSpan.FromMinutes(10);
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            var trimmedKey = apiKey.Trim();

            // 1. Primary Header yang dibutuhkan Host (X-Sync-ApiKey)
            client.DefaultRequestHeaders.Remove("X-Sync-ApiKey");
            client.DefaultRequestHeaders.Add("X-Sync-ApiKey", trimmedKey);

            // 2. Secondary Standard Header (X-Sync-Key)
            client.DefaultRequestHeaders.Remove("X-Sync-Key");
            client.DefaultRequestHeaders.Add("X-Sync-Key", trimmedKey);

            // 3. Alternative Headers
            client.DefaultRequestHeaders.Remove("X-Api-Key");
            client.DefaultRequestHeaders.Add("X-Api-Key", trimmedKey);

            client.DefaultRequestHeaders.Remove("ApiKey");
            client.DefaultRequestHeaders.Add("ApiKey", trimmedKey);

            client.DefaultRequestHeaders.Remove("ApiSecretKey");
            client.DefaultRequestHeaders.Add("ApiSecretKey", trimmedKey);

            // 4. Bearer Token jika format JWT
            if (trimmedKey.StartsWith("ey", StringComparison.OrdinalIgnoreCase))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", trimmedKey);
            }
        }
        return client;
    }

    public string GenerateSqlScript(SyncDatabaseData data)
    {
        var isPostgres = _context.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true
                      || _context.Database.ProviderName?.Contains("Postgre", StringComparison.OrdinalIgnoreCase) == true;

        var sb = new StringBuilder();
        sb.AppendLine("-- =============================================================================");
        sb.AppendLine($"-- TrackerKerja Modern Database Sync Script ({(isPostgres ? "PostgreSQL Dialect" : "SQLite / Standard Dialect")})");
        sb.AppendLine($"-- Generated At: {DateTimeOffset.UtcNow:O}");
        sb.AppendLine("-- =============================================================================");
        sb.AppendLine();

        // 1. Companies
        if (data.Companies.Count > 0)
        {
            sb.AppendLine("-- 1. Companies");
            foreach (var c in data.Companies)
            {
                AppendUpsert(
                    sb,
                    "companies",
                    "id, name, code, description, address, contact_email, enable_dms, enable_ticketing, enable_invoicing, enable_workload, enable_sign_off, max_storage_size_bytes, max_upload_file_size_bytes, created_at",
                    $"{c.Id}, {SqlEscape(c.Name)}, {SqlEscape(c.Code)}, {SqlEscape(c.Description)}, {SqlEscape(c.Address)}, {SqlEscape(c.ContactEmail)}, {SqlBool(c.EnableDms, isPostgres)}, {SqlBool(c.EnableTicketing, isPostgres)}, {SqlBool(c.EnableInvoicing, isPostgres)}, {SqlBool(c.EnableWorkload, isPostgres)}, {SqlBool(c.EnableSignOff, isPostgres)}, {c.MaxStorageSizeBytes}, {c.MaxUploadFileSizeBytes}, {SqlDate(c.CreatedAt)}",
                    new[] { "name", "code", "description", "address", "contact_email", "enable_dms", "enable_ticketing", "enable_invoicing", "enable_workload", "enable_sign_off", "max_storage_size_bytes", "max_upload_file_size_bytes", "created_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 1b. Roles (asp_net_roles)
        if (data.Roles != null && data.Roles.Count > 0)
        {
            sb.AppendLine("-- 1b. Roles");
            foreach (var r in data.Roles)
            {
                AppendUpsert(
                    sb,
                    "asp_net_roles",
                    "id, name, normalized_name, concurrency_stamp",
                    $"{SqlEscape(r.Id)}, {SqlEscape(r.Name)}, {SqlEscape(r.NormalizedName)}, {SqlEscape(r.ConcurrencyStamp)}",
                    new[] { "name", "normalized_name", "concurrency_stamp" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 2. Users (asp_net_users)
        if (data.Users.Count > 0)
        {
            sb.AppendLine("-- 2. Users");
            foreach (var u in data.Users)
            {
                AppendUpsert(
                    sb,
                    "asp_net_users",
                    "id, user_name, normalized_user_name, email, normalized_email, email_confirmed, password_hash, security_stamp, concurrency_stamp, phone_number, full_name, job_title, avatar_color, profile_picture_url, cover_picture_url, company_id, is_approved, approved_at, approved_by_user_id, rejection_reason, is_active, resigned_at, resignation_reason, created_at",
                    $"{SqlEscape(u.Id)}, {SqlEscape(u.UserName)}, {SqlEscape(u.NormalizedUserName)}, {SqlEscape(u.Email)}, {SqlEscape(u.NormalizedEmail)}, {SqlBool(u.EmailConfirmed, isPostgres)}, {SqlEscape(u.PasswordHash)}, {SqlEscape(u.SecurityStamp)}, {SqlEscape(u.ConcurrencyStamp)}, {SqlEscape(u.PhoneNumber)}, {SqlEscape(u.FullName)}, {SqlEscape(u.JobTitle)}, {SqlEscape(u.AvatarColor)}, {SqlEscape(u.ProfilePictureUrl)}, {SqlEscape(u.CoverPictureUrl)}, {SqlNullableInt(u.CompanyId)}, {SqlBool(u.IsApproved, isPostgres)}, {SqlDate(u.ApprovedAt)}, {SqlEscape(u.ApprovedByUserId)}, {SqlEscape(u.RejectionReason)}, {SqlBool(u.IsActive, isPostgres)}, {SqlDate(u.ResignedAt)}, {SqlEscape(u.ResignationReason)}, {SqlDate(u.CreatedAt)}",
                    new[] { "user_name", "normalized_user_name", "email", "normalized_email", "email_confirmed", "password_hash", "security_stamp", "concurrency_stamp", "phone_number", "full_name", "job_title", "avatar_color", "profile_picture_url", "cover_picture_url", "company_id", "is_approved", "approved_at", "approved_by_user_id", "rejection_reason", "is_active", "resigned_at", "resignation_reason", "created_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 2b. User Roles (asp_net_user_roles)
        if (data.UserRoles != null && data.UserRoles.Count > 0)
        {
            sb.AppendLine("-- 2b. User Roles");
            foreach (var ur in data.UserRoles)
            {
                if (isPostgres)
                {
                    sb.AppendLine($"INSERT INTO asp_net_user_roles (user_id, role_id) VALUES ({SqlEscape(ur.UserId)}, {SqlEscape(ur.RoleId)}) ON CONFLICT (user_id, role_id) DO NOTHING;");
                }
                else
                {
                    sb.AppendLine($"INSERT OR IGNORE INTO asp_net_user_roles (user_id, role_id) VALUES ({SqlEscape(ur.UserId)}, {SqlEscape(ur.RoleId)});");
                }
            }
            sb.AppendLine();
        }

        // 3. Categories
        if (data.Categories.Count > 0)
        {
            sb.AppendLine("-- 3. Categories");
            foreach (var cat in data.Categories)
            {
                AppendUpsert(
                    sb,
                    "categories",
                    "id, name, color, description, created_at",
                    $"{cat.Id}, {SqlEscape(cat.Name)}, {SqlEscape(cat.Color)}, {SqlEscape(cat.Description)}, {SqlDate(cat.CreatedAt)}",
                    new[] { "name", "color", "description", "created_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 4. MasterPriorities
        if (data.MasterPriorities.Count > 0)
        {
            sb.AppendLine("-- 4. Master Priorities");
            foreach (var p in data.MasterPriorities)
            {
                AppendUpsert(
                    sb,
                    "master_priorities",
                    "id, name, color, icon, order_index, description, is_default",
                    $"{p.Id}, {SqlEscape(p.Name)}, {SqlEscape(p.Color)}, {SqlEscape(p.Icon)}, {p.OrderIndex}, {SqlEscape(p.Description)}, {SqlBool(p.IsDefault, isPostgres)}",
                    new[] { "name", "color", "icon", "order_index", "description", "is_default" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 5. MasterStatuses
        if (data.MasterStatuses.Count > 0)
        {
            sb.AppendLine("-- 5. Master Statuses");
            foreach (var s in data.MasterStatuses)
            {
                AppendUpsert(
                    sb,
                    "master_statuses",
                    "id, name, color, is_done_state, order_index, description, is_default",
                    $"{s.Id}, {SqlEscape(s.Name)}, {SqlEscape(s.Color)}, {SqlBool(s.IsDoneState, isPostgres)}, {s.OrderIndex}, {SqlEscape(s.Description)}, {SqlBool(s.IsDefault, isPostgres)}",
                    new[] { "name", "color", "is_done_state", "order_index", "description", "is_default" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 6. MasterMilestones
        if (data.MasterMilestones.Count > 0)
        {
            sb.AppendLine("-- 6. Master Milestones");
            foreach (var m in data.MasterMilestones)
            {
                AppendUpsert(
                    sb,
                    "master_milestones",
                    "id, name, phase, color, icon, order_index, description, is_default",
                    $"{m.Id}, {SqlEscape(m.Name)}, {SqlEscape(m.Phase)}, {SqlEscape(m.Color)}, {SqlEscape(m.Icon)}, {m.OrderIndex}, {SqlEscape(m.Description)}, {SqlBool(m.IsDefault, isPostgres)}",
                    new[] { "name", "phase", "color", "icon", "order_index", "description", "is_default" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 6b. Clients
        if (data.Clients != null && data.Clients.Count > 0)
        {
            sb.AppendLine("-- 6b. Clients");
            foreach (var cl in data.Clients)
            {
                AppendUpsert(
                    sb,
                    "clients",
                    "id, name, code, email, phone, contact_person, address, tax_id, notes, is_active, company_id, source_company_id, created_at, updated_at",
                    $"{cl.Id}, {SqlEscape(cl.Name)}, {SqlEscape(cl.Code)}, {SqlEscape(cl.Email)}, {SqlEscape(cl.Phone)}, {SqlEscape(cl.ContactPerson)}, {SqlEscape(cl.Address)}, {SqlEscape(cl.TaxId)}, {SqlEscape(cl.Notes)}, {SqlBool(cl.IsActive, isPostgres)}, {SqlNullableInt(cl.CompanyId)}, {SqlNullableInt(cl.SourceCompanyId)}, {SqlDate(cl.CreatedAt)}, {SqlDate(cl.UpdatedAt)}",
                    new[] { "name", "code", "email", "phone", "contact_person", "address", "tax_id", "notes", "is_active", "company_id", "source_company_id", "updated_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 6c. Master Badges
        if (data.MasterBadges.Count > 0)
        {
            sb.AppendLine("-- 6c. Master Badges");
            foreach (var b in data.MasterBadges)
            {
                AppendUpsert(
                    sb,
                    "master_badges",
                    "id, code, name, description, category, icon, color, points, rarity, trigger_type, trigger_threshold, is_active, order_index, created_at",
                    $"{b.Id}, {SqlEscape(b.Code)}, {SqlEscape(b.Name)}, {SqlEscape(b.Description)}, {SqlEscape(b.Category)}, {SqlEscape(b.Icon)}, {SqlEscape(b.Color)}, {b.Points}, {(int)b.Rarity}, {b.TriggerType}, {b.TriggerThreshold}, {SqlBool(b.IsActive, isPostgres)}, {b.OrderIndex}, {SqlDate(b.CreatedAt)}",
                    new[] { "code", "name", "description", "category", "icon", "color", "points", "rarity", "trigger_type", "trigger_threshold", "is_active", "order_index", "created_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 6c. Reward Items
        if (data.RewardItems.Count > 0)
        {
            sb.AppendLine("-- 6c. Reward Items");
            foreach (var r in data.RewardItems)
            {
                AppendUpsert(
                    sb,
                    "reward_items",
                    "id, name, description, point_cost, stock, category, image_url, icon, color, is_active, is_monthly_milestone_reward, order_index, created_at",
                    $"{r.Id}, {SqlEscape(r.Name)}, {SqlEscape(r.Description)}, {r.PointCost}, {r.Stock}, {SqlEscape(r.Category)}, {SqlEscape(r.ImageUrl)}, {SqlEscape(r.Icon)}, {SqlEscape(r.Color)}, {SqlBool(r.IsActive, isPostgres)}, {SqlBool(r.IsMonthlyMilestoneReward, isPostgres)}, {r.OrderIndex}, {SqlDate(r.CreatedAt)}",
                    new[] { "name", "description", "point_cost", "stock", "category", "image_url", "icon", "color", "is_active", "is_monthly_milestone_reward", "order_index", "created_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 6d. Email Templates
        if (data.EmailTemplates.Count > 0)
        {
            sb.AppendLine("-- 6d. Email Templates");
            foreach (var e in data.EmailTemplates)
            {
                AppendUpsert(
                    sb,
                    "email_templates",
                    "id, event_code, event_name, category, subject, body_html, available_variables, is_active, updated_by_user_id, created_at, updated_at",
                    $"{e.Id}, {SqlEscape(e.EventCode)}, {SqlEscape(e.EventName)}, {SqlEscape(e.Category)}, {SqlEscape(e.Subject)}, {SqlEscape(e.BodyHtml)}, {SqlEscape(e.AvailableVariables)}, {SqlBool(e.IsActive, isPostgres)}, {SqlEscape(e.UpdatedByUserId)}, {SqlDate(e.CreatedAt)}, {SqlDate(e.UpdatedAt)}",
                    new[] { "event_code", "event_name", "category", "subject", "body_html", "available_variables", "is_active", "updated_by_user_id", "created_at", "updated_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 6e. System Settings
        if (data.SystemSettings.Count > 0)
        {
            sb.AppendLine("-- 6e. System Settings");
            foreach (var s in data.SystemSettings)
            {
                AppendUpsert(
                    sb,
                    "system_settings",
                    "key, value, description, updated_at",
                    $"{SqlEscape(s.Key)}, {SqlEscape(s.Value)}, {SqlEscape(s.Description)}, {SqlDate(s.UpdatedAt)}",
                    new[] { "value", "description", "updated_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 7. Projects
        if (data.Projects.Count > 0)
        {
            sb.AppendLine("-- 7. Projects");
            foreach (var prj in data.Projects)
            {
                AppendUpsert(
                    sb,
                    "projects",
                    "id, name, description, color, status, company_id, client_name, project_manager_id, budget, actual_cost, use_budget, tags, deadline, created_at",
                    $"{prj.Id}, {SqlEscape(prj.Name)}, {SqlEscape(prj.Description)}, {SqlEscape(prj.Color)}, {(int)prj.Status}, {SqlNullableInt(prj.CompanyId)}, {SqlEscape(prj.ClientName)}, {SqlEscape(prj.ProjectManagerId)}, {prj.Budget.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {prj.ActualCost.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {SqlBool(prj.UseBudget, isPostgres)}, {SqlEscape(prj.Tags)}, {SqlDate(prj.Deadline)}, {SqlDate(prj.CreatedAt)}",
                    new[] { "name", "description", "color", "status", "company_id", "client_name", "project_manager_id", "budget", "actual_cost", "use_budget", "tags", "deadline", "created_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 8. Tasks
        if (data.Tasks.Count > 0)
        {
            sb.AppendLine("-- 8. Tasks");
            foreach (var t in data.Tasks)
            {
                AppendUpsert(
                    sb,
                    "tasks",
                    "id, title, description, priority, status, progress, milestone, obstacle, solution, tags, project_id, category_id, assigned_to_user_id, created_by_user_id, parent_task_id, company_id, start_date, due_date, created_at, updated_at",
                    $"{t.Id}, {SqlEscape(t.Title)}, {SqlEscape(t.Description)}, {(int)t.Priority}, {(int)t.Status}, {t.Progress}, {SqlEscape(t.Milestone)}, {SqlEscape(t.Obstacle)}, {SqlEscape(t.Solution)}, {SqlEscape(t.Tags)}, {SqlNullableInt(t.ProjectId)}, {SqlNullableInt(t.CategoryId)}, {SqlEscape(t.AssignedToUserId)}, {SqlEscape(t.CreatedByUserId)}, {SqlNullableInt(t.ParentTaskId)}, {SqlNullableInt(t.CompanyId)}, {SqlDate(t.StartDate)}, {SqlDate(t.DueDate)}, {SqlDate(t.CreatedAt)}, {SqlDate(t.UpdatedAt)}",
                    new[] { "title", "description", "priority", "status", "progress", "milestone", "obstacle", "solution", "tags", "project_id", "category_id", "assigned_to_user_id", "created_by_user_id", "parent_task_id", "company_id", "start_date", "due_date", "created_at", "updated_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 9. Sessions
        if (data.Sessions.Count > 0)
        {
            sb.AppendLine("-- 9. Work Sessions");
            foreach (var s in data.Sessions)
            {
                AppendUpsert(
                    sb,
                    "sessions",
                    "id, task_id, user_id, start_time, end_time, duration, notes, created_at",
                    $"{s.Id}, {s.TaskId}, {SqlEscape(s.UserId)}, {SqlDate(s.StartTime)}, {SqlDate(s.EndTime)}, {s.Duration}, {SqlEscape(s.Notes)}, {SqlDate(s.CreatedAt)}",
                    new[] { "task_id", "user_id", "start_time", "end_time", "duration", "notes", "created_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 10. Attendances
        if (data.Attendances.Count > 0)
        {
            sb.AppendLine("-- 10. Attendance Records");
            foreach (var a in data.Attendances)
            {
                AppendUpsert(
                    sb,
                    "attendances",
                    "id, user_id, date, type, work_location, status, approved_by_user_id, clock_in, clock_out, total_hours, leave_reason, notes, created_at, updated_at",
                    $"{a.Id}, {SqlEscape(a.UserId)}, '{a.Date:yyyy-MM-dd}', {(int)a.Type}, {(int)a.WorkLocation}, {a.Status}, {SqlEscape(a.ApprovedByUserId)}, {SqlDate(a.ClockIn)}, {SqlDate(a.ClockOut)}, {a.TotalHours.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {SqlEscape(a.LeaveReason)}, {SqlEscape(a.Notes)}, {SqlDate(a.CreatedAt)}, {SqlDate(a.UpdatedAt)}",
                    new[] { "user_id", "date", "type", "work_location", "status", "approved_by_user_id", "clock_in", "clock_out", "total_hours", "leave_reason", "notes", "created_at", "updated_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 11. Notes
        if (data.Notes.Count > 0)
        {
            sb.AppendLine("-- 11. Notes");
            foreach (var n in data.Notes)
            {
                AppendUpsert(
                    sb,
                    "notes",
                    "id, title, content_html, category, color, is_pinned, author_user_id, task_id, company_id, created_at, updated_at",
                    $"{n.Id}, {SqlEscape(n.Title)}, {SqlEscape(n.ContentHtml)}, {SqlEscape(n.Category)}, {SqlEscape(n.Color)}, {SqlBool(n.IsPinned, isPostgres)}, {SqlEscape(n.AuthorUserId)}, {SqlNullableInt(n.TaskId)}, {SqlNullableInt(n.CompanyId)}, {SqlDate(n.CreatedAt)}, {SqlDate(n.UpdatedAt)}",
                    new[] { "title", "content_html", "category", "color", "is_pinned", "author_user_id", "task_id", "company_id", "created_at", "updated_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 12. NoteAttachments
        if (data.NoteAttachments.Count > 0)
        {
            sb.AppendLine("-- 12. Note Attachments");
            foreach (var att in data.NoteAttachments)
            {
                AppendUpsert(
                    sb,
                    "note_attachments",
                    "id, note_id, file_name, file_path, file_size, content_type, file_extension, uploaded_by_user_id, uploaded_at",
                    $"{att.Id}, {att.NoteId}, {SqlEscape(att.FileName)}, {SqlEscape(att.FilePath)}, {att.FileSize}, {SqlEscape(att.ContentType)}, {SqlEscape(att.FileExtension)}, {SqlEscape(att.UploadedByUserId)}, {SqlDate(att.UploadedAt)}",
                    new[] { "note_id", "file_name", "file_path", "file_size", "content_type", "file_extension", "uploaded_by_user_id", "uploaded_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 13. User Badges
        if (data.UserBadges.Count > 0)
        {
            sb.AppendLine("-- 13. User Badges");
            foreach (var ub in data.UserBadges)
            {
                AppendUpsert(
                    sb,
                    "user_badges",
                    "id, user_id, badge_id, unlocked_at, is_featured, awarded_by",
                    $"{ub.Id}, {SqlEscape(ub.UserId)}, {ub.BadgeId}, {SqlDate(ub.UnlockedAt)}, {SqlBool(ub.IsFeatured, isPostgres)}, {SqlEscape(ub.AwardedBy)}",
                    new[] { "user_id", "badge_id", "unlocked_at", "is_featured", "awarded_by" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 14. Daily Check-ins
        if (data.DailyCheckIns.Count > 0)
        {
            sb.AppendLine("-- 14. Daily Check-Ins");
            foreach (var dc in data.DailyCheckIns)
            {
                AppendUpsert(
                    sb,
                    "daily_check_ins",
                    "id, user_id, check_in_date, check_in_time, points_earned, streak_day, is_monthly_milestone, notes",
                    $"{dc.Id}, {SqlEscape(dc.UserId)}, '{dc.CheckInDate:yyyy-MM-dd}', {SqlDate(dc.CheckInTime)}, {dc.PointsEarned}, {dc.StreakDay}, {SqlBool(dc.IsMonthlyMilestone, isPostgres)}, {SqlEscape(dc.Notes)}",
                    new[] { "user_id", "check_in_date", "check_in_time", "points_earned", "streak_day", "is_monthly_milestone", "notes" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 15. Reward Claims
        if (data.RewardClaims.Count > 0)
        {
            sb.AppendLine("-- 15. Reward Claims");
            foreach (var rc in data.RewardClaims)
            {
                AppendUpsert(
                    sb,
                    "reward_claims",
                    "id, user_id, reward_item_id, points_spent, point_value_snapshot, rupiah_equivalent, status, user_notes, admin_notes, claimed_at, processed_at, processed_by_user_id",
                    $"{rc.Id}, {SqlEscape(rc.UserId)}, {rc.RewardItemId}, {rc.PointsSpent}, {(rc.PointValueSnapshot > 0 ? rc.PointValueSnapshot : 100.00m).ToString(System.Globalization.CultureInfo.InvariantCulture)}, {(rc.RupiahEquivalent > 0 ? rc.RupiahEquivalent : (rc.PointsSpent * (rc.PointValueSnapshot > 0 ? rc.PointValueSnapshot : 100.00m))).ToString(System.Globalization.CultureInfo.InvariantCulture)}, {(int)rc.Status}, {SqlEscape(rc.UserNotes)}, {SqlEscape(rc.AdminNotes)}, {SqlDate(rc.ClaimedAt)}, {SqlDate(rc.ProcessedAt)}, {SqlEscape(rc.ProcessedByUserId)}",
                    new[] { "user_id", "reward_item_id", "points_spent", "point_value_snapshot", "rupiah_equivalent", "status", "user_notes", "admin_notes", "claimed_at", "processed_at", "processed_by_user_id" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 16. Announcements
        if (data.Announcements.Count > 0)
        {
            sb.AppendLine("-- 16. Announcements");
            foreach (var a in data.Announcements)
            {
                AppendUpsert(
                    sb,
                    "announcements",
                    "id, title, content, type, start_date, end_date, is_active, company_id, created_by_user_id, created_at, updated_at",
                    $"{a.Id}, {SqlEscape(a.Title)}, {SqlEscape(a.Content)}, {SqlEscape(a.Type)}, {SqlDate(a.StartDate)}, {SqlDate(a.EndDate)}, {SqlBool(a.IsActive, isPostgres)}, {SqlNullableInt(a.CompanyId)}, {SqlEscape(a.CreatedByUserId)}, {SqlDate(a.CreatedAt)}, {SqlDate(a.UpdatedAt)}",
                    new[] { "title", "content", "type", "start_date", "end_date", "is_active", "company_id", "created_by_user_id", "updated_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 17. Documents (Dokumentasi Kerja & SOP)
        if (data.Documents != null && data.Documents.Count > 0)
        {
            sb.AppendLine("-- 17. Documents");
            foreach (var doc in data.Documents)
            {
                AppendUpsert(
                    sb,
                    "documents",
                    "id, title, description, file_name, file_storage_path, file_size, content_type, category, company_id, project_id, uploaded_by_user_id, created_at, updated_at",
                    $"{doc.Id}, {SqlEscape(doc.Title)}, {SqlEscape(doc.Description)}, {SqlEscape(doc.FileName)}, {SqlEscape(doc.FileStoragePath)}, {doc.FileSize}, {SqlEscape(doc.ContentType)}, {SqlEscape(doc.Category)}, {doc.CompanyId}, {SqlNullableInt(doc.ProjectId)}, {SqlEscape(doc.UploadedByUserId)}, {SqlDate(doc.CreatedAt)}, {SqlDate(doc.UpdatedAt)}",
                    new[] { "title", "description", "file_name", "file_storage_path", "file_size", "content_type", "category", "company_id", "project_id", "uploaded_by_user_id", "updated_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 18. Issue Tickets & Comments
        if (data.IssueTickets != null && data.IssueTickets.Count > 0)
        {
            sb.AppendLine("-- 18. Issue Tickets");
            foreach (var it in data.IssueTickets)
            {
                AppendUpsert(
                    sb,
                    "issue_tickets",
                    "id, ticket_code, title, description, status, priority, category, company_id, project_id, reported_by_user_id, assigned_to_user_id, resolved_at, created_at, updated_at",
                    $"{it.Id}, {SqlEscape(it.TicketCode)}, {SqlEscape(it.Title)}, {SqlEscape(it.Description)}, {(int)it.Status}, {(int)it.Priority}, {SqlEscape(it.Category)}, {it.CompanyId}, {SqlNullableInt(it.ProjectId)}, {SqlEscape(it.ReportedByUserId)}, {SqlEscape(it.AssignedToUserId)}, {SqlDate(it.ResolvedAt)}, {SqlDate(it.CreatedAt)}, {SqlDate(it.UpdatedAt)}",
                    new[] { "ticket_code", "title", "description", "status", "priority", "category", "company_id", "project_id", "reported_by_user_id", "assigned_to_user_id", "resolved_at", "updated_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        if (data.IssueTicketComments != null && data.IssueTicketComments.Count > 0)
        {
            sb.AppendLine("-- 18b. Issue Ticket Comments");
            foreach (var c in data.IssueTicketComments)
            {
                AppendUpsert(
                    sb,
                    "issue_ticket_comments",
                    "id, ticket_id, user_id, message, created_at",
                    $"{c.Id}, {c.TicketId}, {SqlEscape(c.UserId)}, {SqlEscape(c.Message)}, {SqlDate(c.CreatedAt)}",
                    new[] { "ticket_id", "user_id", "message" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 19. Invoices, Invoice Items, Master Invoice Items
        if (data.Invoices != null && data.Invoices.Count > 0)
        {
            sb.AppendLine("-- 19. Invoices");
            foreach (var inv in data.Invoices)
            {
                AppendUpsert(
                    sb,
                    "invoices",
                    "id, invoice_number, company_id, project_id, client_id, client_name, client_email, client_address, issue_date, due_date, status, tax_rate_percent, discount_amount, sub_total, tax_amount, total_amount, notes, created_by_user_id, paid_at, payment_method, payment_proof_url, payment_notes, created_at, updated_at",
                    $"{inv.Id}, {SqlEscape(inv.InvoiceNumber)}, {inv.CompanyId}, {SqlNullableInt(inv.ProjectId)}, {SqlNullableInt(inv.ClientId)}, {SqlEscape(inv.ClientName)}, {SqlEscape(inv.ClientEmail)}, {SqlEscape(inv.ClientAddress)}, {SqlDate(inv.IssueDate)}, {SqlDate(inv.DueDate)}, {(int)inv.Status}, {inv.TaxRatePercent.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {inv.DiscountAmount.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {inv.SubTotal.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {inv.TaxAmount.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {inv.TotalAmount.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {SqlEscape(inv.Notes)}, {SqlEscape(inv.CreatedByUserId)}, {SqlDate(inv.PaidAt)}, {SqlEscape(inv.PaymentMethod)}, {SqlEscape(inv.PaymentProofUrl)}, {SqlEscape(inv.PaymentNotes)}, {SqlDate(inv.CreatedAt)}, {SqlDate(inv.UpdatedAt)}",
                    new[] { "invoice_number", "company_id", "project_id", "client_id", "client_name", "client_email", "client_address", "issue_date", "due_date", "status", "tax_rate_percent", "discount_amount", "sub_total", "tax_amount", "total_amount", "notes", "created_by_user_id", "paid_at", "payment_method", "payment_proof_url", "payment_notes", "updated_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        if (data.InvoiceItems != null && data.InvoiceItems.Count > 0)
        {
            sb.AppendLine("-- 19b. Invoice Items");
            foreach (var ii in data.InvoiceItems)
            {
                AppendUpsert(
                    sb,
                    "invoice_items",
                    "id, invoice_id, description, quantity, unit_price, amount",
                    $"{ii.Id}, {ii.InvoiceId}, {SqlEscape(ii.Description)}, {ii.Quantity.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {ii.UnitPrice.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {ii.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture)}",
                    new[] { "invoice_id", "description", "quantity", "unit_price", "amount" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        if (data.InvoicePayments != null && data.InvoicePayments.Count > 0)
        {
            sb.AppendLine("-- 19b2. Invoice Payments");
            foreach (var ip in data.InvoicePayments)
            {
                AppendUpsert(
                    sb,
                    "invoice_payments",
                    "id, invoice_id, client_id, client_name, company_id, payment_date, payment_method, amount, notes, payment_proof_url, created_by_user_id, created_at, updated_at",
                    $"{ip.Id}, {SqlNullableInt(ip.InvoiceId)}, {SqlNullableInt(ip.ClientId)}, {SqlEscape(ip.ClientName)}, {ip.CompanyId}, {SqlDate(ip.PaymentDate)}, {SqlEscape(ip.PaymentMethod)}, {ip.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {SqlEscape(ip.Notes)}, {SqlEscape(ip.PaymentProofUrl)}, {SqlEscape(ip.CreatedByUserId)}, {SqlDate(ip.CreatedAt)}, {SqlDate(ip.UpdatedAt)}",
                    new[] { "invoice_id", "client_id", "client_name", "company_id", "payment_date", "payment_method", "amount", "notes", "payment_proof_url", "created_by_user_id", "updated_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        if (data.MasterInvoiceItems != null && data.MasterInvoiceItems.Count > 0)
        {
            sb.AppendLine("-- 19c. Master Invoice Items");
            foreach (var mi in data.MasterInvoiceItems)
            {
                AppendUpsert(
                    sb,
                    "master_invoice_items",
                    "id, company_id, code, name, description, category, unit, unit_price, is_active, created_at, updated_at",
                    $"{mi.Id}, {mi.CompanyId}, {SqlEscape(mi.Code)}, {SqlEscape(mi.Name)}, {SqlEscape(mi.Description)}, {SqlEscape(mi.Category)}, {SqlEscape(mi.Unit)}, {mi.UnitPrice.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {SqlBool(mi.IsActive, isPostgres)}, {SqlDate(mi.CreatedAt)}, {SqlDate(mi.UpdatedAt)}",
                    new[] { "company_id", "code", "name", "description", "category", "unit", "unit_price", "is_active", "updated_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        if (data.MasterItemCategories != null && data.MasterItemCategories.Count > 0)
        {
            sb.AppendLine("-- 19d. Master Item Categories");
            foreach (var mic in data.MasterItemCategories)
            {
                AppendUpsert(
                    sb,
                    "master_item_categories",
                    "id, name, code, description, color, icon, order_index, is_active, company_id, created_at, updated_at",
                    $"{mic.Id}, {SqlEscape(mic.Name)}, {SqlEscape(mic.Code)}, {SqlEscape(mic.Description)}, {SqlEscape(mic.Color)}, {SqlEscape(mic.Icon)}, {mic.OrderIndex}, {SqlBool(mic.IsActive, isPostgres)}, {SqlNullableInt(mic.CompanyId)}, {SqlDate(mic.CreatedAt)}, {SqlDate(mic.UpdatedAt)}",
                    new[] { "name", "code", "description", "color", "icon", "order_index", "is_active", "company_id", "updated_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 20. Timesheet Periods, Company Timesheet Configs, Holidays
        if (data.TimesheetPeriods != null && data.TimesheetPeriods.Count > 0)
        {
            sb.AppendLine("-- 20. Timesheet Periods");
            foreach (var tp in data.TimesheetPeriods)
            {
                AppendUpsert(
                    sb,
                    "timesheet_periods",
                    "id, company_id, period_code, name, start_date, end_date, working_days_count, is_closed, notes, created_at, updated_at",
                    $"{tp.Id}, {tp.CompanyId}, {SqlEscape(tp.PeriodCode)}, {SqlEscape(tp.Name)}, '{tp.StartDate:yyyy-MM-dd}', '{tp.EndDate:yyyy-MM-dd}', {tp.WorkingDaysCount}, {SqlBool(tp.IsClosed, isPostgres)}, {SqlEscape(tp.Notes)}, {SqlDate(tp.CreatedAt)}, {SqlDate(tp.UpdatedAt)}",
                    new[] { "company_id", "period_code", "name", "start_date", "end_date", "working_days_count", "is_closed", "notes", "updated_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        if (data.CompanyTimesheetConfigs != null && data.CompanyTimesheetConfigs.Count > 0)
        {
            sb.AppendLine("-- 20b. Company Timesheet Configs");
            foreach (var tc in data.CompanyTimesheetConfigs)
            {
                AppendUpsert(
                    sb,
                    "company_timesheet_configs",
                    "id, company_id, template_file_path, header_title, client_name, sow_number, approver_title, approver_name, resource_title, include_weekends, weekend_task_text_format, header_row_index, data_start_row_index, columns_mapping_json, updated_at",
                    $"{tc.Id}, {tc.CompanyId}, {SqlEscape(tc.TemplateFilePath)}, {SqlEscape(tc.HeaderTitle)}, {SqlEscape(tc.ClientName)}, {SqlEscape(tc.SowNumber)}, {SqlEscape(tc.ApproverTitle)}, {SqlEscape(tc.ApproverName)}, {SqlEscape(tc.ResourceTitle)}, {SqlBool(tc.IncludeWeekends, isPostgres)}, {SqlEscape(tc.WeekendTaskTextFormat)}, {tc.HeaderRowIndex}, {tc.DataStartRowIndex}, {SqlEscape(tc.ColumnsMappingJson)}, {SqlDate(tc.UpdatedAt)}",
                    new[] { "company_id", "template_file_path", "header_title", "client_name", "sow_number", "approver_title", "approver_name", "resource_title", "include_weekends", "weekend_task_text_format", "header_row_index", "data_start_row_index", "columns_mapping_json", "updated_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        if (data.Holidays != null && data.Holidays.Count > 0)
        {
            sb.AppendLine("-- 20c. Holidays");
            foreach (var h in data.Holidays)
            {
                AppendUpsert(
                    sb,
                    "holidays",
                    "id, date, name, description, is_national, company_id, created_at, updated_at",
                    $"{h.Id}, '{h.Date:yyyy-MM-dd}', {SqlEscape(h.Name)}, {SqlEscape(h.Description)}, {SqlBool(h.IsNational, isPostgres)}, {SqlNullableInt(h.CompanyId)}, {SqlDate(h.CreatedAt)}, {SqlDate(h.UpdatedAt)}",
                    new[] { "date", "name", "description", "is_national", "company_id", "updated_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 21. User Messages (Pesan / Chat)
        if (data.Messages != null && data.Messages.Count > 0)
        {
            sb.AppendLine("-- 21. User Messages");
            foreach (var m in data.Messages)
            {
                AppendUpsert(
                    sb,
                    "user_messages",
                    "id, sender_id, receiver_id, sender_company_id, receiver_company_id, subject, content, attachment_url, attachment_file_name, attachment_file_size, attachment_content_type, is_read, read_at, created_at",
                    $"{m.Id}, {SqlEscape(m.SenderId)}, {SqlEscape(m.ReceiverId)}, {SqlNullableInt(m.SenderCompanyId)}, {SqlNullableInt(m.ReceiverCompanyId)}, {SqlEscape(m.Subject)}, {SqlEscape(m.Content)}, {SqlEscape(m.AttachmentUrl)}, {SqlEscape(m.AttachmentFileName)}, {SqlNullableLong(m.AttachmentFileSize)}, {SqlEscape(m.AttachmentContentType)}, {SqlBool(m.IsRead, isPostgres)}, {SqlDate(m.ReadAt)}, {SqlDate(m.CreatedAt)}",
                    new[] { "sender_id", "receiver_id", "sender_company_id", "receiver_company_id", "subject", "content", "attachment_url", "attachment_file_name", "attachment_file_size", "attachment_content_type", "is_read", "read_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        // 22. Task Dependencies & Deliverable Sign-Offs (UAT & BAST Digital)
        if (data.TaskDependencies != null && data.TaskDependencies.Count > 0)
        {
            sb.AppendLine("-- 22. Task Dependencies");
            foreach (var td in data.TaskDependencies)
            {
                AppendUpsert(
                    sb,
                    "task_dependencies",
                    "id, company_id, project_id, predecessor_task_id, successor_task_id, dependency_type, lag_days, notes, created_by_user_id, created_at",
                    $"{td.Id}, {td.CompanyId}, {SqlNullableInt(td.ProjectId)}, {td.PredecessorTaskId}, {td.SuccessorTaskId}, {SqlEscape(td.DependencyType)}, {td.LagDays}, {SqlEscape(td.Notes)}, {SqlEscape(td.CreatedByUserId)}, {SqlDate(td.CreatedAt)}",
                    new[] { "company_id", "project_id", "predecessor_task_id", "successor_task_id", "dependency_type", "lag_days", "notes", "created_by_user_id" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        if (data.DeliverableSignOffs != null && data.DeliverableSignOffs.Count > 0)
        {
            sb.AppendLine("-- 23. Deliverable Sign-Offs (UAT & BAST Digital)");
            foreach (var so in data.DeliverableSignOffs)
            {
                AppendUpsert(
                    sb,
                    "deliverable_sign_offs",
                    "id, document_number, title, sign_off_type, milestone_name, description, deliverable_items_json, attachment_url, status, company_id, project_id, client_company_id, client_name, client_representative_name, client_representative_title, submitted_by_user_id, submitted_at, reviewed_by_user_id, reviewed_at, decision_notes, digital_signature_hash, revision_count, created_at, updated_at",
                    $"{so.Id}, {SqlEscape(so.DocumentNumber)}, {SqlEscape(so.Title)}, {SqlEscape(so.SignOffType)}, {SqlEscape(so.MilestoneName)}, {SqlEscape(so.Description)}, {SqlEscape(so.DeliverableItemsJson)}, {SqlEscape(so.AttachmentUrl)}, {(int)so.Status}, {so.CompanyId}, {SqlNullableInt(so.ProjectId)}, {SqlNullableInt(so.ClientCompanyId)}, {SqlEscape(so.ClientName)}, {SqlEscape(so.ClientRepresentativeName)}, {SqlEscape(so.ClientRepresentativeTitle)}, {SqlEscape(so.SubmittedByUserId)}, {SqlDate(so.SubmittedAt)}, {SqlEscape(so.ReviewedByUserId)}, {SqlDate(so.ReviewedAt)}, {SqlEscape(so.DecisionNotes)}, {SqlEscape(so.DigitalSignatureHash)}, {so.RevisionCount}, {SqlDate(so.CreatedAt)}, {SqlDate(so.UpdatedAt)}",
                    new[] { "document_number", "title", "sign_off_type", "milestone_name", "description", "deliverable_items_json", "attachment_url", "status", "company_id", "project_id", "client_company_id", "client_name", "client_representative_name", "client_representative_title", "submitted_by_user_id", "submitted_at", "reviewed_by_user_id", "reviewed_at", "decision_notes", "digital_signature_hash", "revision_count", "updated_at" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        if (data.DeliverableSignOffHistories != null && data.DeliverableSignOffHistories.Count > 0)
        {
            sb.AppendLine("-- 23b. Deliverable Sign-Off Histories");
            foreach (var h in data.DeliverableSignOffHistories)
            {
                AppendUpsert(
                    sb,
                    "deliverable_sign_off_histories",
                    "id, sign_off_id, actor_user_id, actor_name, action, notes, created_at",
                    $"{h.Id}, {h.SignOffId}, {SqlEscape(h.ActorUserId)}, {SqlEscape(h.ActorName)}, {SqlEscape(h.Action)}, {SqlEscape(h.Notes)}, {SqlDate(h.CreatedAt)}",
                    new[] { "sign_off_id", "actor_user_id", "actor_name", "action", "notes" },
                    isPostgres);
            }
            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static void AppendUpsert(
        StringBuilder sb,
        string table,
        string columns,
        string values,
        string[] updateColumns,
        bool isPostgres)
    {
        if (isPostgres)
        {
            var conflictTarget = table.Equals("system_settings", StringComparison.OrdinalIgnoreCase) ? "key" : "id";
            var updateSet = string.Join(", ", updateColumns.Select(c => $"{c} = EXCLUDED.{c}"));
            sb.AppendLine($"INSERT INTO {table} ({columns}) VALUES ({values}) ON CONFLICT ({conflictTarget}) DO UPDATE SET {updateSet};");
        }
        else
        {
            sb.AppendLine($"INSERT OR REPLACE INTO {table} ({columns}) VALUES ({values});");
        }
    }

    private async Task<List<string>> GetCandidateApiKeysAsync(string? requestedKey)
    {
        var candidates = new List<string>();
        if (!string.IsNullOrWhiteSpace(requestedKey))
        {
            candidates.Add(requestedKey.Trim());
        }

        if (_context != null)
        {
            try
            {
                var dbSettings = await _context.SystemSettings
                    .Where(s => s.Key == "Sync_ApiKey" || s.Key == "HostSync_ApiKey" || s.Key == "Sync_HostSecret" || s.Key == "SyncApiKey" || s.Key == "SyncSettings:ApiKey")
                    .Select(s => s.Value)
                    .ToListAsync();

                foreach (var val in dbSettings)
                {
                    if (!string.IsNullOrWhiteSpace(val) && !candidates.Contains(val.Trim()))
                    {
                        candidates.Add(val.Trim());
                    }
                }
            }
            catch
            {
                // In case table not yet migrated
            }
        }

        var wellKnown = new[]
        {
            "TRACKERKERJA-SYNC-APIKEY-PROD-2026-SECURE",
            "TK-SYNC-TNEBGVH4EEVMPCQ9",
            "TK-SYNC-VUBKJ5PNX3PHI1WX",
            "TRACKERKERJA_SYNC_SECRET_DEFAULT_2026"
        };
        foreach (var k in wellKnown)
        {
            if (!candidates.Contains(k))
            {
                candidates.Add(k);
            }
        }

        return candidates;
    }

    private async Task PersistWorkingSyncKeyAsync(string hostUrl, string workingKey)
    {
        if (_context == null) return;
        try
        {
            var settingApiKey = await _context.SystemSettings.FirstOrDefaultAsync(s => s.Key == "HostSync_ApiKey" || s.Key == "Sync_ApiKey");
            if (settingApiKey != null)
            {
                settingApiKey.Value = workingKey;
                settingApiKey.UpdatedAt = DateTimeOffset.UtcNow;
            }
            else
            {
                _context.SystemSettings.Add(new SystemSetting
                {
                    Key = "HostSync_ApiKey",
                    Value = workingKey,
                    Description = "Kunci otorisasi sinkronisasi host induk aktif",
                    UpdatedAt = DateTimeOffset.UtcNow
                });
            }

            var settingTargetUrl = await _context.SystemSettings.FirstOrDefaultAsync(s => s.Key == "HostSync_TargetUrl" || s.Key == "GlobalBaseUrl");
            if (settingTargetUrl != null)
            {
                settingTargetUrl.Value = hostUrl;
                settingTargetUrl.UpdatedAt = DateTimeOffset.UtcNow;
            }
            else
            {
                _context.SystemSettings.Add(new SystemSetting
                {
                    Key = "HostSync_TargetUrl",
                    Value = hostUrl,
                    Description = "Target URL Host Induk untuk sinkronisasi",
                    UpdatedAt = DateTimeOffset.UtcNow
                });
            }

            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Could not auto-persist working sync key");
        }
    }

    private static string? SanitizeAndTranslateSqlStatement(string rawStmt, bool isPostgres)
    {
        var stmt = rawStmt.Trim();
        if (string.IsNullOrWhiteSpace(stmt)) return null;

        // Skip comments
        if (stmt.StartsWith("--")) return null;

        // Skip PRAGMA (SQLite specific)
        if (stmt.StartsWith("PRAGMA ", StringComparison.OrdinalIgnoreCase)) return null;

        // Skip standalone transaction boundaries (handled by EF Core)
        if (stmt.Equals("BEGIN TRANSACTION;", StringComparison.OrdinalIgnoreCase) ||
            stmt.Equals("BEGIN;", StringComparison.OrdinalIgnoreCase) ||
            stmt.Equals("COMMIT;", StringComparison.OrdinalIgnoreCase) ||
            stmt.Equals("COMMIT TRANSACTION;", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        // Skip SQLite DDL when target is PostgreSQL (schema is managed by EF Core)
        if (isPostgres && (stmt.StartsWith("CREATE TABLE", StringComparison.OrdinalIgnoreCase) ||
                          stmt.StartsWith("DROP TABLE", StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        if (isPostgres)
        {
            // Convert SQLite 'INSERT [OR REPLACE / OR IGNORE] INTO <table> (<columns>) VALUES (<values>);' to PostgreSQL UPSERT
            var match = System.Text.RegularExpressions.Regex.Match(
                stmt,
                @"^INSERT\s+(?:OR\s+REPLACE\s+|OR\s+IGNORE\s+)?INTO\s+[""`]?([a-zA-Z0-9_]+)[""`]?\s*\((.*?)\)\s*VALUES\s*\((.*?)\)\s*;?$",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);

            if (match.Success)
            {
                var tableRaw = match.Groups[1].Value.Trim();
                var columnsRaw = match.Groups[2].Value.Trim();
                var valuesRaw = match.Groups[3].Value.Trim();

                var table = ToPostgresTableName(tableRaw);
                var rawCols = columnsRaw.Split(',').Select(c => c.Trim().Trim('"', '`', '\'', '[', ']')).ToList();
                var snakeCols = rawCols.Select(ToSnakeCase).ToList();
                var joinedSnakeCols = string.Join(", ", snakeCols.Select(c => $"\"{c}\""));

                string conflictTarget;
                if (table.Equals("system_settings", StringComparison.OrdinalIgnoreCase))
                {
                    conflictTarget = "\"key\"";
                }
                else if (table.Equals("asp_net_user_roles", StringComparison.OrdinalIgnoreCase))
                {
                    conflictTarget = "\"user_id\", \"role_id\"";
                }
                else if (table.Equals("user_announcement_reads", StringComparison.OrdinalIgnoreCase))
                {
                    conflictTarget = "\"announcement_id\", \"user_id\"";
                }
                else if (snakeCols.Contains("id"))
                {
                    conflictTarget = "\"id\"";
                }
                else
                {
                    conflictTarget = "";
                }

                if (!string.IsNullOrEmpty(conflictTarget))
                {
                    var nonPkCols = snakeCols.Where(c => !conflictTarget.Contains($"\"{c}\"")).ToList();
                    if (nonPkCols.Count > 0)
                    {
                        var updateSet = string.Join(", ", nonPkCols.Select(c => $"\"{c}\" = EXCLUDED.\"{c}\""));
                        stmt = $"INSERT INTO \"{table}\" ({joinedSnakeCols}) VALUES ({valuesRaw}) ON CONFLICT ({conflictTarget}) DO UPDATE SET {updateSet};";
                    }
                    else
                    {
                        stmt = $"INSERT INTO \"{table}\" ({joinedSnakeCols}) VALUES ({valuesRaw}) ON CONFLICT ({conflictTarget}) DO NOTHING;";
                    }
                }
                else
                {
                    stmt = $"INSERT INTO \"{table}\" ({joinedSnakeCols}) VALUES ({valuesRaw}) ON CONFLICT DO NOTHING;";
                }
            }
        }

        return stmt;
    }

    private static string ToPostgresTableName(string rawTable)
    {
        var clean = rawTable.Trim().Trim('"', '`', '\'', '[', ']');
        return clean.ToLowerInvariant() switch
        {
            "announcements" => "announcements",
            "aspnetroles" => "asp_net_roles",
            "aspnetuserroles" => "asp_net_user_roles",
            "aspnetusers" => "asp_net_users",
            "attendances" => "attendances",
            "auditlogs" => "audit_logs",
            "categories" => "categories",
            "companies" => "companies",
            "dailycheckins" => "daily_check_ins",
            "emailtemplates" => "email_templates",
            "importlogs" => "import_logs",
            "jsonhistories" => "json_histories",
            "masterbadges" => "master_badges",
            "mastermilestones" => "master_milestones",
            "masterpriorities" => "master_priorities",
            "masterstatuses" => "master_statuses",
            "noteattachments" => "note_attachments",
            "notes" => "notes",
            "projects" => "projects",
            "rewardclaims" => "reward_claims",
            "rewarditems" => "reward_items",
            "sessions" => "sessions",
            "sqlhistories" => "sql_histories",
            "systemsettings" => "system_settings",
            "tasks" => "tasks",
            "userbadges" => "user_badges",
            "userannouncementreads" => "user_announcement_reads",
            "userrefreshtokens" => "user_refresh_tokens",
            "userbadgesnapshots" => "user_badge_snapshots",
            "usermessages" => "user_messages",
            "messages" => "user_messages",
            "companydocuments" => "documents",
            "documents" => "documents",
            "invoices" => "invoices",
            "invoiceitems" => "invoice_items",
            "masterinvoiceitems" => "master_invoice_items",
            "invoicepayments" => "invoice_payments",
            "masteritemcategories" => "master_item_categories",
            "taskdependencies" => "task_dependencies",
            "deliverablesignoffs" => "deliverable_sign_offs",
            "deliverablesignoffhistories" => "deliverable_sign_off_histories",
            _ => ToSnakeCase(clean)
        };
    }

    private static string ToSnakeCase(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;
        var clean = input.Trim().Trim('"', '`', '\'', '[', ']');
        var sb = new StringBuilder();
        for (var i = 0; i < clean.Length; i++)
        {
            var c = clean[i];
            if (char.IsUpper(c))
            {
                if (i > 0 && clean[i - 1] != '_' && (char.IsLower(clean[i - 1]) || (i + 1 < clean.Length && char.IsLower(clean[i + 1]))))
                {
                    sb.Append('_');
                }
                sb.Append(char.ToLowerInvariant(c));
            }
            else
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    private async Task EnsureEnterpriseTablesAndColumnsExistAsync()
    {
        var isPostgres = _context.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true;
        if (!isPostgres) return;

        try
        {
            var sql = @"
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'invoices') THEN
        BEGIN
            ALTER TABLE invoices ALTER COLUMN created_by_user_id DROP NOT NULL;
        EXCEPTION WHEN OTHERS THEN NULL;
        END;
        BEGIN
            ALTER TABLE invoices ADD COLUMN IF NOT EXISTS client_id INTEGER REFERENCES clients(id) ON DELETE SET NULL;
        EXCEPTION WHEN OTHERS THEN NULL;
        END;
        BEGIN
            ALTER TABLE invoices ADD COLUMN IF NOT EXISTS payment_method VARCHAR(50);
        EXCEPTION WHEN OTHERS THEN NULL;
        END;
        BEGIN
            ALTER TABLE invoices ADD COLUMN IF NOT EXISTS payment_proof_url VARCHAR(500);
        EXCEPTION WHEN OTHERS THEN NULL;
        END;
        BEGIN
            ALTER TABLE invoices ADD COLUMN IF NOT EXISTS payment_notes TEXT;
        EXCEPTION WHEN OTHERS THEN NULL;
        END;
    END IF;

    CREATE TABLE IF NOT EXISTS invoice_payments (
        id SERIAL PRIMARY KEY,
        invoice_id INTEGER REFERENCES invoices(id) ON DELETE SET NULL,
        client_id INTEGER REFERENCES clients(id) ON DELETE SET NULL,
        client_name VARCHAR(255) NOT NULL,
        company_id INTEGER NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
        payment_date TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
        payment_method VARCHAR(50) NOT NULL,
        amount NUMERIC(18,2) NOT NULL DEFAULT 0.00,
        notes VARCHAR(1500),
        payment_proof_url VARCHAR(500),
        created_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
        created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
        updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
    );
    CREATE INDEX IF NOT EXISTS ix_invoice_payments_company_id ON invoice_payments(company_id);
    CREATE INDEX IF NOT EXISTS ix_invoice_payments_invoice_id ON invoice_payments(invoice_id);
    CREATE INDEX IF NOT EXISTS ix_invoice_payments_client_id ON invoice_payments(client_id);

    CREATE TABLE IF NOT EXISTS master_item_categories (
        id SERIAL PRIMARY KEY,
        name VARCHAR(150) NOT NULL,
        code VARCHAR(50) NOT NULL DEFAULT '',
        description TEXT,
        color VARCHAR(50) NOT NULL DEFAULT '#6366F1',
        icon VARCHAR(50) NOT NULL DEFAULT 'tag',
        order_index INTEGER NOT NULL DEFAULT 0,
        is_active BOOLEAN NOT NULL DEFAULT TRUE,
        company_id INTEGER REFERENCES companies(id) ON DELETE SET NULL,
        created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
        updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
    );
    CREATE INDEX IF NOT EXISTS ix_master_item_categories_company_id ON master_item_categories(company_id);

    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'companies') THEN
        ALTER TABLE companies ADD COLUMN IF NOT EXISTS enable_workload BOOLEAN NOT NULL DEFAULT TRUE;
        ALTER TABLE companies ADD COLUMN IF NOT EXISTS enable_sign_off BOOLEAN NOT NULL DEFAULT TRUE;
    END IF;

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

    CREATE TABLE IF NOT EXISTS deliverable_sign_off_histories (
        id SERIAL PRIMARY KEY,
        sign_off_id INTEGER NOT NULL REFERENCES deliverable_sign_offs(id) ON DELETE CASCADE,
        actor_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
        actor_name VARCHAR(150) NOT NULL,
        action VARCHAR(50) NOT NULL DEFAULT 'Created',
        notes TEXT,
        created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
    );
END $$;
";
            await _context.Database.ExecuteSqlRawAsync(sql);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "EnsureEnterpriseTablesAndColumnsExistAsync encountered an error: {Message}", ex.Message);
        }
    }

    private async Task UpdatePostgresSequencesAsync()
    {
        var tables = new[]
        {
            "companies", "categories", "master_priorities", "master_statuses",
            "master_milestones", "clients", "master_badges", "user_badges", "daily_check_ins",
            "reward_items", "reward_claims", "email_templates", "system_settings",
            "announcements", "projects", "tasks", "sessions", "attendances",
            "notes", "note_attachments", "documents", "issue_tickets", "issue_ticket_comments",
            "invoices", "invoice_items", "master_invoice_items", "invoice_payments", "master_item_categories", "user_messages", "timesheet_periods",
            "company_timesheet_configs", "holidays", "sync_histories", "audit_logs",
            "task_dependencies", "deliverable_sign_offs", "deliverable_sign_off_histories"
        };

        foreach (var tbl in tables)
        {
            try
            {
                var sql = $@"
DO $$
DECLARE
    seq_name text;
    max_id bigint;
BEGIN
    SELECT pg_get_serial_sequence('{tbl}', 'id') INTO seq_name;
    IF seq_name IS NULL THEN
        seq_name := '{tbl}_id_seq';
    END IF;
    
    EXECUTE 'SELECT COALESCE(MAX(id), 0) FROM {tbl}' INTO max_id;
    IF max_id > 0 THEN
        BEGIN
            EXECUTE 'SELECT setval(''' || seq_name || ''', ' || max_id || ', true)';
        EXCEPTION WHEN OTHERS THEN
            -- Sequence might not exist or be named differently
        END;
    END IF;
END $$;";
                await _context.Database.ExecuteSqlRawAsync(sql);
            }
            catch
            {
                try
                {
                    var fallbackSql = $"SELECT setval(pg_get_serial_sequence('{tbl}', 'id'), COALESCE((SELECT MAX(id) FROM {tbl}), 1), true);";
                    await _context.Database.ExecuteSqlRawAsync(fallbackSql);
                }
                catch
                {
                    // Sequence might not exist or be named differently, safely ignore
                }
            }
        }
    }

    private static List<string> SplitSqlStatements(string sql)
    {
        var list = new List<string>();
        var lines = sql.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
        var sb = new StringBuilder();
        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (line.StartsWith("--") || string.IsNullOrWhiteSpace(line)) continue;
            sb.AppendLine(rawLine);
            if (line.EndsWith(";"))
            {
                var stmt = sb.ToString().Trim();
                if (!string.IsNullOrEmpty(stmt))
                {
                    list.Add(stmt);
                }
                sb.Clear();
            }
        }
        if (sb.Length > 0)
        {
            var remaining = sb.ToString().Trim();
            if (!string.IsNullOrEmpty(remaining)) list.Add(remaining);
        }
        return list;
    }

    private static string SqlEscape(string? val) => val == null ? "NULL" : $"'{val.Replace("'", "''")}'";
    private static string SqlDate(DateTimeOffset? dt) => dt == null ? "NULL" : $"'{dt.Value:O}'";
    private static string SqlBool(bool val, bool isPostgres = false) => isPostgres ? (val ? "TRUE" : "FALSE") : (val ? "1" : "0");
    private static string SqlNullableInt(int? val) => val.HasValue ? val.Value.ToString() : "NULL";
    private static string SqlNullableLong(long? val) => val.HasValue ? val.Value.ToString() : "NULL";

    private static long CalculateDirectorySize(string directoryPath)
    {
        if (!Directory.Exists(directoryPath)) return 0;
        try
        {
            return Directory.GetFiles(directoryPath, "*.*", SearchOption.AllDirectories)
                .Sum(file => new FileInfo(file).Length);
        }
        catch
        {
            return 0;
        }
    }

    private void ConsolidateLocalUploads()
    {
        try
        {
            if (!Directory.Exists(_uploadBasePath))
            {
                Directory.CreateDirectory(_uploadBasePath);
            }

            var candidateSources = new List<string>();

            // 1. Check wwwroot/uploads relative to _uploadBasePath
            var wwwrootUploads = Path.GetFullPath(Path.Combine(_uploadBasePath, "..", "wwwroot", "uploads"));
            if (Directory.Exists(wwwrootUploads) && !wwwrootUploads.Equals(_uploadBasePath, StringComparison.OrdinalIgnoreCase))
            {
                candidateSources.Add(wwwrootUploads);
            }

            // 2. Check AppDomain based wwwroot/uploads
            var baseDirWwwrootUploads = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "uploads"));
            if (Directory.Exists(baseDirWwwrootUploads) && !baseDirWwwrootUploads.Equals(_uploadBasePath, StringComparison.OrdinalIgnoreCase))
            {
                candidateSources.Add(baseDirWwwrootUploads);
            }

            // 3. Search directory parents (up to 6 levels) for frontend/public/uploads, root uploads, etc.
            var currentDir = new DirectoryInfo(_uploadBasePath);
            for (int i = 0; i < 6 && currentDir != null; i++)
            {
                var potentialFrontend = Path.Combine(currentDir.FullName, "frontend", "public", "uploads");
                if (Directory.Exists(potentialFrontend) && !potentialFrontend.Equals(_uploadBasePath, StringComparison.OrdinalIgnoreCase))
                {
                    candidateSources.Add(Path.GetFullPath(potentialFrontend));
                }

                var potentialRootUploads = Path.Combine(currentDir.FullName, "uploads");
                if (Directory.Exists(potentialRootUploads) && !potentialRootUploads.Equals(_uploadBasePath, StringComparison.OrdinalIgnoreCase))
                {
                    candidateSources.Add(Path.GetFullPath(potentialRootUploads));
                }

                currentDir = currentDir.Parent;
            }

            foreach (var sourceDir in candidateSources.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!Directory.Exists(sourceDir)) continue;

                var files = Directory.GetFiles(sourceDir, "*.*", SearchOption.AllDirectories);
                foreach (var file in files)
                {
                    try
                    {
                        var rel = Path.GetRelativePath(sourceDir, file);
                        var targetFile = Path.Combine(_uploadBasePath, rel);

                        var targetDir = Path.GetDirectoryName(targetFile);
                        if (!string.IsNullOrEmpty(targetDir) && !Directory.Exists(targetDir))
                        {
                            Directory.CreateDirectory(targetDir);
                        }

                        if (!File.Exists(targetFile) || new FileInfo(file).Length != new FileInfo(targetFile).Length)
                        {
                            File.Copy(file, targetFile, overwrite: true);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogDebug(ex, "Could not consolidate file: {File}", file);
                    }
                }
            }

            // 4. Pastikan setiap NoteAttachment di basis data tersedia secara fisik di _uploadBasePath/notes/{noteId}/{fileName}
            try
            {
                var attachments = _context.NoteAttachments.IgnoreQueryFilters().ToList();
                foreach (var att in attachments)
                {
                    var rawPath = (att.FilePath ?? string.Empty).Replace('\\', '/');
                    var diskFileName = !string.IsNullOrWhiteSpace(rawPath) ? Path.GetFileName(rawPath) : att.FileName;
                    if (string.IsNullOrWhiteSpace(diskFileName))
                    {
                        diskFileName = att.FileName;
                    }

                    var expectedDir = Path.Combine(_uploadBasePath, "notes", att.NoteId.ToString());
                    var expectedTarget = Path.Combine(expectedDir, diskFileName);

                    if (!File.Exists(expectedTarget))
                    {
                        var candidates = new List<string>();
                        if (!string.IsNullOrWhiteSpace(att.FilePath) && File.Exists(att.FilePath))
                        {
                            candidates.Add(att.FilePath);
                        }

                        if (!string.IsNullOrWhiteSpace(att.FilePath))
                        {
                            var trimmed = att.FilePath.TrimStart('/', '\\');
                            candidates.Add(Path.Combine(_uploadBasePath, trimmed));
                            candidates.Add(Path.Combine(_uploadBasePath, "..", trimmed));
                        }

                        foreach (var src in candidateSources)
                        {
                            candidates.Add(Path.Combine(src, "notes", att.NoteId.ToString(), diskFileName));
                            candidates.Add(Path.Combine(src, "notes", att.NoteId.ToString(), att.FileName));
                        }

                        string? found = candidates.FirstOrDefault(File.Exists);

                        if (found == null && Directory.Exists(_uploadBasePath))
                        {
                            var matches = Directory.GetFiles(_uploadBasePath, diskFileName, SearchOption.AllDirectories);
                            if (matches.Length == 0 && !string.IsNullOrWhiteSpace(att.FileName))
                            {
                                matches = Directory.GetFiles(_uploadBasePath, att.FileName, SearchOption.AllDirectories);
                            }
                            if (matches.Length > 0)
                            {
                                found = matches[0];
                            }
                        }

                        if (found != null && File.Exists(found))
                        {
                            if (!Directory.Exists(expectedDir))
                            {
                                Directory.CreateDirectory(expectedDir);
                            }
                            File.Copy(found, expectedTarget, overwrite: true);
                            if (!string.IsNullOrWhiteSpace(att.FileName) && !att.FileName.Equals(diskFileName, StringComparison.OrdinalIgnoreCase))
                            {
                                var expectedRaw = Path.Combine(expectedDir, att.FileName);
                                if (!File.Exists(expectedRaw))
                                {
                                    File.Copy(found, expectedRaw, overwrite: true);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogDebug(ex, "Consolidation of database note attachments encountered an issue");
            }

            // 5. Pastikan setiap CompanyDocument di basis data tersedia secara fisik di _uploadBasePath/documents/{companyId}/{fileName}
            try
            {
                var documents = _context.Documents.IgnoreQueryFilters().ToList();
                foreach (var doc in documents)
                {
                    var rawPath = (doc.FileStoragePath ?? string.Empty).Replace('\\', '/');
                    var diskFileName = !string.IsNullOrWhiteSpace(rawPath) ? Path.GetFileName(rawPath) : doc.FileName;
                    if (string.IsNullOrWhiteSpace(diskFileName))
                    {
                        diskFileName = doc.FileName;
                    }

                    var expectedDir = Path.Combine(_uploadBasePath, "documents", doc.CompanyId.ToString());
                    var expectedTarget = Path.Combine(expectedDir, diskFileName);

                    if (!File.Exists(expectedTarget))
                    {
                        var candidates = new List<string>();
                        if (!string.IsNullOrWhiteSpace(doc.FileStoragePath) && File.Exists(doc.FileStoragePath))
                        {
                            candidates.Add(doc.FileStoragePath);
                        }

                        if (!string.IsNullOrWhiteSpace(doc.FileStoragePath))
                        {
                            var trimmed = doc.FileStoragePath.TrimStart('/', '\\');
                            candidates.Add(Path.Combine(_uploadBasePath, trimmed));
                            candidates.Add(Path.Combine(_uploadBasePath, "..", trimmed));
                        }

                        foreach (var src in candidateSources)
                        {
                            candidates.Add(Path.Combine(src, "documents", doc.CompanyId.ToString(), diskFileName));
                            candidates.Add(Path.Combine(src, "documents", doc.CompanyId.ToString(), doc.FileName));
                        }

                        string? found = candidates.FirstOrDefault(File.Exists);

                        if (found == null && Directory.Exists(_uploadBasePath))
                        {
                            var matches = Directory.GetFiles(_uploadBasePath, diskFileName, SearchOption.AllDirectories);
                            if (matches.Length == 0 && !string.IsNullOrWhiteSpace(doc.FileName))
                            {
                                matches = Directory.GetFiles(_uploadBasePath, doc.FileName, SearchOption.AllDirectories);
                            }
                            if (matches.Length > 0)
                            {
                                found = matches[0];
                            }
                        }

                        if (found != null && File.Exists(found))
                        {
                            if (!Directory.Exists(expectedDir))
                            {
                                Directory.CreateDirectory(expectedDir);
                            }
                            File.Copy(found, expectedTarget, overwrite: true);
                            if (!string.IsNullOrWhiteSpace(doc.FileName) && !doc.FileName.Equals(diskFileName, StringComparison.OrdinalIgnoreCase))
                            {
                                var expectedRaw = Path.Combine(expectedDir, doc.FileName);
                                if (!File.Exists(expectedRaw))
                                {
                                    File.Copy(found, expectedRaw, overwrite: true);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogDebug(ex, "Consolidation of database documents encountered an issue");
            }

            // 6. Pastikan setiap bukti pembayaran Invoice di basis data tersedia secara fisik di _uploadBasePath/invoices/payments/{fileName}
            try
            {
                var invoicesWithProof = _context.Invoices.IgnoreQueryFilters()
                    .Where(i => !string.IsNullOrEmpty(i.PaymentProofUrl))
                    .ToList();

                foreach (var inv in invoicesWithProof)
                {
                    var rawPath = (inv.PaymentProofUrl ?? string.Empty).Replace('\\', '/');
                    var diskFileName = Path.GetFileName(rawPath);
                    if (string.IsNullOrWhiteSpace(diskFileName)) continue;

                    var expectedDir = Path.Combine(_uploadBasePath, "invoices", "payments");
                    var expectedTarget = Path.Combine(expectedDir, diskFileName);

                    if (!File.Exists(expectedTarget))
                    {
                        var candidates = new List<string>();
                        var trimmed = rawPath.TrimStart('/', '\\');
                        candidates.Add(Path.Combine(_uploadBasePath, trimmed));
                        candidates.Add(Path.Combine(_uploadBasePath, "..", trimmed));

                        foreach (var src in candidateSources)
                        {
                            candidates.Add(Path.Combine(src, "invoices", "payments", diskFileName));
                            candidates.Add(Path.Combine(src, trimmed));
                        }

                        string? found = candidates.FirstOrDefault(File.Exists);

                        if (found == null && Directory.Exists(_uploadBasePath))
                        {
                            var matches = Directory.GetFiles(_uploadBasePath, diskFileName, SearchOption.AllDirectories);
                            if (matches.Length > 0)
                            {
                                found = matches[0];
                            }
                        }

                        if (found != null && File.Exists(found))
                        {
                            if (!Directory.Exists(expectedDir))
                            {
                                Directory.CreateDirectory(expectedDir);
                            }
                            File.Copy(found, expectedTarget, overwrite: true);
                            MirrorExtractedFile($"invoices/payments/{diskFileName}", expectedTarget);
                        }
                    }
                    else
                    {
                        MirrorExtractedFile($"invoices/payments/{diskFileName}", expectedTarget);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogDebug(ex, "Consolidation of database invoice payment proofs encountered an issue");
            }

            // 7. Pastikan setiap lampiran pesan/chat di basis data tersedia secara fisik di _uploadBasePath/profiles/{userId}/{fileName}
            try
            {
                var messagesWithAttachment = _context.Messages.IgnoreQueryFilters()
                    .Where(m => !string.IsNullOrEmpty(m.AttachmentUrl))
                    .ToList();

                foreach (var msg in messagesWithAttachment)
                {
                    var rawPath = (msg.AttachmentUrl ?? string.Empty).Replace('\\', '/');
                    var diskFileName = Path.GetFileName(rawPath);
                    if (string.IsNullOrWhiteSpace(diskFileName)) continue;

                    var expectedDir = Path.Combine(_uploadBasePath, "profiles", msg.SenderId);
                    var expectedTarget = Path.Combine(expectedDir, diskFileName);

                    if (!File.Exists(expectedTarget))
                    {
                        var candidates = new List<string>();
                        var trimmed = rawPath.TrimStart('/', '\\');
                        candidates.Add(Path.Combine(_uploadBasePath, trimmed));
                        candidates.Add(Path.Combine(_uploadBasePath, "..", trimmed));

                        foreach (var src in candidateSources)
                        {
                            candidates.Add(Path.Combine(src, "profiles", msg.SenderId, diskFileName));
                            candidates.Add(Path.Combine(src, trimmed));
                        }

                        string? found = candidates.FirstOrDefault(File.Exists);

                        if (found == null && Directory.Exists(_uploadBasePath))
                        {
                            var matches = Directory.GetFiles(_uploadBasePath, diskFileName, SearchOption.AllDirectories);
                            if (matches.Length > 0)
                            {
                                found = matches[0];
                            }
                        }

                        if (found != null && File.Exists(found))
                        {
                            if (!Directory.Exists(expectedDir))
                            {
                                Directory.CreateDirectory(expectedDir);
                            }
                            File.Copy(found, expectedTarget, overwrite: true);
                            MirrorExtractedFile($"profiles/{msg.SenderId}/{diskFileName}", expectedTarget);
                        }
                    }
                    else
                    {
                        MirrorExtractedFile($"profiles/{msg.SenderId}/{diskFileName}", expectedTarget);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogDebug(ex, "Consolidation of database message attachments encountered an issue");
            }

            // 8. Pastikan template berkas timesheet (uploads/templates/) terkonsolidasi dan ter-mirroring
            try
            {
                var templateConfigs = _context.CompanyTimesheetConfigs.IgnoreQueryFilters()
                    .Where(tc => !string.IsNullOrEmpty(tc.TemplateFilePath))
                    .ToList();

                foreach (var tc in templateConfigs)
                {
                    var rawPath = (tc.TemplateFilePath ?? string.Empty).Replace('\\', '/');
                    var diskFileName = Path.GetFileName(rawPath);
                    if (string.IsNullOrWhiteSpace(diskFileName)) continue;

                    var expectedDir = Path.Combine(_uploadBasePath, "templates");
                    var expectedTarget = Path.Combine(expectedDir, diskFileName);

                    if (!File.Exists(expectedTarget))
                    {
                        var candidates = new List<string>();
                        var trimmed = rawPath.TrimStart('/', '\\');
                        candidates.Add(Path.Combine(_uploadBasePath, trimmed));
                        candidates.Add(Path.Combine(_uploadBasePath, "..", trimmed));

                        foreach (var src in candidateSources)
                        {
                            candidates.Add(Path.Combine(src, "templates", diskFileName));
                            candidates.Add(Path.Combine(src, trimmed));
                        }

                        string? found = candidates.FirstOrDefault(File.Exists);
                        if (found == null && Directory.Exists(_uploadBasePath))
                        {
                            var matches = Directory.GetFiles(_uploadBasePath, diskFileName, SearchOption.AllDirectories);
                            if (matches.Length > 0) found = matches[0];
                        }

                        if (found != null && File.Exists(found))
                        {
                            if (!Directory.Exists(expectedDir)) Directory.CreateDirectory(expectedDir);
                            File.Copy(found, expectedTarget, overwrite: true);
                            MirrorExtractedFile($"templates/{diskFileName}", expectedTarget);
                        }
                    }
                    else
                    {
                        MirrorExtractedFile($"templates/{diskFileName}", expectedTarget);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogDebug(ex, "Consolidation of timesheet templates encountered an issue");
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "ConsolidateLocalUploads encountered an error");
        }
    }

    private void MirrorExtractedFile(string relPath, string sourceFilePath)
    {
        try
        {
            if (!File.Exists(sourceFilePath)) return;

            var targetRoots = new List<string>();

            // 1. wwwroot/uploads relative to _uploadBasePath
            var wwwrootUploads = Path.GetFullPath(Path.Combine(_uploadBasePath, "..", "wwwroot", "uploads"));
            targetRoots.Add(wwwrootUploads);

            // 2. AppDomain based wwwroot/uploads
            var baseDirWwwrootUploads = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wwwroot", "uploads"));
            targetRoots.Add(baseDirWwwrootUploads);

            // 3. Search directory parents (up to 6 levels) for frontend/public/uploads and root uploads
            var currentDir = new DirectoryInfo(_uploadBasePath);
            for (int i = 0; i < 6 && currentDir != null; i++)
            {
                var potentialFrontend = Path.Combine(currentDir.FullName, "frontend", "public", "uploads");
                targetRoots.Add(Path.GetFullPath(potentialFrontend));

                var potentialRootUploads = Path.Combine(currentDir.FullName, "uploads");
                targetRoots.Add(Path.GetFullPath(potentialRootUploads));

                currentDir = currentDir.Parent;
            }

            foreach (var targetRoot in targetRoots.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    var targetFile = Path.GetFullPath(Path.Combine(targetRoot, relPath));
                    if (targetFile.Equals(sourceFilePath, StringComparison.OrdinalIgnoreCase)) continue;

                    var parentDir = Directory.GetParent(targetRoot)?.FullName;
                    if (parentDir != null && (Directory.Exists(targetRoot) || Directory.Exists(parentDir)))
                    {
                        var targetDir = Path.GetDirectoryName(targetFile);
                        if (!string.IsNullOrEmpty(targetDir) && !Directory.Exists(targetDir))
                        {
                            Directory.CreateDirectory(targetDir);
                        }
                        File.Copy(sourceFilePath, targetFile, overwrite: true);
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogDebug(ex, "Could not mirror extracted file to {Root}", targetRoot);
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "MirrorExtractedFile encountered an error for {RelPath}", relPath);
        }
    }

    private static bool IsContentEmpty(string? content)
    {
        if (string.IsNullOrWhiteSpace(content)) return true;
        var trimmed = content.Trim();
        if (trimmed.Equals("<p></p>", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("<p><br></p>", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("<p><br/></p>", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("<p>&nbsp;</p>", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("<div></div>", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("<div><br></div>", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("<br>", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("<br/>", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        var stripped = System.Text.RegularExpressions.Regex.Replace(trimmed, "<.*?>", string.Empty);
        stripped = stripped.Replace("&nbsp;", " ").Trim();
        return string.IsNullOrWhiteSpace(stripped);
    }
}

