using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;
using TrackerKerja.WebApi.Controllers;
using Xunit;

namespace TrackerKerja.Tests;

public class SyncResumeCheckpointTests : IDisposable
{
    private readonly string _tempDir;

    public SyncResumeCheckpointTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"tk_sync_cp_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Ignore temp cleanup errors
        }
    }

    private AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, int, Task<HttpResponseMessage>> _handler;
        public int CallCount { get; private set; }
        public List<int> ReceivedEntityCounts { get; } = new();

        public StubHttpMessageHandler(Func<HttpRequestMessage, int, Task<HttpResponseMessage>> handler)
        {
            _handler = handler;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            if (request.Content != null && request.RequestUri?.AbsolutePath.Contains("/receive") == true)
            {
                try
                {
                    var body = await request.Content.ReadAsStringAsync(cancellationToken);
                    using var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.TryGetProperty("manifest", out var manifest) &&
                        manifest.TryGetProperty("entityCount", out var ec))
                    {
                        ReceivedEntityCounts.Add(ec.GetInt32());
                    }
                }
                catch
                {
                    // Ignore non-JSON bodies
                }
            }
            return await _handler(request, CallCount);
        }
    }

    private sealed class StubHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpMessageHandler _handler;
        public StubHttpClientFactory(HttpMessageHandler handler) => _handler = handler;
        public HttpClient CreateClient(string name) => new(_handler, disposeHandler: false);
    }

    private sealed class StubAdminTenantService : ICurrentTenantService
    {
        public string? UserId => "admin-1";
        public string? UserName => "admin";
        public string? Email => "admin@trackerkerja.local";
        public int? CompanyId => 1;
        public string? CompanyCode => "MAKTABIT";
        public bool IsAdmin => true;
        public bool IsSuperAdmin => true;
        public bool IsProjectManager => false;
        public bool IsClient => false;
        public bool IsDataPurgeAdmin => false;
    }

    [Fact]
    public void SyncCheckpointStore_SaveLoadListAndDelete_WorksReliably()
    {
        var store = new SyncCheckpointStore(_tempDir);
        var state = new SyncCheckpointState
        {
            Direction = "push",
            Target = "https://host.example.com/",
            Status = "Failed",
            TotalPlannedBatches = 5,
            CompletedDataBatches = 2,
            CompletedRecordsCount = 1500,
            LastErrorMessage = "Simulated network drop"
        };
        state.CompletedBatchKeys.Add("data|Master|Global|500");
        state.CompletedBatchKeys.Add("data|Task|2026-10|1000");

        store.Save(state);

        // Normalized trailing slash & casing should match
        var loaded = store.Load("push", "HTTPS://HOST.EXAMPLE.COM");
        Assert.NotNull(loaded);
        Assert.Equal(2, loaded.CompletedBatchKeys.Count);
        Assert.Equal(1500, loaded.CompletedRecordsCount);
        Assert.Equal("Failed", loaded.Status);

        var list = store.ListIncomplete("push", "https://host.example.com");
        Assert.Single(list);
        Assert.Equal(3, list[0].RemainingBatches);

        Assert.True(store.Delete("push", "https://host.example.com"));
        Assert.Null(store.Load("push", "https://host.example.com"));
        Assert.Empty(store.ListIncomplete("push"));
    }

    [Fact]
    public void PlanFileUploadBatches_ExcludesSyncCheckpointsDirectory()
    {
        var checkpointDir = Path.Combine(_tempDir, ".sync-checkpoints");
        Directory.CreateDirectory(checkpointDir);
        File.WriteAllText(Path.Combine(checkpointDir, "abc123.json"), "{}");

        var realFile = Path.Combine(_tempDir, "sample.txt");
        File.WriteAllText(realFile, "hello world");

        var batches = SyncBatchPlanner.PlanFileUploadBatches(_tempDir);
        var allPaths = batches.SelectMany(b => b.Files).Select(f => f.RelativeUploadPath).ToList();

        Assert.Single(allPaths);
        Assert.Contains("sample.txt", allPaths[0]);
        Assert.DoesNotContain(allPaths, p => p.Contains(".sync-checkpoints", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task PushToHostAsync_WhenFailingMidway_ResumeSkipsAlreadyImportedBatches_AndClearsCheckpointOnSuccess()
    {
        using var context = CreateContext();
        context.Companies.Add(new Company { Id = 1, Name = "MaktabIT", Code = "MAKTABIT" });
        context.Projects.Add(new Project { Id = 10, Name = "Alpha", CompanyId = 1 });

        // Add > 1000 tasks across two distinct months so SyncBatchPlanner produces multiple batches
        var oct = new DateTimeOffset(2026, 10, 5, 8, 0, 0, TimeSpan.Zero);
        var nov = new DateTimeOffset(2026, 11, 5, 8, 0, 0, TimeSpan.Zero);
        for (int i = 1; i <= 600; i++)
        {
            context.Tasks.Add(new WorkTask { Id = i, Title = $"Oct Task {i}", CompanyId = 1, ProjectId = 10, CreatedAt = oct });
        }
        for (int i = 601; i <= 1200; i++)
        {
            context.Tasks.Add(new WorkTask { Id = i, Title = $"Nov Task {i}", CompanyId = 1, ProjectId = 10, CreatedAt = nov });
        }
        await context.SaveChangesAsync();

        // Fail specifically on call #2 during Run 1
        var handler1 = new StubHttpMessageHandler((req, callNo) =>
        {
            if (callNo == 2)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)
                {
                    Content = new StringContent("Transient server outage")
                });
            }
            var okBody = JsonSerializer.Serialize(new SyncOperationResult { Success = true, RecordsProcessed = 100 });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(okBody, System.Text.Encoding.UTF8, "application/json")
            });
        });

        var service1 = new SyncService(context, _tempDir, new StubHttpClientFactory(handler1));
        var req = new SyncPushRequest
        {
            HostUrl = "https://host.example.com",
            ApiKey = "valid-test-key",
            IncludeFiles = false,
            ResumeFromCheckpoint = true
        };

        var firstResult = await service1.PushToHostAsync(req, "admin-1");
        Assert.False(firstResult.Success);
        Assert.Equal(2, handler1.CallCount); // Batch 1 succeeded, Batch 2 failed -> stopped immediately

        var checkpointsAfterFailure = service1.GetActiveSyncCheckpoints("push", req.HostUrl);
        Assert.Single(checkpointsAfterFailure);
        Assert.Equal(1, checkpointsAfterFailure[0].CompletedBatches);
        Assert.True(checkpointsAfterFailure[0].RemainingBatches >= 1);
        var totalBatches = checkpointsAfterFailure[0].TotalPlannedBatches;

        // Run 2: Host is back online — should skip Batch 1 and send ONLY the remaining batches!
        var handler2 = new StubHttpMessageHandler((r, c) =>
        {
            var okBody = JsonSerializer.Serialize(new SyncOperationResult { Success = true, RecordsProcessed = 100 });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(okBody, System.Text.Encoding.UTF8, "application/json")
            });
        });

        var service2 = new SyncService(context, _tempDir, new StubHttpClientFactory(handler2));
        var resumeResult = await service2.PushToHostAsync(req, "admin-1");

        Assert.True(resumeResult.Success);
        Assert.Equal(totalBatches - 1, handler2.CallCount); // Batch 1 was skipped!
        Assert.Contains(resumeResult.Details, d => d.Contains("dilewati (sudah terimport sebelumnya)"));
        Assert.Empty(service2.GetActiveSyncCheckpoints("push", req.HostUrl)); // Checkpoint cleared on completion
    }

    [Fact]
    public async Task PushToHostAsync_WithResetCheckpoint_RestartsFromBatch1()
    {
        using var context = CreateContext();
        context.Companies.Add(new Company { Id = 1, Name = "MaktabIT", Code = "MAKTABIT" });
        for (int i = 1; i <= 1100; i++)
        {
            context.Tasks.Add(new WorkTask
            {
                Id = i,
                Title = $"Task {i}",
                CompanyId = 1,
                CreatedAt = new DateTimeOffset(2026, 10, 5, 8, 0, 0, TimeSpan.Zero)
            });
        }
        await context.SaveChangesAsync();

        var failHandler = new StubHttpMessageHandler((_, callNo) =>
        {
            if (callNo == 2)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadGateway) { Content = new StringContent("502") });
            }
            var okBody = JsonSerializer.Serialize(new SyncOperationResult { Success = true, RecordsProcessed = 100 });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(okBody, System.Text.Encoding.UTF8, "application/json")
            });
        });

        var service1 = new SyncService(context, _tempDir, new StubHttpClientFactory(failHandler));
        var failRes = await service1.PushToHostAsync(new SyncPushRequest
        {
            HostUrl = "https://host2.example.com",
            ApiKey = "k1",
            IncludeFiles = false
        }, "admin-1");
        Assert.False(failRes.Success);
        var totalBatches = service1.GetActiveSyncCheckpoints("push", "https://host2.example.com")[0].TotalPlannedBatches;

        var okHandler = new StubHttpMessageHandler((_, _) =>
        {
            var okBody = JsonSerializer.Serialize(new SyncOperationResult { Success = true, RecordsProcessed = 100 });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(okBody, System.Text.Encoding.UTF8, "application/json")
            });
        });

        var service2 = new SyncService(context, _tempDir, new StubHttpClientFactory(okHandler));
        var resetRes = await service2.PushToHostAsync(new SyncPushRequest
        {
            HostUrl = "https://host2.example.com",
            ApiKey = "k1",
            IncludeFiles = false,
            ResetCheckpoint = true
        }, "admin-1");

        Assert.True(resetRes.Success);
        Assert.Equal(totalBatches, okHandler.CallCount); // All batches sent from the beginning
    }

    [Fact]
    public void SyncController_GetAndDeleteCheckpoints_WorkForAdmin()
    {
        using var context = CreateContext();
        var service = new SyncService(context, _tempDir);
        var store = new SyncCheckpointStore(_tempDir);
        store.Save(new SyncCheckpointState
        {
            Direction = "push",
            Target = "https://ctrl-host.example.com",
            Status = "Failed",
            TotalPlannedBatches = 4,
            CompletedDataBatches = 1
        });

        var controller = new SyncController(
            service,
            new StubAdminTenantService(),
            new ConfigurationBuilder().Build(),
            context);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, "Administrator") }, "Test"))
            }
        };

        var getResult = Assert.IsType<OkObjectResult>(controller.GetCheckpoints("push", "https://ctrl-host.example.com"));
        var getJson = JsonDocument.Parse(JsonSerializer.Serialize(getResult.Value, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })).RootElement;
        Assert.True(getJson.GetProperty("success").GetBoolean());
        Assert.Equal(1, getJson.GetProperty("data").GetArrayLength());

        var delResult = Assert.IsType<OkObjectResult>(controller.DeleteCheckpoint("push", "https://ctrl-host.example.com"));
        var delJson = JsonDocument.Parse(JsonSerializer.Serialize(delResult.Value, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })).RootElement;
        Assert.True(delJson.GetProperty("removed").GetBoolean());

        Assert.Empty(service.GetActiveSyncCheckpoints("push", "https://ctrl-host.example.com"));
    }
}
