using System.IO.Compression;
using System.Net;
using TrackerKerja.Application.DTOs;

namespace TrackerKerja.Infrastructure.Services;

public sealed record SyncDataBatchSlice(
    string DomainLabel,
    string PeriodLabel,
    int RecordCount,
    SyncDatabaseData Data
);

public sealed record SyncFileEntryPlan(
    string FullPath,
    string RelativeUploadPath,
    long SizeBytes,
    DateTimeOffset LastModifiedUtc
);

public sealed record SyncFileBatchSlice(
    string PeriodLabel,
    IReadOnlyList<SyncFileEntryPlan> Files,
    long TotalRawBytes,
    bool RequiresBinaryChunkStream
);

/// <summary>
/// Membagi payload sinkronisasi & impor berukuran besar menjadi batch terurut
/// berdasarkan Domain Data (urutan relasi FK) dan Rentang Waktu (bulanan yyyy-MM)
/// serta partisi berkas fisik agar tidak pernah melebihi batas System.Text.Json
/// ("The JSON value of length ... is too large and not supported") maupun batas HTTP proxy.
/// </summary>
public static class SyncBatchPlanner
{
    public const int DefaultMaxRecordsPerBatch = 1000;
    public const long DefaultMaxRawFileBatchBytes = 20L * 1024 * 1024;     // 20 MB (~27 MB Base64, jauh di bawah batas 166 MB System.Text.Json)
    public const long DefaultMaxSingleZipFileBytes = 85L * 1024 * 1024;    // 85 MB (~114 MB Base64; di atas ini dikirim via binary chunk stream)
    public const int BinaryStreamChunkSizeBytes = 15 * 1024 * 1024;        // 15 MB per binary chunk

    public static bool IsPayloadTooLargeError(
        Exception? ex,
        HttpStatusCode? statusCode = null,
        string? responseBody = null)
    {
        if (statusCode == HttpStatusCode.RequestEntityTooLarge)
        {
            return true;
        }

        var combined = $"{ex?.Message} {ex?.InnerException?.Message} {responseBody}";
        if (string.IsNullOrWhiteSpace(combined))
        {
            return false;
        }

        return combined.Contains("The JSON value of length", StringComparison.OrdinalIgnoreCase) ||
               combined.Contains("is too large and not supported", StringComparison.OrdinalIgnoreCase) ||
               combined.Contains("Request body too large", StringComparison.OrdinalIgnoreCase) ||
               combined.Contains("Payload Too Large", StringComparison.OrdinalIgnoreCase) ||
               combined.Contains("Maximum request length exceeded", StringComparison.OrdinalIgnoreCase) ||
               combined.Contains("413", StringComparison.OrdinalIgnoreCase) &&
               combined.Contains("large", StringComparison.OrdinalIgnoreCase) ||
               ex is OutOfMemoryException;
    }

    public static int CountTotalRecords(SyncDatabaseData d)
    {
        return d.Companies.Count + d.Roles.Count + d.Users.Count + d.UserRoles.Count +
               d.Categories.Count + d.MasterPriorities.Count + d.MasterStatuses.Count + d.MasterMilestones.Count +
               d.Clients.Count + d.MasterBadges.Count + d.UserBadges.Count + d.DailyCheckIns.Count +
               d.RewardItems.Count + d.RewardClaims.Count + d.EmailTemplates.Count + d.SystemSettings.Count +
               d.Announcements.Count + d.Projects.Count + d.Tasks.Count + d.Sessions.Count +
               d.Attendances.Count + d.Notes.Count + d.NoteAttachments.Count + d.Documents.Count +
               d.Messages.Count + d.IssueTickets.Count + d.IssueTicketComments.Count +
               d.Invoices.Count + d.InvoiceItems.Count + d.InvoicePayments.Count +
               d.MasterInvoiceItems.Count + d.MasterItemCategories.Count +
               d.TimesheetPeriods.Count + d.CompanyTimesheetConfigs.Count + d.Holidays.Count +
               d.TaskDependencies.Count + d.DeliverableSignOffs.Count + d.DeliverableSignOffHistories.Count;
    }

    public static IReadOnlyList<SyncDataBatchSlice> PartitionDataByDomainAndTime(
        SyncDatabaseData fullData,
        int maxRecordsPerBatch = DefaultMaxRecordsPerBatch)
    {
        if (maxRecordsPerBatch <= 0)
        {
            maxRecordsPerBatch = DefaultMaxRecordsPerBatch;
        }

        var slices = new List<SyncDataBatchSlice>();

        // =====================================================================
        // TIER 1: Master Data, Organisasi, Pengguna, Klien & Proyek
        // =====================================================================
        var coreMasterData = new SyncDatabaseData
        {
            Companies = fullData.Companies,
            Roles = fullData.Roles,
            Categories = fullData.Categories,
            MasterPriorities = fullData.MasterPriorities,
            MasterStatuses = fullData.MasterStatuses,
            MasterMilestones = fullData.MasterMilestones,
            MasterBadges = fullData.MasterBadges,
            RewardItems = fullData.RewardItems,
            EmailTemplates = fullData.EmailTemplates,
            SystemSettings = fullData.SystemSettings,
            MasterItemCategories = fullData.MasterItemCategories,
            MasterInvoiceItems = fullData.MasterInvoiceItems,
            CompanyTimesheetConfigs = fullData.CompanyTimesheetConfigs,
            Holidays = fullData.Holidays,
            TimesheetPeriods = fullData.TimesheetPeriods
        };

        var coreMasterCount = CountTotalRecords(coreMasterData);
        var identityAndProjectCount = fullData.Users.Count + fullData.UserRoles.Count + fullData.Clients.Count + fullData.Projects.Count;

        if (coreMasterCount + identityAndProjectCount > 0)
        {
            if (coreMasterCount + identityAndProjectCount <= maxRecordsPerBatch)
            {
                var combinedMaster = coreMasterData with
                {
                    Users = fullData.Users,
                    UserRoles = fullData.UserRoles,
                    Clients = fullData.Clients,
                    Projects = fullData.Projects
                };
                slices.Add(new SyncDataBatchSlice(
                    "Master, Organisasi & Proyek",
                    "Global",
                    coreMasterCount + identityAndProjectCount,
                    combinedMaster));
            }
            else
            {
                if (coreMasterCount > 0)
                {
                    slices.Add(new SyncDataBatchSlice("Master & Konfigurasi", "Global", coreMasterCount, coreMasterData));
                }

                // Users + UserRoles
                if (fullData.Users.Count > 0 || fullData.UserRoles.Count > 0)
                {
                    var rolesByUser = fullData.UserRoles
                        .GroupBy(ur => ur.UserId ?? string.Empty)
                        .ToDictionary(g => g.Key, g => g.ToList());
                    var matchedRoleUserIds = new HashSet<string>();

                    var userChunks = ChunkList(fullData.Users.OrderBy(u => u.CreatedAt).ToList(), maxRecordsPerBatch);
                    for (int idx = 0; idx < userChunks.Count; idx++)
                    {
                        var uChunk = userChunks[idx];
                        var rChunk = new List<UserRoleSyncDto>();
                        foreach (var u in uChunk)
                        {
                            if (rolesByUser.TryGetValue(u.Id, out var urs))
                            {
                                rChunk.AddRange(urs);
                                matchedRoleUserIds.Add(u.Id);
                            }
                        }
                        if (idx == userChunks.Count - 1)
                        {
                            // Include any remaining UserRoles
                            foreach (var kv in rolesByUser)
                            {
                                if (!matchedRoleUserIds.Contains(kv.Key))
                                {
                                    rChunk.AddRange(kv.Value);
                                }
                            }
                        }

                        var label = userChunks.Count > 1 ? $"Global (Part {idx + 1}/{userChunks.Count})" : "Global";
                        var sliceData = new SyncDatabaseData { Users = uChunk, UserRoles = rChunk };
                        slices.Add(new SyncDataBatchSlice("Pengguna & Hak Akses", label, CountTotalRecords(sliceData), sliceData));
                    }

                    if (fullData.Users.Count == 0 && fullData.UserRoles.Count > 0)
                    {
                        var sliceData = new SyncDatabaseData { UserRoles = fullData.UserRoles };
                        slices.Add(new SyncDataBatchSlice("Hak Akses Pengguna", "Global", fullData.UserRoles.Count, sliceData));
                    }
                }

                // Clients + Projects (partitioned by CreatedAt month if large)
                if (fullData.Clients.Count > 0)
                {
                    AddTimeChunkedSlices(
                        slices,
                        "Master Klien",
                        fullData.Clients,
                        c => FormatMonth(c.CreatedAt),
                        chunk => new SyncDatabaseData { Clients = chunk },
                        maxRecordsPerBatch);
                }

                if (fullData.Projects.Count > 0)
                {
                    AddTimeChunkedSlices(
                        slices,
                        "Data Proyek",
                        fullData.Projects,
                        p => FormatMonth(p.CreatedAt),
                        chunk => new SyncDatabaseData { Projects = chunk },
                        maxRecordsPerBatch);
                }
            }
        }

        // =====================================================================
        // TIER 2: Data Tugas & Sub-Tugas (Urutan Hierarki + Periode Waktu yyyy-MM)
        // =====================================================================
        if (fullData.Tasks.Count > 0)
        {
            var allTaskIds = fullData.Tasks.Select(t => t.Id).ToHashSet();
            var rootTasks = new List<TaskSyncDto>();
            var remainingSubtasks = new List<TaskSyncDto>();

            foreach (var t in fullData.Tasks)
            {
                if (!t.ParentTaskId.HasValue || !allTaskIds.Contains(t.ParentTaskId.Value) || t.ParentTaskId.Value == t.Id)
                {
                    rootTasks.Add(t);
                }
                else
                {
                    remainingSubtasks.Add(t);
                }
            }

            if (rootTasks.Count > 0)
            {
                AddTimeChunkedSlices(
                    slices,
                    "Data Tugas Utama",
                    rootTasks.OrderBy(t => t.CreatedAt).ThenBy(t => t.Id).ToList(),
                    t => FormatMonth(t.CreatedAt),
                    chunk => new SyncDatabaseData { Tasks = chunk },
                    maxRecordsPerBatch);
            }

            // Multi-level subtasks ordered breadth-first so parent always precedes child
            var emittedTaskIds = rootTasks.Select(t => t.Id).ToHashSet();
            int level = 1;
            while (remainingSubtasks.Count > 0)
            {
                var readyLevel = remainingSubtasks
                    .Where(t => t.ParentTaskId.HasValue && emittedTaskIds.Contains(t.ParentTaskId.Value))
                    .OrderBy(t => t.CreatedAt)
                    .ThenBy(t => t.Id)
                    .ToList();

                if (readyLevel.Count == 0)
                {
                    // Cycle fallback: emit remaining sorted by Id
                    readyLevel = remainingSubtasks.OrderBy(t => t.Id).ToList();
                }

                var domainName = level == 1 ? "Data Sub-Tugas" : $"Data Sub-Tugas (Level {level})";
                AddTimeChunkedSlices(
                    slices,
                    domainName,
                    readyLevel,
                    t => FormatMonth(t.CreatedAt),
                    chunk => new SyncDatabaseData { Tasks = chunk },
                    maxRecordsPerBatch);

                var readyIds = readyLevel.Select(t => t.Id).ToHashSet();
                foreach (var id in readyIds) emittedTaskIds.Add(id);
                remainingSubtasks.RemoveAll(t => readyIds.Contains(t.Id));
                level++;
            }
        }

        // =====================================================================
        // TIER 3: Aktivitas Operasional, Timesheet, Presensi, Catatan & Pesan per Periode yyyy-MM
        // =====================================================================
        AddOperationalActivityTimeSlices(slices, fullData, maxRecordsPerBatch);

        // =====================================================================
        // TIER 4: Tiket Kendala & Finansial Invoice per Periode yyyy-MM
        // =====================================================================
        AddTicketAndInvoiceTimeSlices(slices, fullData, maxRecordsPerBatch);

        return slices;
    }

    private static void AddOperationalActivityTimeSlices(
        List<SyncDataBatchSlice> slices,
        SyncDatabaseData fullData,
        int maxRecordsPerBatch)
    {
        var sessionsByMonth = GroupByMonth(fullData.Sessions, s => FormatMonth(s.StartTime));
        var attendancesByMonth = GroupByMonth(fullData.Attendances, a => FormatDateOnlyMonth(a.Date));
        var documentsByMonth = GroupByMonth(fullData.Documents, d => FormatMonth(d.CreatedAt));
        var messagesByMonth = GroupByMonth(fullData.Messages, m => FormatMonth(m.CreatedAt));
        var announcementsByMonth = GroupByMonth(fullData.Announcements, a => FormatMonth(a.CreatedAt));
        var userBadgesByMonth = GroupByMonth(fullData.UserBadges, ub => FormatMonth(ub.UnlockedAt));
        var checkInsByMonth = GroupByMonth(fullData.DailyCheckIns, c => FormatDateOnlyMonth(c.CheckInDate));
        var claimsByMonth = GroupByMonth(fullData.RewardClaims, rc => FormatMonth(rc.ClaimedAt));

        var noteMonthMap = fullData.Notes.ToDictionary(n => n.Id, n => FormatMonth(n.CreatedAt));
        var notesByMonth = GroupByMonth(fullData.Notes, n => FormatMonth(n.CreatedAt));
        var attachmentsByNoteId = fullData.NoteAttachments
            .GroupBy(att => att.NoteId)
            .ToDictionary(g => g.Key, g => g.ToList());
        var orphanAttachmentsByMonth = GroupByMonth(
            fullData.NoteAttachments.Where(att => !noteMonthMap.ContainsKey(att.NoteId)),
            att => FormatMonth(att.UploadedAt));

        var allMonths = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var k in sessionsByMonth.Keys) allMonths.Add(k);
        foreach (var k in attendancesByMonth.Keys) allMonths.Add(k);
        foreach (var k in notesByMonth.Keys) allMonths.Add(k);
        foreach (var k in orphanAttachmentsByMonth.Keys) allMonths.Add(k);
        foreach (var k in documentsByMonth.Keys) allMonths.Add(k);
        foreach (var k in messagesByMonth.Keys) allMonths.Add(k);
        foreach (var k in announcementsByMonth.Keys) allMonths.Add(k);
        foreach (var k in userBadgesByMonth.Keys) allMonths.Add(k);
        foreach (var k in checkInsByMonth.Keys) allMonths.Add(k);
        foreach (var k in claimsByMonth.Keys) allMonths.Add(k);

        foreach (var month in allMonths)
        {
            var mNotes = notesByMonth.GetValueOrDefault(month) ?? new List<WorkNoteSyncDto>();
            var mNoteAtts = new List<NoteAttachmentSyncDto>();
            foreach (var n in mNotes)
            {
                if (attachmentsByNoteId.TryGetValue(n.Id, out var nAtts))
                {
                    mNoteAtts.AddRange(nAtts);
                }
            }
            if (orphanAttachmentsByMonth.TryGetValue(month, out var orphans))
            {
                mNoteAtts.AddRange(orphans);
            }

            var monthData = new SyncDatabaseData
            {
                Sessions = sessionsByMonth.GetValueOrDefault(month) ?? new(),
                Attendances = attendancesByMonth.GetValueOrDefault(month) ?? new(),
                Notes = mNotes,
                NoteAttachments = mNoteAtts,
                Documents = documentsByMonth.GetValueOrDefault(month) ?? new(),
                Messages = messagesByMonth.GetValueOrDefault(month) ?? new(),
                Announcements = announcementsByMonth.GetValueOrDefault(month) ?? new(),
                UserBadges = userBadgesByMonth.GetValueOrDefault(month) ?? new(),
                DailyCheckIns = checkInsByMonth.GetValueOrDefault(month) ?? new(),
                RewardClaims = claimsByMonth.GetValueOrDefault(month) ?? new()
            };

            var monthCount = CountTotalRecords(monthData);
            if (monthCount == 0) continue;

            if (monthCount <= maxRecordsPerBatch)
            {
                slices.Add(new SyncDataBatchSlice("Aktivitas, Timesheet & Dokumen", month, monthCount, monthData));
            }
            else
            {
                // Pecah per sub-domain bila satu bulan memiliki volume data sangat besar
                EmitChunkedIfAny(slices, "Sesi Kerja (Timesheet)", month, monthData.Sessions, c => new SyncDatabaseData { Sessions = c }, maxRecordsPerBatch);
                EmitChunkedIfAny(slices, "Presensi Kehadiran", month, monthData.Attendances, c => new SyncDatabaseData { Attendances = c }, maxRecordsPerBatch);

                if (mNotes.Count > 0 || mNoteAtts.Count > 0)
                {
                    if (mNotes.Count > 0)
                    {
                        var noteChunks = ChunkList(mNotes, maxRecordsPerBatch);
                        for (int i = 0; i < noteChunks.Count; i++)
                        {
                            var nc = noteChunks[i];
                            var ac = new List<NoteAttachmentSyncDto>();
                            foreach (var n in nc)
                            {
                                if (attachmentsByNoteId.TryGetValue(n.Id, out var atts))
                                {
                                    ac.AddRange(atts);
                                }
                            }
                            if (i == noteChunks.Count - 1 && orphans != null)
                            {
                                ac.AddRange(orphans);
                            }
                            var pLabel = noteChunks.Count > 1 ? $"{month} (Part {i + 1}/{noteChunks.Count})" : month;
                            var sd = new SyncDatabaseData { Notes = nc, NoteAttachments = ac };
                            slices.Add(new SyncDataBatchSlice("Catatan & Lampiran", pLabel, CountTotalRecords(sd), sd));
                        }
                    }
                    else if (orphans != null && orphans.Count > 0)
                    {
                        EmitChunkedIfAny(slices, "Lampiran Catatan", month, orphans, c => new SyncDatabaseData { NoteAttachments = c }, maxRecordsPerBatch);
                    }
                }

                EmitChunkedIfAny(slices, "Dokumen Perusahaan", month, monthData.Documents, c => new SyncDatabaseData { Documents = c }, maxRecordsPerBatch);
                EmitChunkedIfAny(slices, "Pesan Internal", month, monthData.Messages, c => new SyncDatabaseData { Messages = c }, maxRecordsPerBatch);

                var miscData = new SyncDatabaseData
                {
                    Announcements = monthData.Announcements,
                    UserBadges = monthData.UserBadges,
                    DailyCheckIns = monthData.DailyCheckIns,
                    RewardClaims = monthData.RewardClaims
                };
                var miscCount = CountTotalRecords(miscData);
                if (miscCount > 0)
                {
                    slices.Add(new SyncDataBatchSlice("Gamifikasi & Pengumuman", month, miscCount, miscData));
                }
            }
        }
    }

    private static void AddTicketAndInvoiceTimeSlices(
        List<SyncDataBatchSlice> slices,
        SyncDatabaseData fullData,
        int maxRecordsPerBatch)
    {
        var ticketIdSet = fullData.IssueTickets.Select(t => t.Id).ToHashSet();
        var ticketsByMonth = GroupByMonth(fullData.IssueTickets, t => FormatMonth(t.CreatedAt));
        var commentsByTicketId = fullData.IssueTicketComments
            .Where(c => ticketIdSet.Contains(c.TicketId))
            .GroupBy(c => c.TicketId)
            .ToDictionary(g => g.Key, g => g.ToList());
        var orphanCommentsByMonth = GroupByMonth(
            fullData.IssueTicketComments.Where(c => !ticketIdSet.Contains(c.TicketId)),
            c => FormatMonth(c.CreatedAt));

        var invoiceIdSet = fullData.Invoices.Select(inv => inv.Id).ToHashSet();
        var invoicesByMonth = GroupByMonth(fullData.Invoices, inv => FormatMonth(inv.IssueDate != default ? inv.IssueDate : inv.CreatedAt));
        var itemsByInvoiceId = fullData.InvoiceItems
            .Where(it => invoiceIdSet.Contains(it.InvoiceId))
            .GroupBy(it => it.InvoiceId)
            .ToDictionary(g => g.Key, g => g.ToList());
        var orphanItems = fullData.InvoiceItems.Where(it => !invoiceIdSet.Contains(it.InvoiceId)).ToList();

        var paymentsByInvoiceId = fullData.InvoicePayments
            .Where(p => p.InvoiceId.HasValue && invoiceIdSet.Contains(p.InvoiceId.Value))
            .GroupBy(p => p.InvoiceId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());
        var standalonePaymentsByMonth = GroupByMonth(
            fullData.InvoicePayments.Where(p => !p.InvoiceId.HasValue || !invoiceIdSet.Contains(p.InvoiceId.Value)),
            p => FormatMonth(p.PaymentDate != default ? p.PaymentDate : p.CreatedAt));

        var allMonths = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var k in ticketsByMonth.Keys) allMonths.Add(k);
        foreach (var k in orphanCommentsByMonth.Keys) allMonths.Add(k);
        foreach (var k in invoicesByMonth.Keys) allMonths.Add(k);
        foreach (var k in standalonePaymentsByMonth.Keys) allMonths.Add(k);

        bool orphanItemsEmitted = false;
        foreach (var month in allMonths)
        {
            var mTickets = ticketsByMonth.GetValueOrDefault(month) ?? new List<IssueTicketSyncDto>();
            var mComments = new List<IssueTicketCommentSyncDto>();
            foreach (var t in mTickets)
            {
                if (commentsByTicketId.TryGetValue(t.Id, out var tcs))
                {
                    mComments.AddRange(tcs);
                }
            }
            if (orphanCommentsByMonth.TryGetValue(month, out var ocs))
            {
                mComments.AddRange(ocs);
            }

            var mInvoices = invoicesByMonth.GetValueOrDefault(month) ?? new List<InvoiceSyncDto>();
            var mItems = new List<InvoiceItemSyncDto>();
            var mPayments = new List<InvoicePaymentSyncDto>();
            foreach (var inv in mInvoices)
            {
                if (itemsByInvoiceId.TryGetValue(inv.Id, out var its))
                {
                    mItems.AddRange(its);
                }
                if (paymentsByInvoiceId.TryGetValue(inv.Id, out var pays))
                {
                    mPayments.AddRange(pays);
                }
            }
            if (standalonePaymentsByMonth.TryGetValue(month, out var spays))
            {
                mPayments.AddRange(spays);
            }
            if (!orphanItemsEmitted && orphanItems.Count > 0)
            {
                mItems.AddRange(orphanItems);
                orphanItemsEmitted = true;
            }

            var monthData = new SyncDatabaseData
            {
                IssueTickets = mTickets,
                IssueTicketComments = mComments,
                Invoices = mInvoices,
                InvoiceItems = mItems,
                InvoicePayments = mPayments
            };

            var count = CountTotalRecords(monthData);
            if (count == 0) continue;

            if (count <= maxRecordsPerBatch)
            {
                slices.Add(new SyncDataBatchSlice("Tiket & Finansial Invoice", month, count, monthData));
            }
            else
            {
                if (mTickets.Count > 0 || mComments.Count > 0)
                {
                    var sd = new SyncDatabaseData { IssueTickets = mTickets, IssueTicketComments = mComments };
                    slices.Add(new SyncDataBatchSlice("Tiket Kendala", month, CountTotalRecords(sd), sd));
                }
                if (mInvoices.Count > 0 || mItems.Count > 0 || mPayments.Count > 0)
                {
                    var invChunks = mInvoices.Count > 0 ? ChunkList(mInvoices, Math.Max(1, maxRecordsPerBatch / 3)) : new List<List<InvoiceSyncDto>>();
                    if (invChunks.Count > 0)
                    {
                        for (int i = 0; i < invChunks.Count; i++)
                        {
                            var ic = invChunks[i];
                            var itc = new List<InvoiceItemSyncDto>();
                            var pc = new List<InvoicePaymentSyncDto>();
                            foreach (var inv in ic)
                            {
                                if (itemsByInvoiceId.TryGetValue(inv.Id, out var its)) itc.AddRange(its);
                                if (paymentsByInvoiceId.TryGetValue(inv.Id, out var pays)) pc.AddRange(pays);
                            }
                            if (i == invChunks.Count - 1 && spays != null)
                            {
                                pc.AddRange(spays);
                            }
                            var pLabel = invChunks.Count > 1 ? $"{month} (Part {i + 1}/{invChunks.Count})" : month;
                            var sd = new SyncDatabaseData { Invoices = ic, InvoiceItems = itc, InvoicePayments = pc };
                            slices.Add(new SyncDataBatchSlice("Invoice & Pembayaran", pLabel, CountTotalRecords(sd), sd));
                        }
                    }
                    else
                    {
                        var sd = new SyncDatabaseData { InvoiceItems = mItems, InvoicePayments = mPayments };
                        slices.Add(new SyncDataBatchSlice("Pembayaran Invoice", month, CountTotalRecords(sd), sd));
                    }
                }
            }
        }

        if (!orphanItemsEmitted && orphanItems.Count > 0)
        {
            var sd = new SyncDatabaseData { InvoiceItems = orphanItems };
            slices.Add(new SyncDataBatchSlice("Rincian Item Invoice", "Global", orphanItems.Count, sd));
        }

        if (fullData.TaskDependencies.Count > 0 || fullData.DeliverableSignOffs.Count > 0 || fullData.DeliverableSignOffHistories.Count > 0)
        {
            var planningSignOffData = new SyncDatabaseData
            {
                TaskDependencies = fullData.TaskDependencies,
                DeliverableSignOffs = fullData.DeliverableSignOffs,
                DeliverableSignOffHistories = fullData.DeliverableSignOffHistories
            };
            slices.Add(new SyncDataBatchSlice("Gantt Dependencies & UAT/BAST Digital", "Global", CountTotalRecords(planningSignOffData), planningSignOffData));
        }
    }

    public static IReadOnlyList<SyncFileBatchSlice> PlanFileUploadBatches(
        string uploadBasePath,
        long maxRawBatchBytes = DefaultMaxRawFileBatchBytes,
        long maxSingleZipFileBytes = DefaultMaxSingleZipFileBytes)
    {
        var batches = new List<SyncFileBatchSlice>();
        if (string.IsNullOrWhiteSpace(uploadBasePath) || !Directory.Exists(uploadBasePath))
        {
            return batches;
        }

        if (maxRawBatchBytes <= 0) maxRawBatchBytes = DefaultMaxRawFileBatchBytes;
        if (maxSingleZipFileBytes < maxRawBatchBytes) maxSingleZipFileBytes = Math.Max(maxRawBatchBytes, DefaultMaxSingleZipFileBytes);

        var filePlans = Directory.GetFiles(uploadBasePath, "*.*", SearchOption.AllDirectories)
            .Where(fullPath => !fullPath.Contains($"{Path.DirectorySeparatorChar}.sync-checkpoints{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                            && !fullPath.Contains("/.sync-checkpoints/", StringComparison.OrdinalIgnoreCase))
            .Select(fullPath =>
            {
                var info = new FileInfo(fullPath);
                var relPath = Path.GetRelativePath(uploadBasePath, fullPath).Replace('\\', '/');
                var entryName = relPath.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase)
                    ? relPath
                    : $"uploads/{relPath}";
                return new SyncFileEntryPlan(
                    fullPath,
                    entryName,
                    info.Length,
                    new DateTimeOffset(info.LastWriteTimeUtc, TimeSpan.Zero));
            })
            .OrderBy(f => f.LastModifiedUtc)
            .ThenBy(f => f.RelativeUploadPath, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (filePlans.Count == 0)
        {
            return batches;
        }

        var byMonth = filePlans
            .GroupBy(f => FormatMonth(f.LastModifiedUtc))
            .OrderBy(g => g.Key, StringComparer.Ordinal);

        foreach (var monthGroup in byMonth)
        {
            var month = monthGroup.Key;
            var pending = new List<SyncFileEntryPlan>();
            long pendingBytes = 0;
            var monthSlices = new List<(List<SyncFileEntryPlan> Files, long Bytes, bool BinaryStream)>();

            foreach (var file in monthGroup)
            {
                if (file.SizeBytes > maxSingleZipFileBytes)
                {
                    if (pending.Count > 0)
                    {
                        monthSlices.Add((new List<SyncFileEntryPlan>(pending), pendingBytes, false));
                        pending.Clear();
                        pendingBytes = 0;
                    }
                    monthSlices.Add((new List<SyncFileEntryPlan> { file }, file.SizeBytes, true));
                    continue;
                }

                if (pending.Count > 0 && pendingBytes + file.SizeBytes > maxRawBatchBytes)
                {
                    monthSlices.Add((new List<SyncFileEntryPlan>(pending), pendingBytes, false));
                    pending.Clear();
                    pendingBytes = 0;
                }

                pending.Add(file);
                pendingBytes += file.SizeBytes;

                if (pendingBytes >= maxRawBatchBytes)
                {
                    monthSlices.Add((new List<SyncFileEntryPlan>(pending), pendingBytes, false));
                    pending.Clear();
                    pendingBytes = 0;
                }
            }

            if (pending.Count > 0)
            {
                monthSlices.Add((pending, pendingBytes, false));
            }

            for (int i = 0; i < monthSlices.Count; i++)
            {
                var s = monthSlices[i];
                var periodLabel = monthSlices.Count > 1
                    ? $"{month} (Part {i + 1}/{monthSlices.Count})"
                    : month;
                batches.Add(new SyncFileBatchSlice(periodLabel, s.Files, s.Bytes, s.BinaryStream));
            }
        }

        return batches;
    }

    public static async Task<string> BuildFilesZipBase64Async(IReadOnlyList<SyncFileEntryPlan> files)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var file in files)
            {
                if (!File.Exists(file.FullPath)) continue;
                var entry = zip.CreateEntry(file.RelativeUploadPath, CompressionLevel.Optimal);
                await using var src = File.OpenRead(file.FullPath);
                await using var dst = entry.Open();
                await src.CopyToAsync(dst);
            }
        }
        return Convert.ToBase64String(ms.ToArray());
    }

    private static void AddTimeChunkedSlices<T>(
        List<SyncDataBatchSlice> slices,
        string domainLabel,
        IReadOnlyList<T> items,
        Func<T, string> monthSelector,
        Func<List<T>, SyncDatabaseData> dataFactory,
        int maxRecordsPerBatch)
    {
        var byMonth = GroupByMonth(items, monthSelector);
        foreach (var month in byMonth.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            EmitChunkedIfAny(slices, domainLabel, month, byMonth[month], dataFactory, maxRecordsPerBatch);
        }
    }

    private static void EmitChunkedIfAny<T>(
        List<SyncDataBatchSlice> slices,
        string domainLabel,
        string month,
        List<T> items,
        Func<List<T>, SyncDatabaseData> dataFactory,
        int maxRecordsPerBatch)
    {
        if (items == null || items.Count == 0) return;
        var chunks = ChunkList(items, maxRecordsPerBatch);
        for (int i = 0; i < chunks.Count; i++)
        {
            var periodLabel = chunks.Count > 1 ? $"{month} (Part {i + 1}/{chunks.Count})" : month;
            var data = dataFactory(chunks[i]);
            slices.Add(new SyncDataBatchSlice(domainLabel, periodLabel, chunks[i].Count, data));
        }
    }

    private static Dictionary<string, List<T>> GroupByMonth<T>(IEnumerable<T> items, Func<T, string> monthSelector)
    {
        var dict = new Dictionary<string, List<T>>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            var m = monthSelector(item);
            if (!dict.TryGetValue(m, out var list))
            {
                list = new List<T>();
                dict[m] = list;
            }
            list.Add(item);
        }
        return dict;
    }

    private static List<List<T>> ChunkList<T>(IReadOnlyList<T> source, int chunkSize)
    {
        var result = new List<List<T>>();
        if (source.Count == 0) return result;
        for (int i = 0; i < source.Count; i += chunkSize)
        {
            var count = Math.Min(chunkSize, source.Count - i);
            var chunk = new List<T>(count);
            for (int j = 0; j < count; j++)
            {
                chunk.Add(source[i + j]);
            }
            result.Add(chunk);
        }
        return result;
    }

    private static string FormatMonth(DateTimeOffset dt)
    {
        if (dt == default || dt.Year <= 1900)
        {
            return "Tanpa-Tanggal";
        }
        return dt.UtcDateTime.ToString("yyyy-MM");
    }

    private static string FormatDateOnlyMonth(DateOnly d)
    {
        if (d == default || d.Year <= 1900)
        {
            return "Tanpa-Tanggal";
        }
        return $"{d.Year:D4}-{d.Month:D2}";
    }
}
