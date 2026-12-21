namespace TrackerKerja.Application.DTOs;

public record SyncCompareRequest
{
    public string HostUrl { get; init; } = string.Empty;
    public string ApiKey { get; init; } = string.Empty;
    public bool AllowUntrustedSsl { get; init; } = false;
}

/// <summary>Perbandingan jumlah data satu entitas antara server lokal (child) dan host induk.</summary>
public record SyncCountRowDto(string Key, string Label, long Local, long Host)
{
    public long Difference => Host - Local;
    /// <summary>"Sama", "HostLebihBanyak" atau "LokalLebihBanyak"</summary>
    public string Status => Local == Host ? "Sama" : (Host > Local ? "HostLebihBanyak" : "LokalLebihBanyak");
}

public record SyncCompareResult
{
    public SyncPingResponse Local { get; init; } = new();
    public SyncPingResponse Host { get; init; } = new();
    public List<SyncCountRowDto> Rows { get; init; } = new();
    public bool HasDifferences { get; init; }
    public long LocalTotal { get; init; }
    public long HostTotal { get; init; }

    /// <summary>Entitas yang jumlahnya di host LEBIH BANYAK dari lokal: berisiko tertimpa/hilang bila Push.</summary>
    public List<string> PushRisks { get; init; } = new();
    /// <summary>Entitas yang jumlahnya di lokal LEBIH BANYAK dari host: berisiko tertimpa/hilang bila Pull.</summary>
    public List<string> PullRisks { get; init; } = new();
    public DateTimeOffset ComparedAt { get; init; } = DateTimeOffset.UtcNow;

    public static SyncCompareResult Create(SyncPingResponse local, SyncPingResponse host)
    {
        var rows = new List<SyncCountRowDto>
        {
            new("companies", "Perusahaan", local.TotalCompanies, host.TotalCompanies),
            new("users", "Pengguna", local.TotalUsers, host.TotalUsers),
            new("projects", "Proyek", local.TotalProjects, host.TotalProjects),
            new("tasks", "Tugas", local.TotalTasks, host.TotalTasks),
            new("notes", "Catatan", local.TotalNotes, host.TotalNotes),
            new("attachments", "Lampiran Catatan", local.TotalAttachments, host.TotalAttachments),
            new("sessions", "Sesi Kerja (Timesheet)", local.TotalSessions, host.TotalSessions),
            new("attendances", "Presensi", local.TotalAttendances, host.TotalAttendances),
            new("badges", "Master Badge", local.TotalBadges, host.TotalBadges),
            new("invoices", "Invoice", local.TotalInvoices, host.TotalInvoices),
            new("invoice_items", "Rincian Item Invoice", local.TotalInvoiceItems, host.TotalInvoiceItems),
            new("invoice_payments", "Pembayaran Invoice", local.TotalInvoicePayments, host.TotalInvoicePayments),
            new("master_invoice_items", "Master Item Invoice", local.TotalMasterInvoiceItems, host.TotalMasterInvoiceItems),
            new("documents", "Dokumen", local.TotalDocuments, host.TotalDocuments),
            new("messages", "Pesan", local.TotalMessages, host.TotalMessages),
            new("task_dependencies", "Ketergantungan Tugas (Gantt)", local.TotalTaskDependencies, host.TotalTaskDependencies),
            new("deliverable_sign_offs", "UAT & BAST Digital", local.TotalDeliverableSignOffs, host.TotalDeliverableSignOffs),
        };

        return new SyncCompareResult
        {
            Local = local,
            Host = host,
            Rows = rows,
            HasDifferences = rows.Any(r => r.Local != r.Host),
            LocalTotal = rows.Sum(r => r.Local),
            HostTotal = rows.Sum(r => r.Host),
            PushRisks = rows.Where(r => r.Host > r.Local).Select(r => r.Label).ToList(),
            PullRisks = rows.Where(r => r.Local > r.Host).Select(r => r.Label).ToList(),
            ComparedAt = DateTimeOffset.UtcNow
        };
    }
}
