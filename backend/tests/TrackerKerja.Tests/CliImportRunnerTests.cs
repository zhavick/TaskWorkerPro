using FluentAssertions;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Enums;
using TrackerKerja.WebApi.Services;
using Xunit;

namespace TrackerKerja.Tests;

public class CliImportRunnerTests
{
    private sealed class FakeSyncService : ISyncService
    {
        public bool ClearCalled { get; private set; }
        public bool ZipImportCalled { get; private set; }
        public bool SqlImportCalled { get; private set; }
        public string? LastTriggeredBy { get; private set; }
        public string? LastSqlContent { get; private set; }
        public long LastZipBytes { get; private set; }

        public Task<SyncPingResponse> GetLocalPingInfoAsync() => throw new NotImplementedException();
        public Task<SyncPingResponse> PingRemoteHostAsync(string hostUrl, string apiKey, bool allowUntrustedSsl = false) => throw new NotImplementedException();
        public Task<SyncCompareResult> CompareWithHostAsync(string hostUrl, string apiKey, bool allowUntrustedSsl = false) => throw new NotImplementedException();
        public Task<byte[]> ExportPackageZipAsync(bool includeFiles) => throw new NotImplementedException();
        public Task<string> ExportSqlDumpAsync() => throw new NotImplementedException();
        public Task<SyncPayload> PrepareSyncPayloadAsync(bool includeFiles) => throw new NotImplementedException();
        public Task<SyncOperationResult> ProcessReceivedPayloadAsync(SyncPayload payload, string? triggeredByUserId) => throw new NotImplementedException();
        public Task<SyncOperationResult> PushToHostAsync(SyncPushRequest request, string? triggeredByUserId) => throw new NotImplementedException();
        public Task<SyncOperationResult> PullFromHostAsync(SyncPullRequest request, string? triggeredByUserId) => throw new NotImplementedException();
        public Task<IReadOnlyList<SyncHistoryDto>> GetSyncHistoryAsync(int limit = 30) => throw new NotImplementedException();

        public Task<int> ClearTransactionalDataAsync()
        {
            ClearCalled = true;
            return Task.FromResult(12);
        }

        public Task<SyncOperationResult> ImportPackageZipAsync(Stream zipStream, string? triggeredByUserId)
        {
            ZipImportCalled = true;
            LastTriggeredBy = triggeredByUserId;
            LastZipBytes = zipStream.Length;
            return Task.FromResult(new SyncOperationResult
            {
                Success = true,
                Message = "ZIP imported via CLI",
                RecordsProcessed = 250,
                Details = new List<string> { "tasks: 120", "projects: 10" }
            });
        }

        public Task<SyncOperationResult> ImportSqlScriptAsync(string sqlContent, string? triggeredByUserId)
        {
            SqlImportCalled = true;
            LastTriggeredBy = triggeredByUserId;
            LastSqlContent = sqlContent;
            return Task.FromResult(new SyncOperationResult
            {
                Success = true,
                Message = "SQL imported via CLI",
                RecordsProcessed = 85
            });
        }
    }

    [Fact]
    public void ParseArgs_ParsesImportZipAndFlagsCorrectly()
    {
        var opts = CliImportRunner.ParseArgs(new[] { "import", "/tmp/backup.zip", "--clean", "--triggered-by", "admin-1" });
        opts.IsCliCommand.Should().BeTrue();
        opts.ShowHelp.Should().BeFalse();
        opts.FilePath.Should().Be("/tmp/backup.zip");
        opts.CleanBeforeImport.Should().BeTrue();
        opts.TriggeredBy.Should().Be("admin-1");
        opts.ParseError.Should().BeNull();
    }

    [Fact]
    public void ParseArgs_NormalWebStartupArgs_ReturnsNotCliCommand()
    {
        var opts = CliImportRunner.ParseArgs(new[] { "--urls", "http://0.0.0.0:5000" });
        opts.IsCliCommand.Should().BeFalse();
    }

    [Fact]
    public async Task ExecuteAsync_WithZipFileAndClean_CallsClearAndZipImport()
    {
        var tmpFile = Path.Combine(Path.GetTempPath(), $"cli_test_{Guid.NewGuid()}.zip");
        await File.WriteAllBytesAsync(tmpFile, new byte[] { 0x50, 0x4B, 0x05, 0x06, 0, 0, 0, 0 });
        try
        {
            var fake = new FakeSyncService();
            var stdout = new StringWriter();
            var stderr = new StringWriter();
            var opts = CliImportRunner.ParseArgs(new[] { "import", tmpFile, "--clean", "--triggered-by=ops-user" });

            var exitCode = await CliImportRunner.ExecuteAsync(opts, fake, stdout, stderr);

            exitCode.Should().Be(0);
            fake.ClearCalled.Should().BeTrue();
            fake.ZipImportCalled.Should().BeTrue();
            fake.SqlImportCalled.Should().BeFalse();
            fake.LastTriggeredBy.Should().Be("ops-user");
            fake.LastZipBytes.Should().Be(8);
            stdout.ToString().Should().Contain("BERHASIL");
            stdout.ToString().Should().Contain("250 record");
        }
        finally
        {
            File.Delete(tmpFile);
        }
    }

    [Fact]
    public async Task ExecuteAsync_WithSqlFile_CallsSqlImport()
    {
        var tmpFile = Path.Combine(Path.GetTempPath(), $"cli_test_{Guid.NewGuid()}.sql");
        await File.WriteAllTextAsync(tmpFile, "INSERT INTO companies(id, name) VALUES (1, 'Demo');");
        try
        {
            var fake = new FakeSyncService();
            var stdout = new StringWriter();
            var stderr = new StringWriter();
            var opts = CliImportRunner.ParseArgs(new[] { $"--import={tmpFile}" });

            var exitCode = await CliImportRunner.ExecuteAsync(opts, fake, stdout, stderr);

            exitCode.Should().Be(0);
            fake.ClearCalled.Should().BeFalse();
            fake.SqlImportCalled.Should().BeTrue();
            fake.LastSqlContent.Should().Contain("INSERT INTO companies");
            stdout.ToString().Should().Contain("85 record");
        }
        finally
        {
            File.Delete(tmpFile);
        }
    }

    [Fact]
    public async Task ExecuteAsync_UnsupportedExtensionOrMissingFile_ReturnsExitCode1()
    {
        var fake = new FakeSyncService();
        var stdout = new StringWriter();
        var stderr = new StringWriter();

        var missingOpts = CliImportRunner.ParseArgs(new[] { "import", "C:\\does_not_exist_12345.zip" });
        (await CliImportRunner.ExecuteAsync(missingOpts, fake, stdout, stderr)).Should().Be(1);
        stderr.ToString().Should().Contain("File tidak ditemukan");

        var tmpTxt = Path.Combine(Path.GetTempPath(), $"cli_test_{Guid.NewGuid()}.txt");
        await File.WriteAllTextAsync(tmpTxt, "hello");
        try
        {
            var badExtOpts = CliImportRunner.ParseArgs(new[] { "import", tmpTxt });
            (await CliImportRunner.ExecuteAsync(badExtOpts, fake, stdout, stderr)).Should().Be(1);
            stderr.ToString().Should().Contain("Format file tidak didukung");
        }
        finally
        {
            File.Delete(tmpTxt);
        }
    }
}
