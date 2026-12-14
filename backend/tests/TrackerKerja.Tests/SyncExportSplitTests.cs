using FluentAssertions;
using TrackerKerja.WebApi.Services;
using Xunit;

namespace TrackerKerja.Tests;

public class SyncExportSplitTests
{
    [Fact]
    public void Constants_Match200MbThresholdAnd100MbPartSize()
    {
        SyncExportSplitStore.DefaultSplitThresholdBytes.Should().Be(200L * 1024 * 1024);
        SyncExportSplitStore.DefaultPartSizeBytes.Should().Be(100L * 1024 * 1024);
    }

    [Fact]
    public async Task SaveAndPlanAsync_UnderOrEqualThreshold_ReturnsSinglePartWithExactBytes()
    {
        var original = new byte[150 * 1024];
        new Random(42).NextBytes(original);

        var plan = await SyncExportSplitStore.SaveAndPlanAsync(
            original,
            "zip",
            "trackerkerja_sync_package_test.zip",
            "application/zip",
            splitThresholdBytes: 200 * 1024,
            partSizeBytes: 100 * 1024);

        plan.Success.Should().BeTrue();
        plan.IsSplit.Should().BeFalse();
        plan.PartCount.Should().Be(1);
        plan.Parts.Should().HaveCount(1);
        plan.Parts[0].FileName.Should().Be("trackerkerja_sync_package_test.zip");
        plan.Parts[0].SizeBytes.Should().Be(original.Length);

        var part1 = await SyncExportSplitStore.ReadPartAsync(plan.ExportId, 1);
        part1.Should().NotBeNull();
        part1!.Value.Bytes.Should().Equal(original);
        part1.Value.ContentType.Should().Be("application/zip");
    }

    [Fact]
    public async Task SaveAndPlanAsync_OverThreshold_SplitsInto100UnitPartsAndReassemblesIdentically()
    {
        var original = new byte[250 * 1024]; // > 200 KB threshold -> 100 KB + 100 KB + 50 KB
        new Random(99).NextBytes(original);

        var plan = await SyncExportSplitStore.SaveAndPlanAsync(
            original,
            "sql",
            "trackerkerja_sync_dump_test.sql",
            "application/sql",
            splitThresholdBytes: 200 * 1024,
            partSizeBytes: 100 * 1024);

        plan.IsSplit.Should().BeTrue();
        plan.PartCount.Should().Be(3);
        plan.Parts.Select(p => p.FileName).Should().Equal(
            "trackerkerja_sync_dump_test.sql.part001",
            "trackerkerja_sync_dump_test.sql.part002",
            "trackerkerja_sync_dump_test.sql.part003");
        plan.Parts.Select(p => p.SizeBytes).Should().Equal(100 * 1024, 100 * 1024, 50 * 1024);
        plan.ReassembleHint.Should().NotBeNullOrWhiteSpace();

        // Reassemble all 3 parts and verify bit-for-bit equality
        using var combined = new MemoryStream();
        for (int i = 1; i <= plan.PartCount; i++)
        {
            var part = await SyncExportSplitStore.ReadPartAsync(plan.ExportId, i);
            part.Should().NotBeNull();
            part!.Value.ContentType.Should().Be("application/octet-stream");
            combined.Write(part.Value.Bytes, 0, part.Value.Bytes.Length);
        }

        combined.ToArray().Should().Equal(original);
    }
}
