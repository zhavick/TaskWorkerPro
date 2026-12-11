using System.Diagnostics;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;

namespace TrackerKerja.WebApi.Services;

public sealed record CliImportOptions(
    bool IsCliCommand,
    bool ShowHelp,
    string? FilePath,
    bool CleanBeforeImport,
    string TriggeredBy,
    string? ParseError = null
);

/// <summary>
/// Menjalankan proses import file .zip / .sql secara langsung melalui CLI di terminal server
/// tanpa melalui batas ukuran upload browser / HTTP timeout.
/// </summary>
public static class CliImportRunner
{
    public static CliImportOptions ParseArgs(string[] args)
    {
        if (args == null || args.Length == 0)
        {
            return new CliImportOptions(false, false, null, false, "cli-import");
        }

        bool isCli = false;
        bool showHelp = false;
        bool clean = false;
        string triggeredBy = "cli-import";
        string? filePath = null;

        for (int i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (arg.Equals("import", StringComparison.OrdinalIgnoreCase) ||
                arg.Equals("--import", StringComparison.OrdinalIgnoreCase) ||
                arg.Equals("-i", StringComparison.OrdinalIgnoreCase))
            {
                isCli = true;
                if (i + 1 < args.Length && !args[i + 1].StartsWith("-"))
                {
                    filePath = args[++i];
                }
            }
            else if (arg.StartsWith("--import=", StringComparison.OrdinalIgnoreCase))
            {
                isCli = true;
                filePath = arg["--import=".Length..].Trim('"');
            }
            else if (arg.Equals("--clean", StringComparison.OrdinalIgnoreCase) ||
                     arg.Equals("--clear", StringComparison.OrdinalIgnoreCase))
            {
                clean = true;
            }
            else if (arg.Equals("--triggered-by", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                triggeredBy = args[++i];
            }
            else if (arg.StartsWith("--triggered-by=", StringComparison.OrdinalIgnoreCase))
            {
                triggeredBy = arg["--triggered-by=".Length..].Trim('"');
            }
            else if (arg.Equals("--help", StringComparison.OrdinalIgnoreCase) ||
                     arg.Equals("-h", StringComparison.OrdinalIgnoreCase))
            {
                if (isCli || args.Length == 1)
                {
                    isCli = true;
                    showHelp = true;
                }
            }
            else if (isCli && string.IsNullOrWhiteSpace(filePath) && !arg.StartsWith("-"))
            {
                filePath = arg;
            }
        }

        if (!isCli)
        {
            return new CliImportOptions(false, false, null, false, triggeredBy);
        }

        if (showHelp)
        {
            return new CliImportOptions(true, true, null, clean, triggeredBy);
        }

        if (string.IsNullOrWhiteSpace(filePath))
        {
            return new CliImportOptions(true, false, null, clean, triggeredBy,
                "Path file .zip atau .sql wajib diisi. Contoh: dotnet TrackerKerja.WebApi.dll import /path/to/backup.zip");
        }

        return new CliImportOptions(true, false, filePath.Trim('"'), clean, triggeredBy);
    }

    public static void PrintUsage(TextWriter output)
    {
        output.WriteLine("================================================================");
        output.WriteLine(" TrackerKerja Modern — CLI Data Import Tool (.ZIP / .SQL)");
        output.WriteLine("================================================================");
        output.WriteLine("Penggunaan:");
        output.WriteLine("  dotnet TrackerKerja.WebApi.dll import <path-file.zip|sql> [opsi]");
        output.WriteLine("  dotnet run --project backend/src/TrackerKerja.WebApi -- import <path-file.zip|sql> [opsi]");
        output.WriteLine();
        output.WriteLine("Opsi:");
        output.WriteLine("  --clean                  Kosongkan data operasional sebelum import");
        output.WriteLine("  --triggered-by <userId>  ID user pencatat di SyncHistory (default: cli-import)");
        output.WriteLine("  --help, -h               Tampilkan bantuan ini");
        output.WriteLine();
        output.WriteLine("Contoh:");
        output.WriteLine("  dotnet TrackerKerja.WebApi.dll import /tmp/trackerkerja_backup.zip");
        output.WriteLine("  dotnet TrackerKerja.WebApi.dll import /tmp/dump.sql --clean");
        output.WriteLine("================================================================");
    }

    public static async Task<int> ExecuteAsync(
        CliImportOptions options,
        ISyncService syncService,
        TextWriter? stdout = null,
        TextWriter? stderr = null)
    {
        stdout ??= Console.Out;
        stderr ??= Console.Error;

        if (options.ShowHelp)
        {
            PrintUsage(stdout);
            return 0;
        }

        if (!string.IsNullOrWhiteSpace(options.ParseError))
        {
            await stderr.WriteLineAsync($"[ERROR] {options.ParseError}");
            PrintUsage(stdout);
            return 1;
        }

        var fullPath = Path.GetFullPath(options.FilePath!);
        if (!File.Exists(fullPath))
        {
            await stderr.WriteLineAsync($"[ERROR] File tidak ditemukan: {fullPath}");
            return 1;
        }

        var ext = Path.GetExtension(fullPath).ToLowerInvariant();
        if (ext != ".zip" && ext != ".sql")
        {
            await stderr.WriteLineAsync($"[ERROR] Format file tidak didukung '{ext}'. Hanya file .zip atau .sql yang diperbolehkan.");
            return 1;
        }

        var fileInfo = new FileInfo(fullPath);
        var sizeLabel = fileInfo.Length >= 1024 * 1024
            ? $"{fileInfo.Length / (1024.0 * 1024.0):F2} MB"
            : $"{fileInfo.Length / 1024.0:F2} KB";

        await stdout.WriteLineAsync("================================================================");
        await stdout.WriteLineAsync(" TrackerKerja Modern — CLI Data Import");
        await stdout.WriteLineAsync("================================================================");
        await stdout.WriteLineAsync($" File         : {fullPath}");
        await stdout.WriteLineAsync($" Tipe         : {(ext == ".zip" ? "Paket Sinkronisasi ZIP" : "Skrip Dump SQL")}");
        await stdout.WriteLineAsync($" Ukuran       : {sizeLabel}");
        await stdout.WriteLineAsync($" Clean Before : {(options.CleanBeforeImport ? "YA (hapus data operasional lama)" : "TIDAK (merge/upsert)")}");
        await stdout.WriteLineAsync($" Triggered By : {options.TriggeredBy}");
        await stdout.WriteLineAsync("----------------------------------------------------------------");

        var sw = Stopwatch.StartNew();
        try
        {
            if (options.CleanBeforeImport)
            {
                await stdout.WriteLineAsync("[1/2] Mengosongkan data operasional lama...");
                var clearedTables = await syncService.ClearTransactionalDataAsync();
                await stdout.WriteLineAsync($"      Selesai ({clearedTables} tabel dibersihkan).");
            }

            await stdout.WriteLineAsync(options.CleanBeforeImport
                ? "[2/2] Memulai proses import data..."
                : "[1/1] Memulai proses import data...");

            SyncOperationResult result;
            if (ext == ".zip")
            {
                await using var fs = File.OpenRead(fullPath);
                result = await syncService.ImportPackageZipAsync(fs, options.TriggeredBy);
            }
            else
            {
                var sqlContent = await File.ReadAllTextAsync(fullPath);
                result = await syncService.ImportSqlScriptAsync(sqlContent, options.TriggeredBy);
            }

            sw.Stop();
            await stdout.WriteLineAsync("----------------------------------------------------------------");
            await stdout.WriteLineAsync($" Status   : {(result.Success ? "BERHASIL" : "GAGAL")}");
            await stdout.WriteLineAsync($" Pesan    : {result.Message}");
            await stdout.WriteLineAsync($" Diproses : {result.RecordsProcessed} record");
            await stdout.WriteLineAsync($" Durasi   : {sw.Elapsed.TotalSeconds:F2} detik");

            if (result.Details != null && result.Details.Count > 0)
            {
                await stdout.WriteLineAsync(" Rincian  :");
                foreach (var detail in result.Details)
                {
                    await stdout.WriteLineAsync($"   - {detail}");
                }
            }
            await stdout.WriteLineAsync("================================================================");

            return result.Success ? 0 : 1;
        }
        catch (Exception ex)
        {
            sw.Stop();
            await stderr.WriteLineAsync($"[ERROR] Proses import gagal setelah {sw.Elapsed.TotalSeconds:F2} detik: {ex.Message}");
            if (ex.InnerException != null)
            {
                await stderr.WriteLineAsync($"[DETAIL] {ex.InnerException.Message}");
            }
            return 1;
        }
    }
}
