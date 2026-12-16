using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Domain.Enums;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;
using Xunit;

namespace TrackerKerja.Tests;

public class SyncBatchingTests
{
    private sealed class StubTenantService : ICurrentTenantService
    {
        public int? CompanyId => null;
        public string? CompanyCode => null;
        public string? UserId => "usr-admin";
        public bool IsSuperAdmin => true;
        public bool IsAdmin => true;
        public bool IsProjectManager => false;
        public bool IsPurgeAdmin => true;
    }

    private sealed class DelegatingStubHttpClientFactory : IHttpClientFactory
    {
        private readonly Func<HttpMessageHandler> _handlerFactory;
        public DelegatingStubHttpClientFactory(Func<HttpMessageHandler> handlerFactory) => _handlerFactory = handlerFactory;
        public HttpClient CreateClient(string name) => new(_handlerFactory(), disposeHandler: true);
    }

    private sealed class JsonTooLargeSimulatingHandler : HttpMessageHandler
    {
        private readonly int _maxEntitiesAllowedPerCall;
        public List<SyncPayload> AcceptedBatches { get; } = new();
        public int TooLargeRejections { get; private set; }

        public JsonTooLargeSimulatingHandler(int maxEntitiesAllowedPerCall)
        {
            _maxEntitiesAllowedPerCall = maxEntitiesAllowedPerCall;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content != null ? await request.Content.ReadAsStringAsync(cancellationToken) : "{}";
            var payload = JsonSerializer.Deserialize<SyncPayload>(body, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            })!;

            var count = SyncBatchPlanner.CountTotalRecords(payload.Data);
            if (count > _maxEntitiesAllowedPerCall)
            {
                TooLargeRejections++;
                throw new InvalidOperationException("The JSON value of length 289458132 is too large and not supported.");
            }

            AcceptedBatches.Add(payload);

            var opRes = new SyncOperationResult
            {
                Success = true,
                Message = "Batch accepted",
                RecordsProcessed = count
            };
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(opRes), Encoding.UTF8, "application/json")
            };
        }
    }

    [Fact]
    public void IsPayloadTooLargeError_DetectsExactSystemTextJsonLengthException()
    {
        var ex = new InvalidOperationException("The JSON value of length 289458132 is too large and not supported.");
        SyncBatchPlanner.IsPayloadTooLargeError(ex).Should().BeTrue();
        SyncBatchPlanner.IsPayloadTooLargeError(null, HttpStatusCode.RequestEntityTooLarge).Should().BeTrue();
        SyncBatchPlanner.IsPayloadTooLargeError(new Exception("Invalid password")).Should().BeFalse();
    }

    [Fact]
    public void PartitionDataByDomainAndTime_OrdersByDependencyTierAndChronologicalMonth_WithoutLosingRecords()
    {
        var oct = new DateTimeOffset(2026, 10, 15, 8, 0, 0, TimeSpan.Zero);
        var nov = new DateTimeOffset(2026, 11, 10, 9, 0, 0, TimeSpan.Zero);
        var dec = new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

        var full = new SyncDatabaseData
        {
            Companies = new List<CompanySyncDto> { new() { Id = 4, Name = "MaktabIT", Code = "MAKTABIT", CreatedAt = oct } },
            Users = new List<UserSyncDto> { new() { Id = "u1", Email = "a@b.com", FullName = "User 1", CreatedAt = oct } },
            Projects = new List<ProjectSyncDto> { new() { Id = 10, Name = "Proj A", CompanyId = 4, CreatedAt = oct } },
            Tasks = new List<TaskSyncDto>
            {
                // Subtask placed before parent in input list to test topological ordering
                new() { Id = 201, Title = "Subtask Dec", ParentTaskId = 100, ProjectId = 10, CreatedAt = dec },
                new() { Id = 101, Title = "Root Task Nov", ProjectId = 10, CreatedAt = nov },
                new() { Id = 100, Title = "Root Task Oct", ProjectId = 10, CreatedAt = oct }
            },
            Sessions = new List<SessionSyncDto>
            {
                new() { Id = 1, TaskId = 100, UserId = "u1", StartTime = dec, Duration = 3600 },
                new() { Id = 2, TaskId = 100, UserId = "u1", StartTime = oct, Duration = 1800 }
            },
            Notes = new List<WorkNoteSyncDto>
            {
                new() { Id = 50, Title = "Note Nov", CreatedAt = nov }
            },
            NoteAttachments = new List<NoteAttachmentSyncDto>
            {
                new() { Id = 500, NoteId = 50, FileName = "doc.pdf", UploadedAt = dec }
            },
            Invoices = new List<InvoiceSyncDto>
            {
                new() { Id = 70, InvoiceNumber = "INV-01", CompanyId = 4, IssueDate = dec, CreatedAt = dec }
            },
            InvoiceItems = new List<InvoiceItemSyncDto>
            {
                new() { Id = 700, InvoiceId = 70, Description = "Jasa Dev", Quantity = 1, UnitPrice = 1000, Amount = 1000 }
            },
            InvoicePayments = new List<InvoicePaymentSyncDto>
            {
                new() { Id = 7000, InvoiceId = 70, CompanyId = 4, PaymentDate = dec, Amount = 1000 }
            }
        };

        var slices = SyncBatchPlanner.PartitionDataByDomainAndTime(full, maxRecordsPerBatch: 5);

        // Total record count across all slices must match full data 100%
        var originalTotal = SyncBatchPlanner.CountTotalRecords(full);
        slices.Sum(s => SyncBatchPlanner.CountTotalRecords(s.Data)).Should().Be(originalTotal);

        // First slice is Master/Org/Projects
        slices[0].DomainLabel.Should().Contain("Master");

        // Root tasks must appear in chronological order (2026-10 before 2026-11) and BEFORE Subtasks (Id 201)
        var taskSlices = slices.Where(s => s.Data.Tasks.Count > 0).ToList();
        var emittedTasksInOrder = taskSlices.SelectMany(s => s.Data.Tasks).ToList();
        emittedTasksInOrder.Select(t => t.Id).Should().ContainInOrder(100, 101, 201);

        // NoteAttachment 500 must be kept in the exact same batch as its parent Note 50 (Nov)
        var noteSlice = slices.Single(s => s.Data.Notes.Any(n => n.Id == 50));
        noteSlice.PeriodLabel.Should().StartWith("2026-11");
        noteSlice.Data.NoteAttachments.Should().ContainSingle(a => a.Id == 500);

        // Sessions must be ordered chronologically (2026-10 before 2026-12)
        var sessionMonths = slices.Where(s => s.Data.Sessions.Count > 0).Select(s => s.PeriodLabel).ToList();
        sessionMonths.Should().ContainInOrder("2026-10", "2026-12");

        // Invoice 70, Item 700, and Payment 7000 are kept together in Tier 4 (2026-12) after Tasks & Sessions
        var invSlice = slices.Last();
        invSlice.PeriodLabel.Should().StartWith("2026-12");
        invSlice.Data.Invoices.Should().ContainSingle(i => i.Id == 70);
        invSlice.Data.InvoiceItems.Should().ContainSingle(i => i.Id == 700);
        invSlice.Data.InvoicePayments.Should().ContainSingle(p => p.Id == 7000);
    }

    [Fact]
    public void PlanFileUploadBatches_SplitsByMonthAndSize_AndFlagsHugeSingleFiles()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"sync_batch_files_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var f1 = Path.Combine(tempDir, "oct_1.bin");
            var f2 = Path.Combine(tempDir, "nov_1.bin");
            var f3 = Path.Combine(tempDir, "nov_2.bin");
            var fHuge = Path.Combine(tempDir, "dec_huge.bin");

            File.WriteAllBytes(f1, new byte[400]);
            File.SetLastWriteTimeUtc(f1, new DateTime(2026, 10, 5, 0, 0, 0, DateTimeKind.Utc));

            File.WriteAllBytes(f2, new byte[700]);
            File.SetLastWriteTimeUtc(f2, new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc));

            File.WriteAllBytes(f3, new byte[700]);
            File.SetLastWriteTimeUtc(f3, new DateTime(2026, 11, 12, 0, 0, 0, DateTimeKind.Utc));

            File.WriteAllBytes(fHuge, new byte[3000]);
            File.SetLastWriteTimeUtc(fHuge, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));

            var batches = SyncBatchPlanner.PlanFileUploadBatches(
                tempDir,
                maxRawBatchBytes: 1000,
                maxSingleZipFileBytes: 2000);

            batches.Should().HaveCount(4);
            batches[0].PeriodLabel.Should().Be("2026-10");
            batches[0].RequiresBinaryChunkStream.Should().BeFalse();

            // Nov split into Part 1/2 and Part 2/2 because 700 + 700 > 1000
            batches[1].PeriodLabel.Should().Be("2026-11 (Part 1/2)");
            batches[2].PeriodLabel.Should().Be("2026-11 (Part 2/2)");

            // Dec huge file > 2000 flagged for binary chunk stream
            batches[3].PeriodLabel.Should().Be("2026-12");
            batches[3].RequiresBinaryChunkStream.Should().BeTrue();
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task PushToHostAsync_WhenJsonValueTooLarge_AutomaticallyFallsBackToDataAndTimeBatches()
    {
        var dbOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"SyncPushBatchFallback_{Guid.NewGuid():N}")
            .Options;
        var uploadsDir = Path.Combine(Path.GetTempPath(), $"sync_push_uploads_{Guid.NewGuid():N}");
        Directory.CreateDirectory(uploadsDir);

        try
        {
            await using var ctx = new AppDbContext(dbOptions, new StubTenantService());
            ctx.Companies.Add(new Company { Id = 4, Name = "MaktabIT Technology", Code = "MAKTABIT" });
            ctx.Tasks.AddRange(
                new WorkTask { Id = 1, Title = "Task Oct", CompanyId = 4, CreatedAt = new DateTimeOffset(2026, 10, 10, 0, 0, 0, TimeSpan.Zero) },
                new WorkTask { Id = 2, Title = "Task Nov", CompanyId = 4, CreatedAt = new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero) },
                new WorkTask { Id = 3, Title = "Task Dec", CompanyId = 4, CreatedAt = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero) }
            );
            await ctx.SaveChangesAsync();

            // Handler throws "The JSON value of length 289458132 is too large and not supported." whenever > 1 entity is sent at once!
            var handler = new JsonTooLargeSimulatingHandler(maxEntitiesAllowedPerCall: 1);
            var factory = new DelegatingStubHttpClientFactory(() => new ForwardingHandler(handler));
            var syncService = new SyncService(ctx, uploadsDir, factory);

            var result = await syncService.PushToHostAsync(new SyncPushRequest
            {
                HostUrl = "https://induk.example.com",
                ApiKey = "TEST-SYNC-KEY-2026",
                IncludeFiles = false,
                AllowUntrustedSsl = false
            }, "usr-admin");

            result.Success.Should().BeTrue(result.Message);
            handler.TooLargeRejections.Should().BeGreaterThan(0);
            handler.AcceptedBatches.Count.Should().Be(4); // 1 company + 3 monthly tasks split down to 1 each
            result.RecordsProcessed.Should().Be(4);
            result.Details.Should().NotBeEmpty();
        }
        finally
        {
            Directory.Delete(uploadsDir, recursive: true);
        }
    }

    private sealed class ForwardingHandler : HttpMessageHandler
    {
        private readonly HttpMessageHandler _inner;
        private readonly System.Reflection.MethodInfo _sendMethod;

        public ForwardingHandler(HttpMessageHandler inner)
        {
            _inner = inner;
            _sendMethod = typeof(HttpMessageHandler).GetMethod(
                "SendAsync",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return (Task<HttpResponseMessage>)_sendMethod.Invoke(_inner, new object[] { request, cancellationToken })!;
        }
    }
}
