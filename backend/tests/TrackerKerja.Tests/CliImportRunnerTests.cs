using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;
using TrackerKerja.WebApi.Services;
using Xunit;

namespace TrackerKerja.Tests;

public class CliImportRunnerTests
{
    private sealed class StubTenantService : ICurrentTenantService
    {
        public int? CompanyId => null;
        public string? CompanyCode => null;
        public string? UserId => null;
        public bool IsSuperAdmin => true;
        public bool IsAdmin => true;
        public bool IsProjectManager => false;
        public bool IsPurgeAdmin => true;
    }

    private sealed class FakeSyncService : ISyncService
    {
        public bool ClearCalled { get; private set; }
        public bool ZipImportCalled { get; private set; }
        public bool SqlImportCalled { get; private set; }
        public bool PullFromHostCalled { get; private set; }
        public SyncPullRequest? LastPullRequest { get; private set; }
        public string? LastTriggeredBy { get; private set; }
        public string? LastSqlContent { get; private set; }
        public long LastZipBytes { get; private set; }

        public Task<SyncPingResponse> GetLocalPingInfoAsync() => Task.FromResult(new SyncPingResponse { TotalTasks = 10 });
        public Task<SyncPingResponse> PingRemoteHostAsync(string hostUrl, string apiKey, bool allowUntrustedSsl = false)
            => Task.FromResult(new SyncPingResponse { InstanceName = "Master-Induk", TotalTasks = 120, ResponseLatencyMs = 15 });

        public Task<SyncCompareResult> CompareWithHostAsync(string hostUrl, string apiKey, bool allowUntrustedSsl = false)
        {
            var local = new SyncPingResponse { InstanceName = "Child-Node", TotalTasks = 10 };
            var host = new SyncPingResponse { InstanceName = "Master-Induk", TotalTasks = 120, ResponseLatencyMs = 15 };
            return Task.FromResult(SyncCompareResult.Create(local, host));
        }

        public Task<byte[]> ExportPackageZipAsync(bool includeFiles) => throw new NotImplementedException();
        public Task<string> ExportSqlDumpAsync() => throw new NotImplementedException();
        public Task<SyncPayload> PrepareSyncPayloadAsync(bool includeFiles) => throw new NotImplementedException();
        public Task<SyncOperationResult> ProcessReceivedPayloadAsync(SyncPayload payload, string? triggeredByUserId) => throw new NotImplementedException();
        public Task<SyncOperationResult> PushToHostAsync(SyncPushRequest request, string? triggeredByUserId) => throw new NotImplementedException();
        public Task<IReadOnlyList<SyncHistoryDto>> GetSyncHistoryAsync(int limit = 30) => throw new NotImplementedException();

        public Task<SyncOperationResult> PullFromHostAsync(SyncPullRequest request, string? triggeredByUserId)
        {
            PullFromHostCalled = true;
            LastPullRequest = request;
            LastTriggeredBy = triggeredByUserId;
            return Task.FromResult(new SyncOperationResult
            {
                Success = true,
                Message = "Berhasil menarik & mengimpor paket dari server induk",
                RecordsProcessed = 412,
                Details = new List<string> { "companies: 5", "tasks: 320" }
            });
        }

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

        public IReadOnlyList<SyncCheckpointSummaryDto> GetActiveSyncCheckpoints(string? direction = null, string? target = null)
            => Array.Empty<SyncCheckpointSummaryDto>();

        public bool ClearSyncCheckpoint(string direction, string target) => false;
    }

    [Fact]
    public void ParseArgs_ParsesImportZipAndFlagsCorrectly()
    {
        var opts = CliImportRunner.ParseArgs(new[] { "import", "/tmp/backup.zip", "--clean", "--triggered-by", "admin-1" });
        opts.IsCliCommand.Should().BeTrue();
        opts.IsRemoteHostImport.Should().BeFalse();
        opts.ShowHelp.Should().BeFalse();
        opts.FilePath.Should().Be("/tmp/backup.zip");
        opts.CleanBeforeImport.Should().BeTrue();
        opts.TriggeredBy.Should().Be("admin-1");
        opts.ParseError.Should().BeNull();
    }

    [Fact]
    public void ParseArgs_ParsesRemoteHostFiveParametersCorrectly()
    {
        var opts = CliImportRunner.ParseArgs(new[]
        {
            "import",
            "--token", "SYNC-SECRET-2026",
            "--admin-password", "AdminPass!123",
            "--host", "tracker.saidilmuna.space",
            "--ssl", "true",
            "--clean", "false"
        });

        opts.IsCliCommand.Should().BeTrue();
        opts.IsRemoteHostImport.Should().BeTrue();
        opts.Token.Should().Be("SYNC-SECRET-2026");
        opts.AdminPassword.Should().Be("AdminPass!123");
        opts.HostUrl.Should().Be("tracker.saidilmuna.space");
        opts.SslEnabled.Should().BeTrue();
        opts.CleanBeforeImport.Should().BeFalse();
        opts.ParseError.Should().BeNull();
    }

    [Fact]
    public void ParseArgs_NormalWebStartupArgs_ReturnsNotCliCommand()
    {
        var opts = CliImportRunner.ParseArgs(new[] { "--urls", "http://0.0.0.0:5000" });
        opts.IsCliCommand.Should().BeFalse();
    }

    [Fact]
    public async Task ExecuteAsync_RemoteHostWithValidAdmin_SslTrue_CleanTrue_PullsFromHttpsHost()
    {
        var fake = new FakeSyncService();
        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var opts = CliImportRunner.ParseArgs(new[]
        {
            "import",
            "--token", "MY-SUPER-SECRET-TOKEN-9999",
            "--admin-password", "ValidAdmin#2026",
            "--host", "tracker.saidilmuna.space/",
            "--ssl", "true",
            "--clean", "true",
            "--non-interactive"
        });

        var exitCode = await CliImportRunner.ExecuteAsync(
            opts,
            fake,
            stdout,
            stderr,
            adminVerifier: (pw, _) => Task.FromResult(
                pw == "ValidAdmin#2026"
                    ? new CliAdminVerifyResult(true, "usr-admin-4", "admin@maktabit.id")
                    : new CliAdminVerifyResult(false, ErrorMessage: "Invalid")));

        exitCode.Should().Be(0);
        fake.PullFromHostCalled.Should().BeTrue();
        fake.LastPullRequest.Should().NotBeNull();
        fake.LastPullRequest!.HostUrl.Should().Be("https://tracker.saidilmuna.space");
        fake.LastPullRequest.ApiKey.Should().Be("MY-SUPER-SECRET-TOKEN-9999");
        fake.LastPullRequest.AllowUntrustedSsl.Should().BeFalse();
        fake.LastPullRequest.CleanBeforeSync.Should().BeTrue();
        fake.LastTriggeredBy.Should().Be("usr-admin-4");
        stdout.ToString().Should().Contain("BERHASIL");
        stdout.ToString().Should().Contain("412 record");
        stdout.ToString().Should().NotContain("MY-SUPER-SECRET-TOKEN-9999"); // Masked!
    }

    [Fact]
    public async Task ExecuteAsync_RemoteHostWithSslFalse_CleanFalse_UsesHttpAndAllowUntrustedSsl()
    {
        var fake = new FakeSyncService();
        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var opts = CliImportRunner.ParseArgs(new[]
        {
            "import-host",
            "--token=TOKEN-LAN-1234",
            "--admin-password=ValidAdmin#2026",
            "--host=192.168.1.50:5010",
            "--ssl=false",
            "--clean=false",
            "--non-interactive"
        });

        var exitCode = await CliImportRunner.ExecuteAsync(
            opts,
            fake,
            stdout,
            stderr,
            adminVerifier: (_, _) => Task.FromResult(new CliAdminVerifyResult(true, "usr-superadmin", "admin@trackerkerja.local")));

        exitCode.Should().Be(0);
        fake.PullFromHostCalled.Should().BeTrue();
        fake.LastPullRequest!.HostUrl.Should().Be("http://192.168.1.50:5010");
        fake.LastPullRequest.AllowUntrustedSsl.Should().BeTrue();
        fake.LastPullRequest.CleanBeforeSync.Should().BeFalse();
    }

    [Fact]
    public async Task ExecuteAsync_RemoteHostWithWrongAdminPassword_BlocksExecution()
    {
        var fake = new FakeSyncService();
        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var opts = CliImportRunner.ParseArgs(new[]
        {
            "import",
            "--host", "https://tracker.saidilmuna.space",
            "--token", "SYNC-SECRET-2026",
            "--admin-password", "WrongPassword!",
            "--ssl", "true",
            "--clean", "true",
            "--non-interactive"
        });

        var exitCode = await CliImportRunner.ExecuteAsync(
            opts,
            fake,
            stdout,
            stderr,
            adminVerifier: (_, _) => Task.FromResult(new CliAdminVerifyResult(false, ErrorMessage: "Password Administrator tidak cocok.")));

        exitCode.Should().Be(1);
        fake.PullFromHostCalled.Should().BeFalse();
        stderr.ToString().Should().Contain("[AUTH ERROR]");
    }

    [Fact]
    public async Task ExecuteAsync_InteractiveRemotePrompt_ReadsAllFiveInputsFromStdin()
    {
        var fake = new FakeSyncService();
        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var stdin = new StringReader(string.Join("\n", new[]
        {
            "https://induk.tracker.id",
            "TOKEN-INTERACTIVE-8888",
            "SecretAdminPass!",
            "false",
            "true"
        }) + "\n");

        var opts = CliImportRunner.ParseArgs(new[] { "import", "--remote" });

        var exitCode = await CliImportRunner.ExecuteAsync(
            opts,
            fake,
            stdout,
            stderr,
            adminVerifier: (pw, _) => Task.FromResult(
                pw == "SecretAdminPass!"
                    ? new CliAdminVerifyResult(true, "usr-admin", "admin@tracker.id")
                    : new CliAdminVerifyResult(false)),
            stdin: stdin);

        exitCode.Should().Be(0);
        fake.PullFromHostCalled.Should().BeTrue();
        fake.LastPullRequest!.HostUrl.Should().Be("https://induk.tracker.id");
        fake.LastPullRequest.ApiKey.Should().Be("TOKEN-INTERACTIVE-8888");
        fake.LastPullRequest.AllowUntrustedSsl.Should().BeTrue(); // ssl = false
        fake.LastPullRequest.CleanBeforeSync.Should().BeTrue();   // clean = true
    }

    [Fact]
    public async Task VerifyAdminPasswordAsync_AcceptsRealAdmin_AndRejectsRegularMemberOrWrongPassword()
    {
        var dbOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"CliAdminAuth_{Guid.NewGuid():N}")
            .Options;

        await using var ctx = new AppDbContext(dbOptions, new StubTenantService());
        ctx.Roles.AddRange(
            new AppRole { Id = "r-admin", Name = "Administrator", NormalizedName = "ADMINISTRATOR" },
            new AppRole { Id = "r-member", Name = "Member", NormalizedName = "MEMBER" }
        );
        ctx.Users.AddRange(
            new AppUser
            {
                Id = "u-admin",
                Email = "chief.admin@company.id",
                UserName = "chief.admin@company.id",
                FullName = "Chief Admin",
                JobTitle = "System Engineer",
                PasswordHash = PasswordHasher.HashPassword("CorrectAdmin#99"),
                IsApproved = true,
                IsActive = true
            },
            new AppUser
            {
                Id = "u-staff",
                Email = "staff@company.id",
                UserName = "staff@company.id",
                FullName = "Regular Staff",
                JobTitle = "Developer",
                PasswordHash = PasswordHasher.HashPassword("StaffPassword#11"),
                IsApproved = true,
                IsActive = true
            }
        );
        ctx.UserRoles.AddRange(
            new AppUserRole { UserId = "u-admin", RoleId = "r-admin" },
            new AppUserRole { UserId = "u-staff", RoleId = "r-member" }
        );
        await ctx.SaveChangesAsync();

        // 1. Non-admin member password must be rejected
        var staffAttempt = await CliImportRunner.VerifyAdminPasswordAsync(ctx, "StaffPassword#11");
        staffAttempt.IsValid.Should().BeFalse();

        // 2. Wrong admin password must be rejected
        var wrongAttempt = await CliImportRunner.VerifyAdminPasswordAsync(ctx, "WrongPassword");
        wrongAttempt.IsValid.Should().BeFalse();

        // 3. Valid admin password must succeed
        var adminAttempt = await CliImportRunner.VerifyAdminPasswordAsync(ctx, "CorrectAdmin#99");
        adminAttempt.IsValid.Should().BeTrue();
        adminAttempt.UserId.Should().Be("u-admin");
        adminAttempt.Email.Should().Be("chief.admin@company.id");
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
