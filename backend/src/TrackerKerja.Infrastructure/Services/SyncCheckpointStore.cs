using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TrackerKerja.Application.DTOs;

namespace TrackerKerja.Infrastructure.Services;

public sealed class SyncCheckpointState
{
    public string Direction { get; set; } = "push"; // "push" | "import_zip"
    public string Target { get; set; } = string.Empty;
    public string Status { get; set; } = "InProgress"; // "InProgress" | "Failed"
    public int TotalPlannedBatches { get; set; }
    public HashSet<string> CompletedBatchKeys { get; set; } = new(StringComparer.Ordinal);
    public int CompletedDataBatches { get; set; }
    public int CompletedFileBatches { get; set; }
    public int CompletedRecordsCount { get; set; }
    public int CompletedFilesCount { get; set; }
    public string? LastErrorMessage { get; set; }
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Menyimpan progres (checkpoint) sinkronisasi bertahap ke disk agar ketika proses gagal
/// di tengah jalan, percobaan berikutnya cukup melanjutkan batch yang belum terimport saja.
/// </summary>
public sealed class SyncCheckpointStore
{
    private const string FolderName = ".sync-checkpoints";
    private readonly string _checkpointDir;
    private static readonly object FileLock = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public SyncCheckpointStore(string uploadBasePath)
    {
        _checkpointDir = Path.Combine(Path.GetFullPath(uploadBasePath), FolderName);
    }

    public static string BuildDataSliceKey(SyncDataBatchSlice slice)
    {
        return $"data|{slice.DomainLabel}|{slice.PeriodLabel}";
    }

    public static string BuildFileSliceKey(SyncFileBatchSlice slice)
    {
        var pathsSig = ComputeShortHash(string.Join("\n", slice.Files.Select(f => $"{f.RelativeUploadPath}:{f.SizeBytes}")));
        return $"file|{slice.PeriodLabel}|{slice.Files.Count}|{slice.TotalRawBytes}|{pathsSig}";
    }

    public static string BuildFileChunkKey(string relativeUploadPath, int chunkIndex, int totalChunks, long sizeBytes)
    {
        var normalized = relativeUploadPath.Replace('\\', '/').TrimStart('/');
        return $"chunk|{normalized}|{chunkIndex}/{totalChunks}|{sizeBytes}";
    }

    public static string BuildZipImportTargetKey(long zipLength, long dataEntryLength, int fileCount, IEnumerable<string> samplePaths)
    {
        var sig = ComputeShortHash($"{zipLength}|{dataEntryLength}|{fileCount}|{string.Join("|", samplePaths.OrderBy(p => p, StringComparer.OrdinalIgnoreCase).Take(50))}");
        return $"zip:{zipLength}:{fileCount}:{sig}";
    }

    public static string NormalizeTarget(string target)
    {
        return (target ?? string.Empty).Trim().TrimEnd('/').ToLowerInvariant();
    }

    public SyncCheckpointState? Load(string direction, string target)
    {
        var path = GetCheckpointFilePath(direction, target);
        lock (FileLock)
        {
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                var json = File.ReadAllText(path, Encoding.UTF8);
                var state = JsonSerializer.Deserialize<SyncCheckpointState>(json, JsonOptions);
                if (state == null)
                {
                    return null;
                }
                state.CompletedBatchKeys = new HashSet<string>(
                    state.CompletedBatchKeys ?? new HashSet<string>(),
                    StringComparer.Ordinal);
                return state;
            }
            catch
            {
                return null;
            }
        }
    }

    public void Save(SyncCheckpointState state)
    {
        state.UpdatedAt = DateTimeOffset.UtcNow;
        var path = GetCheckpointFilePath(state.Direction, state.Target);
        lock (FileLock)
        {
            Directory.CreateDirectory(_checkpointDir);
            var tempPath = $"{path}.{Guid.NewGuid():N}.tmp";
            var json = JsonSerializer.Serialize(state, JsonOptions);
            File.WriteAllText(tempPath, json, Encoding.UTF8);
            File.Move(tempPath, path, overwrite: true);
        }
    }

    public bool Delete(string direction, string target)
    {
        var path = GetCheckpointFilePath(direction, target);
        lock (FileLock)
        {
            if (!File.Exists(path))
            {
                return false;
            }
            File.Delete(path);
            return true;
        }
    }

    public IReadOnlyList<SyncCheckpointSummaryDto> ListIncomplete(string? directionFilter = null, string? targetFilter = null)
    {
        var results = new List<SyncCheckpointSummaryDto>();
        lock (FileLock)
        {
            if (!Directory.Exists(_checkpointDir))
            {
                return results;
            }

            var normDir = string.IsNullOrWhiteSpace(directionFilter) ? null : directionFilter.Trim().ToLowerInvariant();
            var normTarget = string.IsNullOrWhiteSpace(targetFilter) ? null : NormalizeTarget(targetFilter);

            foreach (var file in Directory.GetFiles(_checkpointDir, "*.json"))
            {
                try
                {
                    var json = File.ReadAllText(file, Encoding.UTF8);
                    var state = JsonSerializer.Deserialize<SyncCheckpointState>(json, JsonOptions);
                    if (state == null) continue;

                    if (normDir != null && !string.Equals(state.Direction, normDir, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    if (normTarget != null && !string.Equals(NormalizeTarget(state.Target), normTarget, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var completedBatches = state.CompletedDataBatches + state.CompletedFileBatches;
                    var remaining = Math.Max(0, state.TotalPlannedBatches - completedBatches);

                    results.Add(new SyncCheckpointSummaryDto(
                        Direction: state.Direction,
                        Target: state.Target,
                        Status: state.Status,
                        TotalPlannedBatches: state.TotalPlannedBatches,
                        CompletedBatches: completedBatches,
                        CompletedDataBatches: state.CompletedDataBatches,
                        CompletedFileBatches: state.CompletedFileBatches,
                        RemainingBatches: remaining,
                        CompletedRecordsCount: state.CompletedRecordsCount,
                        CompletedFilesCount: state.CompletedFilesCount,
                        LastErrorMessage: state.LastErrorMessage,
                        StartedAt: state.StartedAt,
                        UpdatedAt: state.UpdatedAt
                    ));
                }
                catch
                {
                    // Abaikan berkas checkpoint yang rusak
                }
            }
        }

        return results.OrderByDescending(r => r.UpdatedAt).ToList();
    }

    private string GetCheckpointFilePath(string direction, string target)
    {
        var key = $"{(direction ?? "push").Trim().ToLowerInvariant()}|{NormalizeTarget(target)}";
        var hash = ComputeShortHash(key, 24);
        return Path.Combine(_checkpointDir, $"{hash}.json");
    }

    private static string ComputeShortHash(string input, int length = 16)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        var hex = Convert.ToHexString(bytes).ToLowerInvariant();
        return hex[..Math.Min(length, hex.Length)];
    }
}
