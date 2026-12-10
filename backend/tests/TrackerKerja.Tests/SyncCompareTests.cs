using FluentAssertions;
using TrackerKerja.Application.DTOs;
using Xunit;

namespace TrackerKerja.Tests;

public class SyncCompareTests
{
    [Fact]
    public void Create_FlagsDifferencesAndRisksPerDirection()
    {
        var local = new SyncPingResponse { TotalTasks = 10, TotalUsers = 5, TotalProjects = 3 };
        var host = new SyncPingResponse { TotalTasks = 25, TotalUsers = 5, TotalProjects = 1 };

        var r = SyncCompareResult.Create(local, host);

        r.HasDifferences.Should().BeTrue();
        r.LocalTotal.Should().Be(18);
        r.HostTotal.Should().Be(31);
        r.Rows.Single(x => x.Key == "tasks").Difference.Should().Be(15);
        r.Rows.Single(x => x.Key == "users").Status.Should().Be("Sama");
        r.PushRisks.Should().ContainSingle().Which.Should().Be("Tugas");     // host > lokal
        r.PullRisks.Should().ContainSingle().Which.Should().Be("Proyek");    // lokal > host
    }

    [Fact]
    public void Create_EqualCounts_NoDifferences()
    {
        var p = new SyncPingResponse { TotalTasks = 4, TotalNotes = 2 };
        var r = SyncCompareResult.Create(p, p);
        r.HasDifferences.Should().BeFalse();
        r.PushRisks.Should().BeEmpty();
        r.PullRisks.Should().BeEmpty();
    }
}
