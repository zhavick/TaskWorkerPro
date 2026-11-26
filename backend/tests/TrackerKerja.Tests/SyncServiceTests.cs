using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Domain.Enums;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;
using Xunit;

namespace TrackerKerja.Tests;

public class SyncServiceTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly string _tempUploadDir;
    private readonly SyncService _syncService;

    public SyncServiceTests()
    {
        var dbName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        var tenantService = new FakeTenantService(1, "TEST", "test-user-id", true);
        _context = new AppDbContext(options, tenantService);

        _tempUploadDir = Path.Combine(Path.GetTempPath(), "TrackerKerjaSyncTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempUploadDir);

        _syncService = new SyncService(_context, _tempUploadDir, httpClientFactory: null);
    }

    public void Dispose()
    {
        _context.Dispose();
        if (Directory.Exists(_tempUploadDir))
        {
            try
            {
                Directory.Delete(_tempUploadDir, recursive: true);
            }
            catch
            {
                // Ignore cleanup error in test temp folder
            }
        }
    }

    [Fact]
    public async Task GetLocalPingInfoAsync_ShouldReturnAccurateCounts()
    {
        // Arrange
        _context.Companies.Add(new Company { Id = 101, Name = "Cabang Surabaya", Code = "SBY" });
        _context.Users.Add(new AppUser { Id = "usr-1", UserName = "andi", FullName = "Andi Pratama" });
        _context.Projects.Add(new Project { Id = 201, Name = "Sistem Inventory", CompanyId = 101 });
        _context.Tasks.Add(new WorkTask { Id = 301, Title = "Setup Server", ProjectId = 201 });
        _context.Notes.Add(new WorkNote { Id = 401, Title = "Catatan Instalasi" });
        await _context.SaveChangesAsync();

        // Act
        var ping = await _syncService.GetLocalPingInfoAsync();

        // Assert
        Assert.NotNull(ping);
        Assert.True(ping.Ready);
        Assert.True(ping.TotalCompanies >= 1);
        Assert.True(ping.TotalUsers >= 1);
        Assert.True(ping.TotalProjects >= 1);
        Assert.True(ping.TotalTasks >= 1);
        Assert.True(ping.TotalNotes >= 1);
    }

    [Fact]
    public async Task ExportPackageZipAsync_ShouldContainManifestAndSyncData()
    {
        // Arrange
        _context.Companies.Add(new Company { Id = 102, Name = "Cabang Bandung", Code = "BDG" });
        _context.Tasks.Add(new WorkTask { Id = 302, Title = "Migrasi Database" });
        await _context.SaveChangesAsync();

        // Act
        var zipBytes = await _syncService.ExportPackageZipAsync(includeFiles: false);

        // Assert
        Assert.NotNull(zipBytes);
        Assert.True(zipBytes.Length > 0);

        using var memoryStream = new MemoryStream(zipBytes);
        using var archive = new ZipArchive(memoryStream, ZipArchiveMode.Read);

        var manifestEntry = archive.GetEntry("manifest.json");
        Assert.NotNull(manifestEntry);

        var dataEntry = archive.GetEntry("sync_data.json");
        Assert.NotNull(dataEntry);

        var sqlEntry = archive.GetEntry("sync_data.sql");
        Assert.NotNull(sqlEntry);

        using var reader = new StreamReader(manifestEntry.Open(), Encoding.UTF8);
        var manifestJson = await reader.ReadToEndAsync();
        var manifest = JsonSerializer.Deserialize<SyncManifest>(manifestJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(manifest);
        Assert.True(manifest.EntityCount >= 2);
    }

    [Fact]
    public async Task ExportSqlDumpAsync_ShouldGenerateValidSqlScript()
    {
        // Arrange
        _context.Companies.Add(new Company { Id = 103, Name = "Cabang Semarang", Code = "SMG" });
        _context.Tasks.Add(new WorkTask { Id = 303, Title = "Backup Server" });
        await _context.SaveChangesAsync();

        // Act
        var sql = await _syncService.ExportSqlDumpAsync();

        // Assert
        Assert.NotNull(sql);
        Assert.Contains("companies", sql);
        Assert.Contains("Cabang Semarang", sql);
        Assert.Contains("SMG", sql);
        Assert.Contains("tasks", sql);
        Assert.Contains("Backup Server", sql);

        var historyList = await _syncService.GetSyncHistoryAsync(10);
        Assert.Contains(historyList, h => h.Direction == "ExportSql" && h.Status == "Success");
    }

    [Fact]
    public async Task ImportSqlScriptAsync_ShouldExecuteStatementsAndRecordHistory()
    {
        // Arrange
        var sqlScript = @"
            -- Sample SQL import
            INSERT OR REPLACE INTO companies (id, name, code) VALUES (777, 'Cabang Bali', 'DPS');
            INSERT OR REPLACE INTO tasks (id, title) VALUES (888, 'Audit Keamanan');
        ";

        // Act
        var result = await _syncService.ImportSqlScriptAsync(sqlScript, "test-admin");

        // Assert
        Assert.True(result.Success);
        Assert.True(result.RecordsProcessed >= 2);

        var historyList = await _syncService.GetSyncHistoryAsync(10);
        Assert.Contains(historyList, h => h.Direction == "ImportSql" && h.Status == "Success");
    }

    [Fact]
    public async Task ProcessReceivedPayloadAsync_ShouldMergeEntitiesAndRecordHistory()
    {
        // Arrange
        var payload = new SyncPayload
        {
            Manifest = new SyncManifest
            {
                SourceInstance = "Node-Test",
                Version = "1.0.0",
                EntityCount = 2
            },
            Data = new SyncDatabaseData
            {
                Companies = new List<CompanySyncDto>
                {
                    new() { Id = 888, Name = "Remote Company", Code = "RMT" }
                },
                Tasks = new List<TaskSyncDto>
                {
                    new() { Id = 999, Title = "Remote Sync Task", CompanyId = 888 }
                }
            }
        };

        // Act
        var result = await _syncService.ProcessReceivedPayloadAsync(payload, triggeredByUserId: "admin-id");

        // Assert
        Assert.True(result.Success);
        Assert.True(result.RecordsProcessed >= 2);

        var insertedCompany = await _context.Companies.FindAsync(888);
        Assert.NotNull(insertedCompany);
        Assert.Equal("Remote Company", insertedCompany.Name);

        var insertedTask = await _context.Tasks.FindAsync(999);
        Assert.NotNull(insertedTask);
        Assert.Equal("Remote Sync Task", insertedTask.Title);

        var historyList = await _syncService.GetSyncHistoryAsync(10);
        Assert.NotEmpty(historyList);
        Assert.Contains(historyList, h => h.TotalRecordsSynced >= 2);
    }

    [Fact]
    public async Task ImportPackageZipAsync_WithUserProfileAndAttachments_ShouldExtractFilesAndBindData()
    {
        // Arrange
        // Existing user in target db (simulating host induk)
        _context.Users.Add(new AppUser
        {
            Id = "usr-host",
            UserName = "budi",
            NormalizedUserName = "BUDI",
            Email = "budi@corporate.com",
            NormalizedEmail = "BUDI@CORPORATE.COM",
            FullName = "Budi Santoso",
            JobTitle = "Staff Lama",
            AvatarColor = "#10B981"
        });
        await _context.SaveChangesAsync();

        // Create a zip with avatars, covers, notes, and user data
        using var zipMs = new MemoryStream();
        using (var archive = new ZipArchive(zipMs, ZipArchiveMode.Create, leaveOpen: true))
        {
            var manifestEntry = archive.CreateEntry("manifest.json");
            using (var writer = new StreamWriter(manifestEntry.Open()))
            {
                await writer.WriteAsync(JsonSerializer.Serialize(new SyncManifest { EntityCount = 2 }));
            }

            var syncData = new SyncDatabaseData
            {
                Users = new List<UserSyncDto>
                {
                    new()
                    {
                        Id = "usr-remote-different-id",
                        UserName = "budi",
                        NormalizedUserName = "BUDI",
                        Email = "budi@corporate.com",
                        NormalizedEmail = "BUDI@CORPORATE.COM",
                        FullName = "Budi Santoso Updated",
                        JobTitle = "Senior Lead Architect",
                        AvatarColor = "#6366F1",
                        ProfilePictureUrl = "/uploads/users/budi/avatar/budi_avatar.png",
                        CoverPictureUrl = "/uploads/users/budi/cover/budi_cover.jpg"
                    }
                },
                NoteAttachments = new List<NoteAttachmentSyncDto>
                {
                    new()
                    {
                        Id = 9999,
                        NoteId = 555,
                        FileName = "blueprint.pdf",
                        FilePath = @"C:\OldMachine\TrackerKerja\frontend\public\uploads\notes\555\blueprint.pdf",
                        FileSize = 1024,
                        ContentType = "application/pdf",
                        FileExtension = ".pdf"
                    }
                }
            };

            var dataEntry = archive.CreateEntry("sync_data.json");
            using (var writer = new StreamWriter(dataEntry.Open()))
            {
                await writer.WriteAsync(JsonSerializer.Serialize(syncData));
            }

            // Avatar physical file
            var avatarEntry = archive.CreateEntry("uploads/users/budi/avatar/budi_avatar.png");
            using (var writer = new StreamWriter(avatarEntry.Open()))
            {
                await writer.WriteAsync("FAKE_IMAGE_DATA_AVATAR");
            }

            // Cover physical file
            var coverEntry = archive.CreateEntry("uploads/users/budi/cover/budi_cover.jpg");
            using (var writer = new StreamWriter(coverEntry.Open()))
            {
                await writer.WriteAsync("FAKE_IMAGE_DATA_COVER");
            }

            // Note attachment file
            var noteFileEntry = archive.CreateEntry("uploads/notes/555/blueprint.pdf");
            using (var writer = new StreamWriter(noteFileEntry.Open()))
            {
                await writer.WriteAsync("FAKE_PDF_NOTE_CONTENT");
            }
        }

        zipMs.Position = 0;

        // Act
        var result = await _syncService.ImportPackageZipAsync(zipMs, "admin-trigger");

        // Assert
        Assert.True(result.Success);

        // 1. User profile data binding in host
        var updatedUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == "budi@corporate.com");
        Assert.NotNull(updatedUser);
        Assert.Equal("Budi Santoso Updated", updatedUser.FullName);
        Assert.Equal("Senior Lead Architect", updatedUser.JobTitle);
        Assert.Equal("/uploads/users/budi/avatar/budi_avatar.png", updatedUser.ProfilePictureUrl);
        Assert.Equal("/uploads/users/budi/cover/budi_cover.jpg", updatedUser.CoverPictureUrl);

        // 2. Note attachment data binding with normalized path
        var attachment = await _context.NoteAttachments.FindAsync(9999);
        Assert.NotNull(attachment);
        Assert.Equal("/uploads/notes/555/blueprint.pdf", attachment.FilePath);

        // 3. Physical file presence on disk in _tempUploadDir
        var avatarFile = Path.Combine(_tempUploadDir, "users", "budi", "avatar", "budi_avatar.png");
        Assert.True(File.Exists(avatarFile));
        Assert.Equal("FAKE_IMAGE_DATA_AVATAR", await File.ReadAllTextAsync(avatarFile));

        var coverFile = Path.Combine(_tempUploadDir, "users", "budi", "cover", "budi_cover.jpg");
        Assert.True(File.Exists(coverFile));
        Assert.Equal("FAKE_IMAGE_DATA_COVER", await File.ReadAllTextAsync(coverFile));

        var noteFile = Path.Combine(_tempUploadDir, "notes", "555", "blueprint.pdf");
        Assert.True(File.Exists(noteFile));
        Assert.Equal("FAKE_PDF_NOTE_CONTENT", await File.ReadAllTextAsync(noteFile));
    }

    [Fact]
    public async Task ImportPackageZipAsync_MaliciousPathTraversal_ShouldRejectZipSlip()
    {
        // Arrange: build a ZIP containing an entry with path traversal (e.g. "../../evil.txt")
        using var maliciousStream = new MemoryStream();
        using (var archive = new ZipArchive(maliciousStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var manifestEntry = archive.CreateEntry("manifest.json");
            using (var writer = new StreamWriter(manifestEntry.Open()))
            {
                await writer.WriteAsync(JsonSerializer.Serialize(new SyncManifest { EntityCount = 0 }));
            }

            var dataEntry = archive.CreateEntry("sync_data.json");
            using (var writer = new StreamWriter(dataEntry.Open()))
            {
                await writer.WriteAsync(JsonSerializer.Serialize(new SyncDatabaseData()));
            }

            var maliciousEntry = archive.CreateEntry("../../../evil.txt");
            using (var writer = new StreamWriter(maliciousEntry.Open()))
            {
                await writer.WriteAsync("Malicious payload");
            }
        }

        maliciousStream.Position = 0;

        // Act
        var result = await _syncService.ImportPackageZipAsync(maliciousStream, "test-user");

        // Assert: Zip slip attempt must be rejected
        Assert.False(result.Success);
        Assert.Contains("Zip Slip", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PrepareSyncPayloadAsync_ShouldIncludeTimesheetsAttendancesAndMasterData()
    {
        // Arrange
        _context.Users.Add(new AppUser { Id = "usr-sync-1", UserName = "andi", FullName = "Andi Pratama" });
        _context.Tasks.Add(new WorkTask { Id = 801, Title = "Sinkronisasi Fitur Baru" });
        _context.Sessions.Add(new WorkSession
        {
            Id = 901,
            TaskId = 801,
            UserId = "usr-sync-1",
            StartTime = DateTimeOffset.UtcNow.AddHours(-2),
            EndTime = DateTimeOffset.UtcNow,
            Duration = 7200,
            Notes = "Sesi lembur timesheet"
        });
        _context.Attendances.Add(new Attendance
        {
            Id = 951,
            UserId = "usr-sync-1",
            Date = DateOnly.FromDateTime(DateTime.UtcNow),
            Type = AttendanceType.Present,
            WorkLocation = WorkLocation.WFO,
            Status = 1,
            TotalHours = 8.0
        });
        _context.MasterBadges.Add(new MasterBadge
        {
            Id = 701,
            Code = "NIGHT_OWL",
            Name = "Burung Hantu Malam",
            Category = "Timesheet",
            Points = 150,
            Rarity = BadgeRarity.Rare
        });
        _context.EmailTemplates.Add(new EmailTemplate
        {
            Id = 601,
            EventCode = "SYNC_ALERT",
            EventName = "Peringatan Sinkronisasi",
            Subject = "Pemberitahuan Sinkronisasi Selesai",
            BodyHtml = "<p>Sinkronisasi berhasil.</p>"
        });
        _context.SystemSettings.Add(new SystemSetting
        {
            Key = "Sync_TestKey",
            Value = "TestValue123",
            Description = "Pengaturan uji coba"
        });
        await _context.SaveChangesAsync();

        // Act
        var payload = await _syncService.PrepareSyncPayloadAsync(includeFiles: false);

        // Assert
        Assert.NotNull(payload);
        Assert.NotNull(payload.Data);
        Assert.Contains(payload.Data.Sessions, s => s.Id == 901);
        Assert.Contains(payload.Data.Attendances, a => a.Id == 951);
        Assert.Contains(payload.Data.MasterBadges, b => b.Code == "NIGHT_OWL");
        Assert.Contains(payload.Data.EmailTemplates, e => e.EventCode == "SYNC_ALERT");
        Assert.Contains(payload.Data.SystemSettings, s => s.Key == "Sync_TestKey");
        Assert.Contains("sessions", payload.Manifest.IncludedTables);
        Assert.Contains("attendances", payload.Manifest.IncludedTables);
        Assert.Contains("master_badges", payload.Manifest.IncludedTables);
        Assert.Contains("email_templates", payload.Manifest.IncludedTables);
    }

    [Fact]
    public async Task ImportPackageZipAsync_ShouldMergeTimesheetsAttendancesAndMasterData()
    {
        // Arrange
        _context.Users.Add(new AppUser { Id = "usr-dest-1", NormalizedEmail = "DEV@TRACKERKERJA.LOCAL", FullName = "Local Dev" });
        _context.Tasks.Add(new WorkTask { Id = 802, Title = "Backend Testing Task" });
        await _context.SaveChangesAsync();

        var syncData = new SyncDatabaseData
        {
            Sessions = new List<SessionSyncDto>
            {
                new SessionSyncDto
                {
                    Id = 902,
                    TaskId = 802,
                    UserId = "DEV@TRACKERKERJA.LOCAL", // Matching by email fallback
                    StartTime = DateTimeOffset.UtcNow.AddHours(-1),
                    EndTime = DateTimeOffset.UtcNow,
                    Duration = 3600,
                    Notes = "Timesheet dari host induk"
                }
            },
            Attendances = new List<AttendanceSyncDto>
            {
                new AttendanceSyncDto
                {
                    Id = 952,
                    UserId = "DEV@TRACKERKERJA.LOCAL",
                    Date = new DateOnly(2026, 10, 22),
                    Type = AttendanceType.Present,
                    WorkLocation = WorkLocation.WFO,
                    Status = 1,
                    TotalHours = 8.5,
                    Notes = "Presensi dari host induk"
                }
            },
            MasterBadges = new List<MasterBadgeSyncDto>
            {
                new MasterBadgeSyncDto
                {
                    Id = 702,
                    Code = "EARLY_BIRD",
                    Name = "Rajin Subuh",
                    Category = "Presensi",
                    Points = 150,
                    Rarity = BadgeRarity.Rare
                }
            },
            EmailTemplates = new List<EmailTemplateSyncDto>
            {
                new EmailTemplateSyncDto
                {
                    Id = 602,
                    EventCode = "REMOTE_HOST_SYNC",
                    EventName = "Host Induk Sync",
                    Subject = "Sync Notification",
                    BodyHtml = "<p>Data presensi & timesheet berhasil diambil</p>"
                }
            },
            SystemSettings = new List<SystemSettingSyncDto>
            {
                new SystemSettingSyncDto
                {
                    Key = "Sync_HostMasterMode",
                    Value = "Active",
                    Description = "Mode master host"
                }
            }
        };

        using var zipStream = new MemoryStream();
        using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            var manifestEntry = archive.CreateEntry("manifest.json");
            using (var writer = new StreamWriter(manifestEntry.Open()))
            {
                await writer.WriteAsync(JsonSerializer.Serialize(new SyncManifest { EntityCount = 5 }));
            }

            var dataEntry = archive.CreateEntry("sync_data.json");
            using (var writer = new StreamWriter(dataEntry.Open()))
            {
                await writer.WriteAsync(JsonSerializer.Serialize(syncData));
            }
        }
        zipStream.Position = 0;

        // Act
        var result = await _syncService.ImportPackageZipAsync(zipStream, "admin");

        // Assert
        Assert.True(result.Success);

        var mergedSession = await _context.Sessions.FirstOrDefaultAsync(s => s.Id == 902);
        Assert.NotNull(mergedSession);
        Assert.Equal("usr-dest-1", mergedSession.UserId); // Resolved to local user id
        Assert.Equal(3600, mergedSession.Duration);

        var mergedAttendance = await _context.Attendances.FirstOrDefaultAsync(a => a.Id == 952);
        Assert.NotNull(mergedAttendance);
        Assert.Equal("usr-dest-1", mergedAttendance.UserId);
        Assert.Equal(8.5, mergedAttendance.TotalHours);

        var mergedBadge = await _context.MasterBadges.FirstOrDefaultAsync(b => b.Code == "EARLY_BIRD");
        Assert.NotNull(mergedBadge);
        Assert.Equal("Rajin Subuh", mergedBadge.Name);

        var mergedTemplate = await _context.EmailTemplates.FirstOrDefaultAsync(e => e.EventCode == "REMOTE_HOST_SYNC");
        Assert.NotNull(mergedTemplate);

        var mergedSetting = await _context.SystemSettings.FirstOrDefaultAsync(s => s.Key == "Sync_HostMasterMode");
        Assert.NotNull(mergedSetting);
        Assert.Equal("Active", mergedSetting.Value);
    }

    [Fact]
    public void GenerateSqlScript_ShouldIncludeMasterBadgesEmailTemplatesAndSessions()
    {
        // Arrange
        var data = new SyncDatabaseData
        {
            Sessions = new List<SessionSyncDto>
            {
                new SessionSyncDto { Id = 1, TaskId = 10, UserId = "u1", Duration = 1800, Notes = "Test Session" }
            },
            Attendances = new List<AttendanceSyncDto>
            {
                new AttendanceSyncDto { Id = 1, UserId = "u1", Date = new DateOnly(2026, 10, 22), TotalHours = 8.0 }
            },
            MasterBadges = new List<MasterBadgeSyncDto>
            {
                new MasterBadgeSyncDto { Id = 1, Code = "NIGHT_OWL", Name = "Burung Hantu", Points = 150 }
            },
            EmailTemplates = new List<EmailTemplateSyncDto>
            {
                new EmailTemplateSyncDto { Id = 1, EventCode = "ALERT_1", EventName = "Alert", Subject = "Subj", BodyHtml = "<b>Body</b>" }
            },
            SystemSettings = new List<SystemSettingSyncDto>
            {
                new SystemSettingSyncDto { Key = "Sys_K", Value = "Sys_V" }
            }
        };

        // Act
        var sql = _syncService.GenerateSqlScript(data);

        // Assert
        Assert.Contains("master_badges", sql);
        Assert.Contains("NIGHT_OWL", sql);
        Assert.Contains("email_templates", sql);
        Assert.Contains("system_settings", sql);
        Assert.Contains("sessions", sql);
        Assert.Contains("attendances", sql);
    }

    [Fact]
    public async Task DbInitializer_ShouldSeed15NewCreativeBadges()
    {
        // Act
        await DbInitializer.SeedAsync(_context);

        // Assert: All 15 creative badges must exist
        var newBadgeCodes = new[]
        {
            "NIGHT_OWL", "EARLY_BIRD", "TIME_LORD", "SPRINT_CHAMPION", "BUG_HUNTER",
            "CLEAN_SWEEPER", "DOCUMENTATION_GURU", "MARATHONER", "PERFECT_ATTENDANCE",
            "TASK_CRUSHER", "TEAM_CATALYST", "CONSISTENCY_KING", "MILESTONE_MASTER",
            "ZEN_WORKER", "LIFELONG_LEARNER"
        };

        var allBadges = await _context.MasterBadges.ToListAsync();
        Assert.True(allBadges.Count >= 57);

        foreach (var code in newBadgeCodes)
        {
            Assert.Contains(allBadges, b => b.Code == code);
        }
    }

    [Fact]
    public async Task ProcessReceivedPayloadAsync_WhenNotesAreEmpty_ShouldMigrateAndPopulateFromOldSystem()
    {
        // Arrange
        // 1. Task lokal dengan deskripsi kosong
        _context.Tasks.Add(new WorkTask
        {
            Id = 5501,
            Title = "Implementasi Integrasi Pembayaran",
            Description = ""
        });

        // 2. Catatan lokal dengan ID 7701 tetapi konten masih kosong (<p></p>)
        _context.Notes.Add(new WorkNote
        {
            Id = 7701,
            Title = "Catatan Integrasi Pembayaran",
            ContentHtml = "<p></p>",
            TaskId = 5501
        });

        // 3. Sesi & Presensi lokal dengan Notes kosong
        _context.Sessions.Add(new WorkSession
        {
            Id = 8801,
            TaskId = 5501,
            UserId = "user-1",
            StartTime = DateTimeOffset.UtcNow.AddHours(-1),
            Duration = 3600,
            Notes = ""
        });
        _context.Attendances.Add(new Attendance
        {
            Id = 9901,
            UserId = "user-1",
            Date = DateOnly.FromDateTime(DateTime.UtcNow),
            Notes = null
        });
        await _context.SaveChangesAsync();

        // Payload dari sistem lama (berisi data catatan yang lengkap)
        var payload = new SyncPayload
        {
            Manifest = new SyncManifest
            {
                SourceInstance = "SistemLama-Host",
                EntityCount = 4
            },
            Data = new SyncDatabaseData
            {
                Tasks = new List<TaskSyncDto>
                {
                    new()
                    {
                        Id = 5501,
                        Title = "Implementasi Integrasi Pembayaran",
                        Description = "Deskripsi teknis lengkap diekspor dari sistem lama."
                    }
                },
                Notes = new List<WorkNoteSyncDto>
                {
                    // Note 7701: Memperbarui note lokal yang kontennya masih kosong
                    new()
                    {
                        Id = 7701,
                        Title = "Catatan Integrasi Pembayaran",
                        ContentHtml = "<p>Data rahasia payment gateway berhasil dipindahkan dari sistem lama.</p>",
                        Category = "Technical",
                        Color = "#ef4444",
                        TaskId = 5501
                    },
                    // Note 7702: Catatan baru dari sistem lama yang sebelumnya belum ada di lokal
                    new()
                    {
                        Id = 7702,
                        Title = "Arsitektur Settlement ESPay",
                        ContentHtml = "<p>Detail arsitektur settlement H+1 dari sistem lama.</p>",
                        Category = "Meeting",
                        Color = "#6366F1",
                        TaskId = 5501
                    }
                },
                Sessions = new List<SessionSyncDto>
                {
                    new()
                    {
                        Id = 8801,
                        TaskId = 5501,
                        UserId = "user-1",
                        StartTime = DateTimeOffset.UtcNow.AddHours(-1),
                        Duration = 3600,
                        Notes = "Catatan sesi lembur ditransfer dari sistem lama"
                    }
                },
                Attendances = new List<AttendanceSyncDto>
                {
                    new()
                    {
                        Id = 9901,
                        UserId = "user-1",
                        Date = DateOnly.FromDateTime(DateTime.UtcNow),
                        Notes = "Catatan presensi WFO dari sistem lama"
                    }
                }
            }
        };

        // Act
        var result = await _syncService.ProcessReceivedPayloadAsync(payload, "admin-tester");

        // Assert
        Assert.True(result.Success);

        // 1. Catatan 7701 yang tadinya kosong harus ter-update dari sistem lama
        var updatedNote = await _context.Notes.FindAsync(7701);
        Assert.NotNull(updatedNote);
        Assert.Contains("Data rahasia payment gateway berhasil dipindahkan dari sistem lama", updatedNote.ContentHtml);
        Assert.Equal("Technical", updatedNote.Category);

        // 2. Catatan 7702 baru dari sistem lama harus ter-create di lokal dan terhubung ke task 5501
        var newNote = await _context.Notes.FindAsync(7702);
        Assert.NotNull(newNote);
        Assert.Contains("Detail arsitektur settlement H+1 dari sistem lama", newNote.ContentHtml);
        Assert.Equal(5501, newNote.TaskId);

        // 3. Deskripsi task lokal yang tadinya kosong harus terisi
        var updatedTask = await _context.Tasks.FindAsync(5501);
        Assert.NotNull(updatedTask);
        Assert.Equal("Deskripsi teknis lengkap diekspor dari sistem lama.", updatedTask.Description);

        // 4. Session & Attendance notes yang tadinya kosong harus terisi
        var updatedSession = await _context.Sessions.FindAsync(8801);
        Assert.NotNull(updatedSession);
        Assert.Equal("Catatan sesi lembur ditransfer dari sistem lama", updatedSession.Notes);

        var updatedAttendance = await _context.Attendances.FindAsync(9901);
        Assert.NotNull(updatedAttendance);
        Assert.Equal("Catatan presensi WFO dari sistem lama", updatedAttendance.Notes);
    }

    [Fact]
    public async Task ImportSqlScriptAsync_SampleSourceDb_ShouldImportNotesAndAttachmentsSuccessfully()
    {
        var dir = AppContext.BaseDirectory;
        string? sampleSqlPath = null;
        for (int i = 0; i < 8 && dir != null; i++)
        {
            var candidate = Path.Combine(dir, "Sample Source DB", "TrackerKerja_Sync_20261023_234611.sql");
            if (File.Exists(candidate))
            {
                sampleSqlPath = candidate;
                break;
            }
            dir = Directory.GetParent(dir)?.FullName;
        }

        Assert.True(sampleSqlPath != null && File.Exists(sampleSqlPath), "Sample SQL file must exist");

        var sqlContent = await File.ReadAllTextAsync(sampleSqlPath!);
        var result = await _syncService.ImportSqlScriptAsync(sqlContent, "admin-sample-test");

        Assert.True(result.Success, result.Message);
        Assert.True(result.RecordsProcessed > 0);

        var notes = await _context.Notes.IgnoreQueryFilters().ToListAsync();
        Assert.NotEmpty(notes);
        Assert.True(notes.Count >= 40, $"Expected >= 40 notes, but got {notes.Count}");

        var attachments = await _context.NoteAttachments.IgnoreQueryFilters().ToListAsync();
        Assert.NotEmpty(attachments);
        Assert.True(attachments.Count >= 50, $"Expected >= 50 attachments, but got {attachments.Count}");

        // Verify specific sample note
        var sampleNote = notes.FirstOrDefault(n => n.Id == 9);
        Assert.NotNull(sampleNote);
        Assert.Equal("Sharing knowledge alur proses TCES - TICS", sampleNote.Title);
        Assert.Contains("Sharing knowledge alur proses TCES - TICS", sampleNote.ContentHtml);

        // Verify attachment connected to note 9
        var sampleAtt = attachments.FirstOrDefault(a => a.NoteId == 9);
        Assert.NotNull(sampleAtt);
        Assert.Contains(".pdf", sampleAtt.FileName);
    }

    [Fact]
    public async Task ExportPackageZipAsync_WithNoteAttachments_ShouldPreserveSanitizedFileNameAndIncludePhysicalFile()
    {
        // Arrange: Buat catatan SOP dan lampiran berkas fisik dengan timestamp
        var note = new WorkNote
        {
            Id = 8801,
            Title = "SOP Deployment Server Induk",
            ContentHtml = "<p>Dokumentasi deployment dan panduan teknis SOP</p>",
            Category = "SOP",
            CreatedAt = DateTimeOffset.UtcNow
        };
        _context.Notes.Add(note);

        var sanitizedFileName = "20261105_120000_sop_deployment.pdf";
        var noteUploadDir = Path.Combine(_tempUploadDir, "notes", note.Id.ToString());
        Directory.CreateDirectory(noteUploadDir);
        var physicalPath = Path.Combine(noteUploadDir, sanitizedFileName);
        await File.WriteAllTextAsync(physicalPath, "KONTEN_FISIK_SOP_DEPLOYMENT");

        var attachment = new NoteAttachment
        {
            Id = 8802,
            NoteId = note.Id,
            FileName = "sop_deployment.pdf",
            FilePath = $"/uploads/notes/{note.Id}/{sanitizedFileName}",
            FileSize = 100,
            ContentType = "application/pdf",
            FileExtension = ".pdf",
            UploadedAt = DateTimeOffset.UtcNow
        };
        _context.NoteAttachments.Add(attachment);
        await _context.SaveChangesAsync();

        // Act: Ekspor paket sinkronisasi termasuk berkas fisik
        var zipBytes = await _syncService.ExportPackageZipAsync(includeFiles: true);

        // Assert
        Assert.NotNull(zipBytes);
        using var ms = new MemoryStream(zipBytes);
        using var archive = new ZipArchive(ms, ZipArchiveMode.Read);

        // Berkas fisik SOP harus masuk ke dalam zip dengan path uploads/notes/8801/20261105_120000_sop_deployment.pdf
        var expectedEntryName = $"uploads/notes/{note.Id}/{sanitizedFileName}";
        var entry = archive.GetEntry(expectedEntryName);
        Assert.NotNull(entry);

        using var entryReader = new StreamReader(entry.Open());
        var content = await entryReader.ReadToEndAsync();
        Assert.Equal("KONTEN_FISIK_SOP_DEPLOYMENT", content);

        // Pastikan sync_data.json juga merekam path berkas yang tepat
        var dataEntry = archive.GetEntry("sync_data.json");
        Assert.NotNull(dataEntry);
        using var jsonReader = new StreamReader(dataEntry.Open());
        var jsonData = await jsonReader.ReadToEndAsync();
        Assert.Contains(sanitizedFileName, jsonData);
        Assert.Contains("SOP Deployment Server Induk", jsonData);
    }

    [Fact]
    public async Task ImportPackageZipAsync_WhenNoteIdShifts_ShouldRelocateAttachmentFileAndBindCorrectly()
    {
        // Arrange: Di sistem lokal sudah ada catatan dengan ID 9901
        _context.Notes.Add(new WorkNote
        {
            Id = 9901,
            Title = "Catatan Lokal Eksisting",
            ContentHtml = "<p>Konten lokal</p>",
            Category = "General"
        });
        await _context.SaveChangesAsync();

        // Buat zip paket sinkronisasi dengan catatan ID 9901 (yang akan konflik dan dialihkan ke ID baru)
        var sanitizedFileName = "20261105_150000_petunjuk_teknis.pdf";
        using var zipMs = new MemoryStream();
        using (var archive = new ZipArchive(zipMs, ZipArchiveMode.Create, leaveOpen: true))
        {
            var syncData = new SyncDatabaseData
            {
                Notes = new List<WorkNoteSyncDto>
                {
                    new()
                    {
                        Id = 9901,
                        Title = "SOP Pemeliharaan Jaringan Cabang",
                        ContentHtml = "<p>Prosedur teknis jaringan</p>",
                        Category = "SOP"
                    }
                },
                NoteAttachments = new List<NoteAttachmentSyncDto>
                {
                    new()
                    {
                        Id = 9902,
                        NoteId = 9901,
                        FileName = "petunjuk_teknis.pdf",
                        FilePath = $"/uploads/notes/9901/{sanitizedFileName}",
                        FileSize = 256,
                        ContentType = "application/pdf",
                        FileExtension = ".pdf"
                    }
                }
            };

            var dataEntry = archive.CreateEntry("sync_data.json");
            using (var writer = new StreamWriter(dataEntry.Open()))
            {
                await writer.WriteAsync(JsonSerializer.Serialize(syncData));
            }

            var fileEntry = archive.CreateEntry($"uploads/notes/9901/{sanitizedFileName}");
            using (var writer = new StreamWriter(fileEntry.Open()))
            {
                await writer.WriteAsync("KONTEN_FISIK_PETUNJUK_TEKNIS_SOP");
            }
        }
        zipMs.Position = 0;

        // Act: Impor paket zip
        var result = await _syncService.ImportPackageZipAsync(zipMs, "admin-sync");

        // Assert
        Assert.True(result.Success);

        // Catatan SOP harus tersimpan
        var importedNote = await _context.Notes.FirstOrDefaultAsync(n => n.Title == "SOP Pemeliharaan Jaringan Cabang");
        Assert.NotNull(importedNote);

        // Lampiran berkas harus terikat ke catatan yang dialihkan
        var importedAtt = await _context.NoteAttachments.FirstOrDefaultAsync(a => a.FileName == "petunjuk_teknis.pdf");
        Assert.NotNull(importedAtt);
        Assert.Equal(importedNote.Id, importedAtt.NoteId);

        // Berkas fisik harus ada di folder _tempUploadDir/notes/{importedNote.Id}/{sanitizedFileName}
        var targetFile = Path.Combine(_tempUploadDir, "notes", importedNote.Id.ToString(), sanitizedFileName);
        Assert.True(File.Exists(targetFile), $"File tidak ditemukan di {targetFile}");
        Assert.Equal("KONTEN_FISIK_PETUNJUK_TEKNIS_SOP", await File.ReadAllTextAsync(targetFile));
    }

    [Fact]
    public async Task ImportPackageZipAsync_WithLeadingSlashInZipEntries_ShouldExtractWithoutZipSlip()
    {
        // Arrange
        var noteTitle = "SOP Konfigurasi Router Induk";
        var fileName = "config_router.txt";
        var syncData = new SyncDatabaseData
        {
            Notes = new List<WorkNoteSyncDto>
            {
                new()
                {
                    Id = 5510,
                    Title = noteTitle,
                    ContentHtml = "<p>Langkah setup router mikrotik induk</p>",
                    Category = "SOP",
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                }
            },
            NoteAttachments = new List<NoteAttachmentSyncDto>
            {
                new()
                {
                    Id = 6610,
                    NoteId = 5510,
                    FileName = fileName,
                    FilePath = $"/uploads/notes/5510/{fileName}",
                    FileSize = 100,
                    ContentType = "text/plain",
                    UploadedAt = DateTimeOffset.UtcNow
                }
            }
        };

        using var zipMs = new MemoryStream();
        using (var archive = new ZipArchive(zipMs, ZipArchiveMode.Create, leaveOpen: true))
        {
            var manifestEntry = archive.CreateEntry("manifest.json");
            using (var writer = new StreamWriter(manifestEntry.Open()))
            {
                await writer.WriteAsync(JsonSerializer.Serialize(new SyncManifest
                {
                    SourceInstance = "Induk",
                    EntityCount = 2,
                    ExportedAt = DateTimeOffset.UtcNow
                }));
            }

            var dataEntry = archive.CreateEntry("sync_data.json");
            using (var writer = new StreamWriter(dataEntry.Open()))
            {
                await writer.WriteAsync(JsonSerializer.Serialize(syncData));
            }

            // Entri ZIP dengan leading slash (format UNIX / Docker)
            var fileEntry = archive.CreateEntry($"/uploads/notes/5510/{fileName}");
            using (var writer = new StreamWriter(fileEntry.Open()))
            {
                await writer.WriteAsync("CONFIG_ROUTER_DATA_OK");
            }
        }
        zipMs.Position = 0;

        // Act
        var result = await _syncService.ImportPackageZipAsync(zipMs, "tester");

        // Assert
        Assert.True(result.Success, result.Message);

        var note = await _context.Notes.FirstOrDefaultAsync(n => n.Title == noteTitle);
        Assert.NotNull(note);

        var targetFile = Path.Combine(_tempUploadDir, "notes", note.Id.ToString(), fileName);
        Assert.True(File.Exists(targetFile), $"File tidak ditemukan di {targetFile}");
        Assert.Equal("CONFIG_ROUTER_DATA_OK", await File.ReadAllTextAsync(targetFile));
    }

    [Fact]
    public async Task ProcessReceivedPayloadAsync_ShouldSyncDocumentsAndPreservePhysicalFiles()
    {
        // Arrange
        var company = new Company { Name = "PT Nusantara Sync", Code = "NUS" };
        _context.Companies.Add(company);
        await _context.SaveChangesAsync();

        var docTitle = "SOP Standar Operasional Pengujian";
        var diskFileName = "sop_pengujian.pdf";
        var docContent = "KONTEN_DOKUMEN_SOP_DMS";

        using var zipMs = new MemoryStream();
        using (var zip = new ZipArchive(zipMs, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = zip.CreateEntry($"uploads/documents/{company.Id}/{diskFileName}");
            using var writer = new StreamWriter(entry.Open());
            await writer.WriteAsync(docContent);
        }

        var payload = new SyncPayload
        {
            Manifest = new SyncManifest
            {
                SourceInstance = "Parent-Server",
                EntityCount = 1,
                IncludesFiles = true
            },
            Data = new SyncDatabaseData
            {
                Documents = new List<CompanyDocumentSyncDto>
                {
                    new()
                    {
                        Id = 8801,
                        Title = docTitle,
                        Description = "Dokumen SOP pengujian aplikasi",
                        FileName = diskFileName,
                        FileStoragePath = $"/uploads/documents/{company.Id}/{diskFileName}",
                        FileSize = docContent.Length,
                        ContentType = "application/pdf",
                        Category = "SOP",
                        CompanyId = company.Id,
                        CreatedAt = DateTimeOffset.UtcNow,
                        UpdatedAt = DateTimeOffset.UtcNow
                    }
                }
            },
            FilesZipBase64 = Convert.ToBase64String(zipMs.ToArray())
        };

        // Act
        var result = await _syncService.ProcessReceivedPayloadAsync(payload, "admin-tester");

        // Assert
        Assert.True(result.Success, result.Message);

        var syncedDoc = await _context.Documents.FirstOrDefaultAsync(d => d.Title == docTitle);
        Assert.NotNull(syncedDoc);
        Assert.Equal("SOP", syncedDoc.Category);
        Assert.Equal(company.Id, syncedDoc.CompanyId);

        var physicalFile = Path.Combine(_tempUploadDir, "documents", company.Id.ToString(), diskFileName);
        Assert.True(File.Exists(physicalFile), $"Physical file must exist at {physicalFile}");
        Assert.Equal(docContent, await File.ReadAllTextAsync(physicalFile));
    }

    [Fact]
    public async Task ExportPackageZipAsync_RoundTripImport_ShouldRestoreDocumentsAndTasksWithHierarchy()
    {
        // Arrange
        var company = new Company { Id = 3301, Name = "PT Sinergi Offline", Code = "SNG" };
        _context.Companies.Add(company);

        var docFileName = "sop_arsitektur_modern.pdf";
        var docDir = Path.Combine(_tempUploadDir, "documents", company.Id.ToString());
        Directory.CreateDirectory(docDir);
        var docFilePath = Path.Combine(docDir, docFileName);
        await File.WriteAllTextAsync(docFilePath, "KONTEN_DOKUMEN_SOP_MODERN_ZIP");

        var doc = new CompanyDocument
        {
            Id = 4401,
            Title = "SOP Arsitektur Sistem Modern",
            Description = "Dokumentasi & SOP Teknis",
            FileName = docFileName,
            FileStoragePath = $"/uploads/documents/{company.Id}/{docFileName}",
            FileSize = 100,
            ContentType = "application/pdf",
            Category = "SOP Teknis",
            CompanyId = company.Id
        };
        _context.Documents.Add(doc);

        var parentTask = new WorkTask
        {
            Id = 5501,
            Title = "Task Utama",
            CompanyId = company.Id
        };
        var childTask = new WorkTask
        {
            Id = 5502,
            Title = "Subtask Teknis",
            ParentTaskId = 5501,
            CompanyId = company.Id
        };
        _context.Tasks.AddRange(parentTask, childTask);
        await _context.SaveChangesAsync();

        // Act 1: Export Package Zip
        var zipBytes = await _syncService.ExportPackageZipAsync(includeFiles: true);
        Assert.NotNull(zipBytes);
        Assert.True(zipBytes.Length > 0);

        // Act 2: Import on fresh instance / database
        var newDbName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: newDbName)
            .Options;
        var tenantService = new FakeTenantService(company.Id, "SNG", "test-user-id", true);
        using var destContext = new AppDbContext(options, tenantService);
        var destUploadDir = Path.Combine(Path.GetTempPath(), "TrackerKerjaDest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(destUploadDir);

        try
        {
            var destSyncService = new SyncService(destContext, destUploadDir, httpClientFactory: null);
            using var importMs = new MemoryStream(zipBytes);
            var result = await destSyncService.ImportPackageZipAsync(importMs, "admin-importer");

            // Assert
            Assert.True(result.Success, result.Message);
            Assert.True(result.RecordsProcessed > 0);

            // Verifikasi Documents masuk ke database tujuan
            var importedDoc = await destContext.Documents.FirstOrDefaultAsync(d => d.Title == "SOP Arsitektur Sistem Modern");
            Assert.NotNull(importedDoc);
            Assert.Equal("SOP Teknis", importedDoc.Category);

            // Verifikasi Berkas Fisik Dokumentasi terekstrak
            var extractedDocFile = Path.Combine(destUploadDir, "documents", company.Id.ToString(), docFileName);
            Assert.True(File.Exists(extractedDocFile), $"Berkas fisik dokumen harus ada di {extractedDocFile}");
            Assert.Equal("KONTEN_DOKUMEN_SOP_MODERN_ZIP", await File.ReadAllTextAsync(extractedDocFile));

            // Verifikasi Relasi Hierarki Tasks terpelihara
            var importedChild = await destContext.Tasks.FirstOrDefaultAsync(t => t.Title == "Subtask Teknis");
            Assert.NotNull(importedChild);
            Assert.NotNull(importedChild.ParentTaskId);
        }
        finally
        {
            if (Directory.Exists(destUploadDir))
            {
                try { Directory.Delete(destUploadDir, recursive: true); } catch { }
            }
        }
    }

    [Fact]
    public async Task ExportSqlDumpAsync_RoundTripImport_ShouldRestoreDocumentsAndParseSuccessfully()
    {
        // Arrange
        var company = new Company { Id = 3302, Name = "PT Solusi SQL", Code = "SQL" };
        _context.Companies.Add(company);

        var doc = new CompanyDocument
        {
            Id = 4402,
            Title = "Petunjuk Teknis Deployment SQL",
            Description = "SOP dan Panduan Migrasi",
            FileName = "panduan_migrasi.pdf",
            FileStoragePath = $"/uploads/documents/{company.Id}/panduan_migrasi.pdf",
            FileSize = 500,
            ContentType = "application/pdf",
            Category = "SOP",
            CompanyId = company.Id
        };
        _context.Documents.Add(doc);
        await _context.SaveChangesAsync();

        // Act 1: Export SQL Dump
        var sqlContent = await _syncService.ExportSqlDumpAsync();
        Assert.NotNull(sqlContent);
        Assert.Contains("documents", sqlContent);
        Assert.Contains("Petunjuk Teknis Deployment SQL", sqlContent);

        // Act 2: Import SQL Script on a fresh context
        var newDbName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: newDbName)
            .Options;
        var tenantService = new FakeTenantService(company.Id, "SQL", "test-user-id", true);
        using var destContext = new AppDbContext(options, tenantService);
        var destUploadDir = Path.Combine(Path.GetTempPath(), "TrackerKerjaDestSql_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(destUploadDir);

        try
        {
            var destSyncService = new SyncService(destContext, destUploadDir, httpClientFactory: null);
            var result = await destSyncService.ImportSqlScriptAsync(sqlContent, "admin-importer");

            // Assert
            Assert.True(result.Success, result.Message);
            Assert.True(result.RecordsProcessed > 0);

            var importedDoc = await destContext.Documents.FirstOrDefaultAsync(d => d.Title == "Petunjuk Teknis Deployment SQL");
            Assert.NotNull(importedDoc);
            Assert.Equal("SOP", importedDoc.Category);
        }
        finally
        {
            if (Directory.Exists(destUploadDir))
            {
                try { Directory.Delete(destUploadDir, recursive: true); } catch { }
            }
        }
    }

    [Fact]
    public async Task ImportPackageZipAsync_WithSqlOnlyInsideZip_ShouldImportSuccessfully()
    {
        // Arrange: ZIP yang hanya berisi berkas .sql (tanpa sync_data.json)
        var sqlScript = @"
            INSERT OR REPLACE INTO companies (id, name, code) VALUES (991, 'Perusahaan SQL Zip', 'PSZ');
            INSERT OR REPLACE INTO documents (id, title, file_name, file_storage_path, file_size, content_type, category, company_id)
            VALUES (9901, 'SOP Keamanan Siber SQL', 'sop_cyber.pdf', '/uploads/documents/991/sop_cyber.pdf', 1234, 'application/pdf', 'SOP Teknis', 991);
        ";

        using var zipMs = new MemoryStream();
        using (var archive = new ZipArchive(zipMs, ZipArchiveMode.Create, leaveOpen: true))
        {
            var sqlEntry = archive.CreateEntry("trackerkerja_backup_dump.sql");
            using var writer = new StreamWriter(sqlEntry.Open(), Encoding.UTF8);
            await writer.WriteAsync(sqlScript);
        }
        zipMs.Position = 0;

        // Act
        var result = await _syncService.ImportPackageZipAsync(zipMs, "admin-sql-zip");

        // Assert
        Assert.True(result.Success, result.Message);
        Assert.True(result.RecordsProcessed > 0);

        var doc = await _context.Documents.FirstOrDefaultAsync(d => d.Title == "SOP Keamanan Siber SQL");
        Assert.NotNull(doc);
        Assert.Equal("SOP Teknis", doc.Category);
    }

    [Fact]
    public void SqlDumpImportParser_ShouldRecognizeAndMapDocumentsTable()
    {
        // Arrange
        var sql = @"
            INSERT INTO documents (id, title, file_name, file_storage_path, file_size, content_type, category, company_id)
            VALUES (101, 'SOP Pengoperasian Mesin', 'mesin.pdf', '/uploads/documents/1/mesin.pdf', 2048, 'application/pdf', 'Operasional', 1);

            INSERT INTO company_documents (id, title, file_name, file_storage_path, file_size, content_type, category, company_id)
            VALUES (102, 'SOP Tanggap Darurat', 'darurat.pdf', '/uploads/documents/1/darurat.pdf', 1024, 'application/pdf', 'K3', 1);
        ";

        // Act
        var parsed = SqlDumpImportParser.Parse(sql);

        // Assert
        Assert.NotNull(parsed);
        Assert.Equal(2, parsed.RecognizedRows);
        Assert.Equal(2, parsed.Data.Documents.Count);

        var d1 = parsed.Data.Documents.FirstOrDefault(x => x.Id == 101);
        Assert.NotNull(d1);
        Assert.Equal("SOP Pengoperasian Mesin", d1.Title);
        Assert.Equal("Operasional", d1.Category);

        var d2 = parsed.Data.Documents.FirstOrDefault(x => x.Id == 102);
        Assert.NotNull(d2);
        Assert.Equal("SOP Tanggap Darurat", d2.Title);
        Assert.Equal("K3", d2.Category);
    }

    [Fact]
    public async Task ProcessReceivedPayloadAsync_ShouldSynchronizeAll12Modules()
    {
        // Arrange: Siapkan payload lengkap yang mencakup 12 modul
        var now = DateTimeOffset.UtcNow;
        var payload = new SyncPayload
        {
            Manifest = new SyncManifest
            {
                SourceInstance = "IndukServer",
                ExportedAt = now
            },
            Data = new SyncDatabaseData()
        };

        // 10. Konfigurasi (Perusahaan dengan limit ukuran & feature flags)
        payload.Data.Companies.Add(new CompanySyncDto
        {
            Id = 501,
            Name = "PT Induk Perkasa",
            Code = "PIP",
            EnableDms = true,
            EnableTicketing = true,
            EnableInvoicing = true,
            MaxStorageSizeBytes = 10L * 1024 * 1024 * 1024,
            MaxUploadFileSizeBytes = 50L * 1024 * 1024
        });

        // 3 & 11. Users / Anggota tim & Profil (termasuk foto profil, cover, jabatan, dsb)
        payload.Data.Roles.Add(new RoleSyncDto { Id = "role-lead", Name = "TeamLeader", NormalizedName = "TEAMLEADER" });
        payload.Data.Users.Add(new UserSyncDto
        {
            Id = "usr-sync-10",
            UserName = "budi_santoso",
            Email = "budi@induk.com",
            FullName = "Budi Santoso",
            JobTitle = "Principal Engineer",
            AvatarColor = "#4A90E2",
            PhoneNumber = "08123456789",
            ProfilePictureUrl = "/uploads/profiles/budi.png",
            CoverPictureUrl = "/uploads/covers/budi_cover.png",
            CompanyId = 501,
            IsApproved = true,
            IsActive = true
        });
        payload.Data.UserRoles.Add(new UserRoleSyncDto { UserId = "usr-sync-10", RoleId = "role-lead" });

        // 1. Proyek (Klien & Proyek)
        payload.Data.Clients.Add(new ClientSyncDto
        {
            Id = 601,
            Name = "Klien Utama Nasional",
            Code = "KUN",
            CompanyId = 501,
            IsActive = true
        });
        payload.Data.Projects.Add(new ProjectSyncDto
        {
            Id = 701,
            Name = "Platform ERP v2",
            CompanyId = 501,
            ClientName = "Klien Utama Nasional",
            Status = ProjectStatus.Active
        });

        // 2. Tugas (WorkTask dengan hierarki, pembuat, kendala, solusi, milestone)
        payload.Data.Tasks.Add(new TaskSyncDto
        {
            Id = 801,
            Title = "Implementasi Modul Sinkronisasi",
            ProjectId = 701,
            CompanyId = 501,
            AssignedToUserId = "usr-sync-10",
            CreatedByUserId = "usr-sync-10",
            Milestone = "Sprint 1",
            Obstacle = "Koneksi intermiten antar server",
            Solution = "Gunakan strategi token retry dan delta sync",
            Status = Domain.Enums.TaskStatus.InProgress,
            Priority = TaskPriority.High
        });

        // 4. Tiket / Issue
        payload.Data.IssueTickets.Add(new IssueTicketSyncDto
        {
            Id = 901,
            TicketCode = "TCK-901",
            Title = "Bug Sinkronisasi Parent-Child",
            Description = "Payload tidak terkirim",
            Status = IssueStatus.InProgress,
            Priority = IssuePriority.High,
            CompanyId = 501,
            ProjectId = 701,
            ReportedByUserId = "usr-sync-10"
        });
        payload.Data.IssueTicketComments.Add(new IssueTicketCommentSyncDto
        {
            Id = 951,
            TicketId = 901,
            UserId = "usr-sync-10",
            Message = "Investigasi sedang berlangsung pada payload controller"
        });

        // 5. Timesheet (Periode, Konfigurasi, Libur, WorkSession)
        payload.Data.TimesheetPeriods.Add(new TimesheetPeriodSyncDto
        {
            Id = 1001,
            CompanyId = 501,
            PeriodCode = "2026-11",
            Name = "November 2026",
            StartDate = new DateOnly(2026, 11, 1),
            EndDate = new DateOnly(2026, 11, 30),
            WorkingDaysCount = 21
        });
        payload.Data.CompanyTimesheetConfigs.Add(new CompanyTimesheetConfigSyncDto
        {
            Id = 1011,
            CompanyId = 501,
            HeaderTitle = "Timesheet Kehadiran",
            IncludeWeekends = false
        });
        payload.Data.Holidays.Add(new HolidaySyncDto
        {
            Id = 1021,
            Date = new DateOnly(2026, 11, 10),
            Name = "Hari Pahlawan",
            IsNational = true,
            CompanyId = 501
        });
        payload.Data.Sessions.Add(new SessionSyncDto
        {
            Id = 1031,
            TaskId = 801,
            UserId = "usr-sync-10",
            StartTime = now.AddHours(-4),
            EndTime = now.AddHours(-1),
            Duration = 10800
        });

        // 6. Catatan / Notes
        payload.Data.Notes.Add(new WorkNoteSyncDto
        {
            Id = 1101,
            Title = "Arsitektur Multi-Server",
            ContentHtml = "Strategi sinkronisasi child-induk",
            AuthorUserId = "usr-sync-10",
            CompanyId = 501,
            TaskId = 801
        });

        // 7 & 8. Invoice & Invoice Item (termasuk Master Item)
        payload.Data.MasterInvoiceItems.Add(new MasterInvoiceItemSyncDto
        {
            Id = 1201,
            CompanyId = 501,
            Code = "IT-DEV",
            Name = "Software Development Service",
            UnitPrice = 2500000m,
            Unit = "Mandays",
            IsActive = true
        });
        payload.Data.Invoices.Add(new InvoiceSyncDto
        {
            Id = 1211,
            InvoiceNumber = "INV-2026-001",
            CompanyId = 501,
            ProjectId = 701,
            ClientId = 601,
            ClientName = "Klien Utama Nasional",
            TotalAmount = 25000000m,
            Status = InvoiceStatus.Sent
        });
        payload.Data.InvoiceItems.Add(new InvoiceItemSyncDto
        {
            Id = 1221,
            InvoiceId = 1211,
            Description = "Pengembangan Modul Sinkronisasi",
            Quantity = 10,
            UnitPrice = 2500000m,
            Amount = 25000000m
        });

        // 9. Repositori (Dokumen Perusahaan)
        payload.Data.Documents.Add(new CompanyDocumentSyncDto
        {
            Id = 1301,
            Title = "Manual Teknis Sinkronisasi",
            FileName = "manual-sync.pdf",
            FileStoragePath = "/uploads/documents/manual-sync.pdf",
            Category = "Manual",
            CompanyId = 501,
            UploadedByUserId = "usr-sync-10"
        });

        // 12. Gamifikasi (Badge, DailyCheckIn, RewardItem, RewardClaim)
        payload.Data.MasterBadges.Add(new MasterBadgeSyncDto
        {
            Id = 1401,
            Code = "SYNC-MASTER",
            Name = "Sync Master",
            Points = 500
        });
        payload.Data.UserBadges.Add(new UserBadgeSyncDto
        {
            Id = 1411,
            UserId = "usr-sync-10",
            BadgeId = 1401,
            AwardedBy = "System"
        });
        payload.Data.DailyCheckIns.Add(new DailyCheckInSyncDto
        {
            Id = 1421,
            UserId = "usr-sync-10",
            CheckInDate = DateOnly.FromDateTime(DateTime.UtcNow),
            CheckInTime = now,
            PointsEarned = 15,
            StreakDay = 7
        });
        payload.Data.RewardItems.Add(new RewardItemSyncDto
        {
            Id = 1431,
            Name = "Voucher Kopi",
            PointCost = 100
        });
        payload.Data.RewardClaims.Add(new RewardClaimSyncDto
        {
            Id = 1441,
            RewardItemId = 1431,
            UserId = "usr-sync-10",
            Status = ClaimStatus.Approved,
            PointValueSnapshot = 100,
            RupiahEquivalent = 50000m,
            UserNotes = "Klaim bulanan"
        });

        // Act
        var result = await _syncService.ProcessReceivedPayloadAsync(payload, "test-agent");

        // Assert
        Assert.NotNull(result);
        Assert.True(result.Success, result.Message);
        Assert.True(result.RecordsProcessed > 0);

        // Verifikasi Modul 10: Konfigurasi Perusahaan
        var comp = await _context.Companies.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Id == 501);
        Assert.NotNull(comp);
        Assert.True(comp.EnableDms);
        Assert.True(comp.EnableTicketing);
        Assert.True(comp.EnableInvoicing);
        Assert.Equal(10L * 1024 * 1024 * 1024, comp.MaxStorageSizeBytes);

        // Verifikasi Modul 3 & 11: User & Profile
        var user = await _context.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == "usr-sync-10");
        Assert.NotNull(user);
        Assert.Equal("Principal Engineer", user.JobTitle);
        Assert.Equal("/uploads/profiles/budi.png", user.ProfilePictureUrl);
        Assert.Equal("/uploads/covers/budi_cover.png", user.CoverPictureUrl);

        // Verifikasi Modul 1: Proyek & Klien
        var client = await _context.Clients.IgnoreQueryFilters().FirstOrDefaultAsync(cl => cl.Id == 601);
        Assert.NotNull(client);
        Assert.Equal("Klien Utama Nasional", client.Name);

        var project = await _context.Projects.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.Id == 701);
        Assert.NotNull(project);
        Assert.Equal("Platform ERP v2", project.Name);

        // Verifikasi Modul 2: Tugas
        var task = await _context.Tasks.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == 801);
        Assert.NotNull(task);
        Assert.Equal("usr-sync-10", task.CreatedByUserId);
        Assert.Equal("Sprint 1", task.Milestone);
        Assert.Equal("Koneksi intermiten antar server", task.Obstacle);

        // Verifikasi Modul 4: Tiket & Komentar
        var ticket = await _context.IssueTickets.IgnoreQueryFilters().FirstOrDefaultAsync(tk => tk.Id == 901);
        Assert.NotNull(ticket);
        Assert.Equal("TCK-901", ticket.TicketCode);
        Assert.Equal(IssuePriority.High, ticket.Priority);

        var comment = await _context.IssueTicketComments.IgnoreQueryFilters().FirstOrDefaultAsync(cm => cm.Id == 951);
        Assert.NotNull(comment);
        Assert.Equal("usr-sync-10", comment.UserId);

        // Verifikasi Modul 5: Timesheet
        var period = await _context.TimesheetPeriods.IgnoreQueryFilters().FirstOrDefaultAsync(tp => tp.Id == 1001);
        Assert.NotNull(period);
        Assert.Equal("2026-11", period.PeriodCode);

        var holiday = await _context.Holidays.IgnoreQueryFilters().FirstOrDefaultAsync(h => h.Id == 1021);
        Assert.NotNull(holiday);
        Assert.Equal("Hari Pahlawan", holiday.Name);

        // Verifikasi Modul 6: Catatan
        var note = await _context.Notes.IgnoreQueryFilters().FirstOrDefaultAsync(n => n.Id == 1101);
        Assert.NotNull(note);
        Assert.Equal("Arsitektur Multi-Server", note.Title);

        // Verifikasi Modul 7 & 8: Invoice & Item
        var invoice = await _context.Invoices.IgnoreQueryFilters().FirstOrDefaultAsync(inv => inv.Id == 1211);
        Assert.NotNull(invoice);
        Assert.Equal("INV-2026-001", invoice.InvoiceNumber);

        var invItem = await _context.InvoiceItems.IgnoreQueryFilters().FirstOrDefaultAsync(ii => ii.Id == 1221);
        Assert.NotNull(invItem);
        Assert.Equal("Pengembangan Modul Sinkronisasi", invItem.Description);

        // Verifikasi Modul 9: Repositori Dokumen
        var doc = await _context.Documents.IgnoreQueryFilters().FirstOrDefaultAsync(d => d.Id == 1301);
        Assert.NotNull(doc);
        Assert.Equal("Manual Teknis Sinkronisasi", doc.Title);

        // Verifikasi Modul 12: Gamifikasi
        var claim = await _context.RewardClaims.IgnoreQueryFilters().FirstOrDefaultAsync(rc => rc.Id == 1441);
        Assert.NotNull(claim);
        Assert.Equal(100, claim.PointValueSnapshot);
        Assert.Equal(50000m, claim.RupiahEquivalent);
    }

    [Fact]
    public void SqlDumpImportParser_ShouldRecognizeAndMapAll12Modules()
    {
        // Arrange
        var sql = @"
            INSERT INTO companies (id, name, code, enable_dms, enable_ticketing, enable_invoicing, max_storage_size_bytes, max_upload_file_size_bytes)
            VALUES (801, 'PT Mitra Solusi', 'PMS', 1, 1, 1, 5368709120, 26214400);

            INSERT INTO clients (id, name, code, company_id, is_active)
            VALUES (802, 'Klien Terpadu', 'KT', 801, 1);

            INSERT INTO projects (id, name, code, company_id, client_id, status)
            VALUES (803, 'Proyek Transformasi Digital', 'PTD', 801, 802, 'Active');

            INSERT INTO tasks (id, title, project_id, company_id, created_by_user_id, milestone, obstacle, solution)
            VALUES (804, 'Integrasi API Server', 803, 801, 'usr-test', 'Fase 1', 'Latency', 'Optimasi indexing');

            INSERT INTO issue_tickets (id, ticket_code, title, status, priority, company_id, project_id)
            VALUES (805, 'TCK-805', 'Koneksi Lambat', 0, 2, 801, 803);

            INSERT INTO issue_ticket_comments (id, ticket_id, user_id, message)
            VALUES (806, 805, 'usr-test', 'Sudah diperbaiki');

            INSERT INTO timesheet_periods (id, company_id, period_code, name, start_date, end_date, working_days_count)
            VALUES (807, 801, '2026-12', 'Desember 2026', '2026-12-01', '2026-12-31', 22);

            INSERT INTO holidays (id, date, name, is_national, company_id)
            VALUES (808, '2026-12-25', 'Hari Natal', 1, 801);

            INSERT INTO master_invoice_items (id, company_id, code, name, unit_price, is_active)
            VALUES (809, 801, 'SVC-CONSULT', 'Konsultasi IT', 1500000, 1);

            INSERT INTO invoices (id, invoice_number, company_id, project_id, client_id, client_name, total_amount, status)
            VALUES (810, 'INV-810', 801, 803, 802, 'Klien Terpadu', 15000000, 1);

            INSERT INTO invoice_items (id, invoice_id, item_name, quantity, unit_price, total_price)
            VALUES (811, 810, 'Konsultasi IT', 10, 1500000, 15000000);
        ";

        // Act
        var parsed = SqlDumpImportParser.Parse(sql);

        // Assert
        Assert.NotNull(parsed);
        Assert.Contains(parsed.Data.Companies, c => c.Id == 801 && c.EnableDms);
        Assert.Contains(parsed.Data.Clients, cl => cl.Id == 802 && cl.Name == "Klien Terpadu");
        Assert.Contains(parsed.Data.Projects, p => p.Id == 803);
        Assert.Contains(parsed.Data.Tasks, t => t.Id == 804 && t.Milestone == "Fase 1" && t.Obstacle == "Latency");
        Assert.Contains(parsed.Data.IssueTickets, tk => tk.Id == 805 && tk.TicketCode == "TCK-805");
        Assert.Contains(parsed.Data.IssueTicketComments, c => c.Id == 806 && c.Message == "Sudah diperbaiki");
        Assert.Contains(parsed.Data.TimesheetPeriods, tp => tp.Id == 807 && tp.PeriodCode == "2026-12");
        Assert.Contains(parsed.Data.Holidays, h => h.Id == 808 && h.Name == "Hari Natal");
        Assert.Contains(parsed.Data.MasterInvoiceItems, m => m.Id == 809 && m.Code == "SVC-CONSULT");
        Assert.Contains(parsed.Data.Invoices, inv => inv.Id == 810 && inv.InvoiceNumber == "INV-810");
        Assert.Contains(parsed.Data.InvoiceItems, ii => ii.Id == 811 && ii.Amount == 15000000m);
    }

    [Fact]
    public async Task ProcessReceivedPayloadAsync_ShouldSyncInvoicesDocumentsAndUserMessages()
    {
        // Arrange
        var company = new Company { Id = 901, Name = "PT Sinergi Abadi", Code = "SNG" };
        var senderUser = new AppUser { Id = "usr-sender-901", UserName = "budi", FullName = "Budi Hartono", CompanyId = 901 };
        var receiverUser = new AppUser { Id = "usr-receiver-901", UserName = "siti", FullName = "Siti Rahma", CompanyId = 901 };
        _context.Companies.Add(company);
        _context.Users.AddRange(senderUser, receiverUser);
        await _context.SaveChangesAsync();

        var payload = new SyncPayload
        {
            Manifest = new SyncManifest
            {
                SourceInstance = "Master-Node",
                EntityCount = 4
            },
            Data = new SyncDatabaseData
            {
                Invoices = new List<InvoiceSyncDto>
                {
                    new()
                    {
                        Id = 9101,
                        InvoiceNumber = "INV-2026-001",
                        CompanyId = 901,
                        ClientName = "PT Klien Sejahtera",
                        TotalAmount = 25000000m,
                        Status = InvoiceStatus.Paid,
                        PaidAt = DateTimeOffset.UtcNow,
                        PaymentMethod = "BANK TRANSFER",
                        PaymentProofUrl = "/uploads/invoices/payments/pay_9101_bukti.png",
                        PaymentNotes = "Pembayaran lunas via BCA",
                        CreatedByUserId = "usr-sender-901"
                    }
                },
                InvoiceItems = new List<InvoiceItemSyncDto>
                {
                    new()
                    {
                        Id = 9201,
                        InvoiceId = 9101,
                        Description = "Pengembangan Modul Enterprise",
                        Quantity = 1,
                        UnitPrice = 25000000m,
                        Amount = 25000000m
                    }
                },
                Documents = new List<CompanyDocumentSyncDto>
                {
                    new()
                    {
                        Id = 9301,
                        Title = "SOP Keamanan Sistem",
                        FileName = "sop_keamanan_2026.pdf",
                        FileStoragePath = "/uploads/documents/901/sop_keamanan_2026.pdf",
                        FileSize = 1048576,
                        ContentType = "application/pdf",
                        Category = "SOP",
                        CompanyId = 901,
                        UploadedByUserId = "usr-sender-901"
                    }
                },
                Messages = new List<UserMessageSyncDto>
                {
                    new()
                    {
                        Id = 9401,
                        SenderId = "usr-sender-901",
                        ReceiverId = "usr-receiver-901",
                        SenderCompanyId = 901,
                        ReceiverCompanyId = 901,
                        Subject = "Koordinasi Dokumen & Invoice",
                        Content = "Mohon dicek berkas SOP dan Invoice terlampir.",
                        AttachmentUrl = "/uploads/profiles/usr-sender-901/catatan_proyek.docx",
                        AttachmentFileName = "catatan_proyek.docx",
                        AttachmentFileSize = 204800,
                        AttachmentContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                        IsRead = false
                    }
                }
            }
        };

        // Act
        var result = await _syncService.ProcessReceivedPayloadAsync(payload, "test-user");

        // Assert
        Assert.True(result.Success);

        // Verifikasi Invoice & Bukti Pembayaran
        var savedInvoice = await _context.Invoices.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.Id == 9101);
        Assert.NotNull(savedInvoice);
        Assert.Equal("INV-2026-001", savedInvoice.InvoiceNumber);
        Assert.Equal(InvoiceStatus.Paid, savedInvoice.Status);
        Assert.Equal("BANK TRANSFER", savedInvoice.PaymentMethod);
        Assert.Equal("/uploads/invoices/payments/pay_9101_bukti.png", savedInvoice.PaymentProofUrl);
        Assert.Equal("Pembayaran lunas via BCA", savedInvoice.PaymentNotes);

        // Verifikasi Invoice Item
        var savedItem = await _context.InvoiceItems.IgnoreQueryFilters().FirstOrDefaultAsync(ii => ii.Id == 9201);
        Assert.NotNull(savedItem);
        Assert.Equal(9101, savedItem.InvoiceId);
        Assert.Equal("Pengembangan Modul Enterprise", savedItem.Description);

        // Verifikasi Dokumen Repository
        var savedDoc = await _context.Documents.IgnoreQueryFilters().FirstOrDefaultAsync(d => d.Id == 9301);
        Assert.NotNull(savedDoc);
        Assert.Equal("SOP Keamanan Sistem", savedDoc.Title);
        Assert.Equal("sop_keamanan_2026.pdf", savedDoc.FileName);

        // Verifikasi Pesan / Chat Antar-User
        var savedMsg = await _context.Messages.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.Id == 9401);
        Assert.NotNull(savedMsg);
        Assert.Equal("usr-sender-901", savedMsg.SenderId);
        Assert.Equal("usr-receiver-901", savedMsg.ReceiverId);
        Assert.Equal("Koordinasi Dokumen & Invoice", savedMsg.Subject);
        Assert.Equal("/uploads/profiles/usr-sender-901/catatan_proyek.docx", savedMsg.AttachmentUrl);
        Assert.Equal("catatan_proyek.docx", savedMsg.AttachmentFileName);
    }

    [Fact]
    public void SqlDumpImportParser_ShouldRecognizeInvoicesPaymentProofDocumentsAndUserMessages()
    {
        // Arrange
        var sql = @"
            INSERT INTO invoices (id, invoice_number, company_id, client_name, total_amount, status, payment_method, payment_proof_url, payment_notes)
            VALUES (9501, 'INV-9501', 1, 'PT Mitra Utama', 12000000, 2, 'CASH', '/uploads/invoices/payments/kwitansi.png', 'Lunas tunai di kasir');

            INSERT INTO invoice_items (id, invoice_id, description, quantity, unit_price, amount)
            VALUES (9502, 9501, 'Maintenance Server', 2, 6000000, 12000000);

            INSERT INTO documents (id, title, file_name, file_storage_path, file_size, content_type, category, company_id)
            VALUES (9503, 'Panduan Pengguna', 'panduan.pdf', '/uploads/documents/1/panduan.pdf', 512000, 'application/pdf', 'Panduan', 1);

            INSERT INTO user_messages (id, sender_id, receiver_id, sender_company_id, receiver_company_id, subject, content, attachment_url, attachment_file_name, is_read)
            VALUES (9504, 'usr-a', 'usr-b', 1, 1, 'Update Progres', 'Laporan mingguan sudah siap.', '/uploads/profiles/usr-a/mingguan.xlsx', 'mingguan.xlsx', 0);
        ";

        // Act
        var parsed = SqlDumpImportParser.Parse(sql);

        // Assert
        Assert.NotNull(parsed);
        
        var invoice = Assert.Single(parsed.Data.Invoices, i => i.Id == 9501);
        Assert.Equal("INV-9501", invoice.InvoiceNumber);
        Assert.Equal("CASH", invoice.PaymentMethod);
        Assert.Equal("/uploads/invoices/payments/kwitansi.png", invoice.PaymentProofUrl);
        Assert.Equal("Lunas tunai di kasir", invoice.PaymentNotes);

        var item = Assert.Single(parsed.Data.InvoiceItems, ii => ii.Id == 9502);
        Assert.Equal(9501, item.InvoiceId);
        Assert.Equal("Maintenance Server", item.Description);

        var doc = Assert.Single(parsed.Data.Documents, d => d.Id == 9503);
        Assert.Equal("Panduan Pengguna", doc.Title);
        Assert.Equal("panduan.pdf", doc.FileName);

        var msg = Assert.Single(parsed.Data.Messages, m => m.Id == 9504);
        Assert.Equal("usr-a", msg.SenderId);
        Assert.Equal("usr-b", msg.ReceiverId);
        Assert.Equal("Update Progres", msg.Subject);
        Assert.Equal("/uploads/profiles/usr-a/mingguan.xlsx", msg.AttachmentUrl);
        Assert.Equal("mingguan.xlsx", msg.AttachmentFileName);
    }

    [Fact]
    public async Task ImportPackageZipAsync_RealUserZipFile_ShouldDiagnoseAndPass()
    {
        var zipPath = @"C:\Users\WAHANA 24\Downloads\trackerkerja_sync_package_1795656545523.zip";
        if (!File.Exists(zipPath)) return;

        using var fs = File.OpenRead(zipPath);
        var result = await _syncService.ImportPackageZipAsync(fs, "usr-superadmin");

        Assert.True(result.Success, $"Import failed: {result.Message}");
    }

    private class FakeTenantService : ICurrentTenantService
    {
        public FakeTenantService(int? companyId, string? companyCode, string? userId, bool isAdmin)
        {
            CompanyId = companyId;
            CompanyCode = companyCode;
            UserId = userId;
            IsAdmin = isAdmin;
        }

        public int? CompanyId { get; }
        public string? CompanyCode { get; }
        public string? UserId { get; }
        public bool IsAdmin { get; }
    }
}
