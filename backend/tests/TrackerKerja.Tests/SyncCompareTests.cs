using FluentAssertions;
using TrackerKerja.Application.DTOs;
using Xunit;

namespace TrackerKerja.Tests;

public class SyncCompareTests
{
    [Fact]
    public void Create_FlagsDifferencesAndRisksPerDirection()
    {
        var local = new SyncPingResponse
        {
            TotalTasks = 10,
            TotalUsers = 5,
            TotalProjects = 3,
            TotalInvoices = 4,
            TotalInvoiceItems = 12,
            TotalInvoicePayments = 2,
            TotalMasterInvoiceItems = 8
        };
        var host = new SyncPingResponse
        {
            TotalTasks = 25,
            TotalUsers = 5,
            TotalProjects = 1,
            TotalInvoices = 4,
            TotalInvoiceItems = 12,
            TotalInvoicePayments = 6,
            TotalMasterInvoiceItems = 5
        };

        var r = SyncCompareResult.Create(local, host);

        r.HasDifferences.Should().BeTrue();
        r.LocalTotal.Should().Be(44);
        r.HostTotal.Should().Be(58);
        r.Rows.Single(x => x.Key == "tasks").Difference.Should().Be(15);
        r.Rows.Single(x => x.Key == "users").Status.Should().Be("Sama");
        r.Rows.Single(x => x.Key == "invoice_items").Status.Should().Be("Sama");
        r.Rows.Single(x => x.Key == "invoice_payments").Difference.Should().Be(4);
        r.Rows.Single(x => x.Key == "master_invoice_items").Difference.Should().Be(-3);
        r.PushRisks.Should().BeEquivalentTo(new[] { "Tugas", "Pembayaran Invoice" });     // host > lokal
        r.PullRisks.Should().BeEquivalentTo(new[] { "Proyek", "Master Item Invoice" });   // lokal > host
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
