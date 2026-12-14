using System.Collections.Concurrent;

namespace TrackerKerja.WebApi.Services;

public sealed record SyncExportPartInfo(
    int PartNumber,
    string FileName,
    long OffsetBytes,
    long SizeBytes,
    string DownloadUrl
);

public sealed record SyncExportPrepareResult(
    bool Success,
    string ExportId,
    string Type,
    string BaseFileName,
    long TotalSizeBytes,
    bool IsSplit,
    long SplitThresholdBytes,
    long PartSizeBytes,
    int PartCount,
    List<SyncExportPartInfo> Parts,
    string? ReassembleHint
);

/// <summary>
/// Menyimpan sementara hasil export ZIP/SQL di disk server dan memecahnya secara virtual
/// ke part berukuran 100 MB apabila ukuran total melebihi 200 MB.
/// </summary>
public static class SyncExportSplitStore
{
    public const long DefaultSplitThresholdBytes = 200L * 1024 * 1024; // 200 MB
    public const long DefaultPartSizeBytes = 100L * 1024 * 1024;       // 100 MB

    private sealed record StoredExportEntry(
        string ExportId,
        string FilePath,
        string ContentType,
        SyncExportPrepareResult Metadata,
        DateTimeOffset CreatedAtUtc
    );

    private static readonly ConcurrentDictionary<string, StoredExportEntry> _entries = new();
    private static readonly string _baseTempDir = Path.Combine(Path.GetTempPath(), "trackerkerja_sync_exports");

    public static async Task<SyncExportPrepareResult> SaveAndPlanAsync(
        byte[] fileBytes,
        string type,
        string baseFileName,
        string contentType,
        long splitThresholdBytes = DefaultSplitThresholdBytes,
        long partSizeBytes = DefaultPartSizeBytes)
    {
        CleanupExpired();

        Directory.CreateDirectory(_baseTempDir);
        var exportId = Guid.NewGuid().ToString("N");
        var tempFilePath = Path.Combine(_baseTempDir, $"{exportId}_{baseFileName}");
        await File.WriteAllBytesAsync(tempFilePath, fileBytes);

        long totalBytes = fileBytes.LongLength;
        bool isSplit = totalBytes > splitThresholdBytes;
        int partCount = isSplit ? (int)Math.Ceiling((double)totalBytes / partSizeBytes) : 1;

        var parts = new List<SyncExportPartInfo>(partCount);
        for (int i = 0; i < partCount; i++)
        {
            long offset = isSplit ? i * partSizeBytes : 0;
            long length = isSplit ? Math.Min(partSizeBytes, totalBytes - offset) : totalBytes;
            int partNumber = i + 1;
            string partFileName = isSplit
                ? $"{baseFileName}.part{partNumber:D3}"
                : baseFileName;

            parts.Add(new SyncExportPartInfo(
                partNumber,
                partFileName,
                offset,
                length,
                $"/sync/export-part/{exportId}/{partNumber}"
            ));
        }

        string? reassembleHint = isSplit
            ? $"File melebihi {splitThresholdBytes / (1024 * 1024)} MB dan dipecah menjadi {partCount} bagian (@ {partSizeBytes / (1024 * 1024)} MB). " +
              $"Gabungkan kembali sebelum impor: Windows `copy /b \"{baseFileName}.part*\" \"{baseFileName}\"` atau Linux/macOS `cat \"{baseFileName}.part\"* > \"{baseFileName}\"`."
            : null;

        var metadata = new SyncExportPrepareResult(
            true,
            exportId,
            type,
            baseFileName,
            totalBytes,
            isSplit,
            splitThresholdBytes,
            partSizeBytes,
            partCount,
            parts,
            reassembleHint
        );

        _entries[exportId] = new StoredExportEntry(exportId, tempFilePath, contentType, metadata, DateTimeOffset.UtcNow);
        return metadata;
    }

    public static async Task<(byte[] Bytes, string FileName, string ContentType)?> ReadPartAsync(string exportId, int partNumber)
    {
        if (!_entries.TryGetValue(exportId, out var entry)) return null;
        if (!File.Exists(entry.FilePath)) return null;

        var part = entry.Metadata.Parts.FirstOrDefault(p => p.PartNumber == partNumber);
        if (part == null) return null;

        var buffer = new byte[part.SizeBytes];
        await using var fs = new FileStream(entry.FilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        fs.Seek(part.OffsetBytes, SeekOrigin.Begin);

        int totalRead = 0;
        while (totalRead < buffer.Length)
        {
            int read = await fs.ReadAsync(buffer.AsMemory(totalRead, buffer.Length - totalRead));
            if (read == 0) break;
            totalRead += read;
        }

        if (totalRead != buffer.Length)
        {
            Array.Resize(ref buffer, totalRead);
        }

        var contentType = entry.Metadata.IsSplit ? "application/octet-stream" : entry.ContentType;
        return (buffer, part.FileName, contentType);
    }

    public static void CleanupExpired(TimeSpan? maxAge = null)
    {
        var cutoff = DateTimeOffset.UtcNow - (maxAge ?? TimeSpan.FromHours(2));
        foreach (var kv in _entries)
        {
            if (kv.Value.CreatedAtUtc < cutoff)
            {
                if (_entries.TryRemove(kv.Key, out var removed))
                {
                    try
                    {
                        if (File.Exists(removed.FilePath)) File.Delete(removed.FilePath);
                    }
                    catch { }
                }
            }
        }
    }
}
