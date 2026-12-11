using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Domain.Enums;
using TrackerKerja.Infrastructure.Persistence;

namespace TrackerKerja.Infrastructure.Services;

public class ClosedXmlExportService : IExcelExportService
{
    private readonly AppDbContext _context;

    public ClosedXmlExportService(AppDbContext context)
    {
        _context = context;
    }

    private static void SafeAdjustColumns(IXLWorksheet ws, int? maxColumns = null)
    {
        try
        {
            if (maxColumns.HasValue)
            {
                ws.Columns(1, maxColumns.Value).AdjustToContents();
            }
            else
            {
                ws.Columns().AdjustToContents();
            }
        }
        catch
        {
            // Fallback for headless Linux environments without Calibri / system fonts installed
            var lastCol = maxColumns ?? ws.LastColumnUsed()?.ColumnNumber() ?? 10;
            var lastRow = Math.Min(ws.LastRowUsed()?.RowNumber() ?? 1, 200);
            for (int c = 1; c <= lastCol; c++)
            {
                int maxLen = 10;
                for (int r = 1; r <= lastRow; r++)
                {
                    var val = ws.Cell(r, c).GetString();
                    if (val != null && val.Length > maxLen)
                    {
                        maxLen = val.Length;
                    }
                }
                ws.Column(c).Width = Math.Clamp(maxLen + 4, 12, 55);
            }
        }
    }

    public async Task<byte[]> GenerateTimesheetExcelAsync(TimesheetExportFilter filter, int? companyId)
    {
        var query = _context.Sessions
            .IgnoreQueryFilters()
            .Include(s => s.Task).ThenInclude(t => t.Project)
            .Include(s => s.User)
            .AsNoTracking()
            .AsQueryable();

        if (companyId.HasValue)
        {
            var cid = companyId.Value;
            query = query.Where(s =>
                s.Task.CompanyId == cid ||
                (s.Task.Project != null && s.Task.Project.CompanyId == cid) ||
                (s.User != null && s.User.CompanyId == cid));
        }

        if (filter.ProjectId.HasValue)
        {
            query = query.Where(s => s.Task.ProjectId == filter.ProjectId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.UserId))
        {
            query = query.Where(s => s.UserId == filter.UserId);
        }

        if (filter.StartDate.HasValue)
        {
            query = query.Where(s => s.StartTime >= filter.StartDate.Value);
        }

        if (filter.EndDate.HasValue)
        {
            query = query.Where(s => s.StartTime <= filter.EndDate.Value);
        }

        var sessions = await query.OrderByDescending(s => s.StartTime).ToListAsync();

        // Fallback: jika belum ada sesi timer manual tetapi ada data task pada daftar timesheet,
        // bentuk sesi kerja otomatis dari task agar file ekspor tetap berisi data tugas.
        if (sessions.Count == 0)
        {
            var tasksQuery = _context.Tasks
                .IgnoreQueryFilters()
                .Include(t => t.Project)
                .Include(t => t.AssignedToUser)
                .AsNoTracking()
                .AsQueryable();

            if (companyId.HasValue)
            {
                var cid = companyId.Value;
                tasksQuery = tasksQuery.Where(t =>
                    t.CompanyId == cid ||
                    (t.Project != null && t.Project.CompanyId == cid));
            }

            if (filter.ProjectId.HasValue)
            {
                tasksQuery = tasksQuery.Where(t => t.ProjectId == filter.ProjectId.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.UserId))
            {
                tasksQuery = tasksQuery.Where(t => t.AssignedToUserId == filter.UserId);
            }

            if (filter.StartDate.HasValue)
            {
                tasksQuery = tasksQuery.Where(t => (t.DueDate ?? t.StartDate ?? t.CreatedAt) >= filter.StartDate.Value);
            }

            if (filter.EndDate.HasValue)
            {
                tasksQuery = tasksQuery.Where(t => (t.DueDate ?? t.StartDate ?? t.CreatedAt) <= filter.EndDate.Value);
            }

            var fallbackTasks = await tasksQuery.OrderByDescending(t => t.DueDate ?? t.CreatedAt).ToListAsync();
            sessions = fallbackTasks.Select(t =>
            {
                var anchor = t.StartDate ?? t.DueDate ?? t.CreatedAt;
                var start = new DateTimeOffset(anchor.Year, anchor.Month, anchor.Day, 8, 30, 0, anchor.Offset);
                var durSecs = t.Status == Domain.Enums.TaskStatus.Done ? 28800L : Math.Max(3600L, (long)Math.Round(28800.0 * Math.Max(25, t.Progress) / 100.0));
                return new WorkSession
                {
                    Id = t.Id,
                    TaskId = t.Id,
                    Task = t,
                    UserId = t.AssignedToUserId ?? "unassigned",
                    User = t.AssignedToUser,
                    StartTime = start,
                    EndTime = start.AddSeconds(durSecs),
                    Duration = durSecs,
                    Notes = t.Solution ?? t.Description ?? $"Pengerjaan tugas: {t.Title}"
                };
            }).ToList();
        }

        using var workbook = new XLWorkbook();

        // =========================================================================
        // SHEET 1: Rincian Sesi Harian
        // =========================================================================
        var wsDaily = workbook.Worksheets.Add("Rincian Sesi Harian");

        wsDaily.Cell(1, 1).Value = "LAPORAN RINCIAN TIMESHEET KERJA";
        wsDaily.Cell(1, 1).Style.Font.Bold = true;
        wsDaily.Cell(1, 1).Style.Font.FontSize = 14;
        wsDaily.Cell(1, 1).Style.Font.FontColor = XLColor.Indigo;

        string[] dailyHeaders = { "No", "Tanggal", "Tugas", "Proyek", "PIC", "Mulai", "Selesai", "Durasi (Jam)", "Catatan" };
        for (int i = 0; i < dailyHeaders.Length; i++)
        {
            var cell = wsDaily.Cell(3, i + 1);
            cell.Value = dailyHeaders[i];
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#4F46E5");
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        int rowDaily = 4;
        foreach (var s in sessions)
        {
            double hours = Math.Round(s.Duration / 3600.0, 2);

            wsDaily.Cell(rowDaily, 1).Value = rowDaily - 3;
            wsDaily.Cell(rowDaily, 2).Value = s.StartTime.ToString("yyyy-MM-dd");
            wsDaily.Cell(rowDaily, 3).Value = s.Task.Title;
            wsDaily.Cell(rowDaily, 4).Value = s.Task.Project?.Name ?? "-";
            wsDaily.Cell(rowDaily, 5).Value = s.User?.FullName ?? s.UserId;
            wsDaily.Cell(rowDaily, 6).Value = s.StartTime.ToString("HH:mm");
            wsDaily.Cell(rowDaily, 7).Value = s.EndTime.HasValue ? s.EndTime.Value.ToString("HH:mm") : "Aktif";
            wsDaily.Cell(rowDaily, 8).Value = hours;
            wsDaily.Cell(rowDaily, 9).Value = s.Notes ?? "-";
            rowDaily++;
        }

        if (sessions.Count > 0)
        {
            wsDaily.Cell(rowDaily, 7).Value = "TOTAL JAM:";
            wsDaily.Cell(rowDaily, 7).Style.Font.Bold = true;
            wsDaily.Cell(rowDaily, 8).FormulaA1 = $"SUM(H4:H{rowDaily - 1})";
            wsDaily.Cell(rowDaily, 8).Style.Font.Bold = true;
            wsDaily.Cell(rowDaily, 8).Style.Fill.BackgroundColor = XLColor.FromHtml("#EEF2FF");
        }

        SafeAdjustColumns(wsDaily);

        // =========================================================================
        // SHEET 2: Rekapitulasi Proyek & Man-Days
        // =========================================================================
        var wsProject = workbook.Worksheets.Add("Rekapitulasi Proyek");

        wsProject.Cell(1, 1).Value = "REKAPITULASI PROYEK & MAN-DAYS (MD)";
        wsProject.Cell(1, 1).Style.Font.Bold = true;
        wsProject.Cell(1, 1).Style.Font.FontSize = 14;
        wsProject.Cell(1, 1).Style.Font.FontColor = XLColor.Indigo;

        string[] projectHeaders = { "No", "Nama Proyek", "Total Sesi", "Total Jam Kerja", "Man-Days (8 Jam/Hari)" };
        for (int i = 0; i < projectHeaders.Length; i++)
        {
            var cell = wsProject.Cell(3, i + 1);
            cell.Value = projectHeaders[i];
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#4F46E5");
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        var projectGroups = sessions
            .GroupBy(s => s.Task.Project?.Name ?? "Tanpa Proyek")
            .OrderByDescending(g => g.Sum(x => x.Duration))
            .ToList();

        int rowProj = 4;
        foreach (var grp in projectGroups)
        {
            double totalHours = Math.Round(grp.Sum(x => x.Duration) / 3600.0, 2);
            double manDays = Math.Round(totalHours / 8.0, 2);

            wsProject.Cell(rowProj, 1).Value = rowProj - 3;
            wsProject.Cell(rowProj, 2).Value = grp.Key;
            wsProject.Cell(rowProj, 3).Value = grp.Count();
            wsProject.Cell(rowProj, 4).Value = totalHours;
            wsProject.Cell(rowProj, 5).Value = manDays;
            rowProj++;
        }

        if (projectGroups.Count > 0)
        {
            wsProject.Cell(rowProj, 2).Value = "TOTAL REKAP:";
            wsProject.Cell(rowProj, 2).Style.Font.Bold = true;
            wsProject.Cell(rowProj, 4).FormulaA1 = $"SUM(D4:D{rowProj - 1})";
            wsProject.Cell(rowProj, 4).Style.Font.Bold = true;
            wsProject.Cell(rowProj, 5).FormulaA1 = $"SUM(E4:E{rowProj - 1})";
            wsProject.Cell(rowProj, 5).Style.Font.Bold = true;
        }

        SafeAdjustColumns(wsProject);

        // =========================================================================
        // SHEET 3: Kontribusi Anggota Tim
        // =========================================================================
        var wsMember = workbook.Worksheets.Add("Kontribusi Anggota");

        wsMember.Cell(1, 1).Value = "KONTRIBUSI JAM KERJA ANGGOTA TIM";
        wsMember.Cell(1, 1).Style.Font.Bold = true;
        wsMember.Cell(1, 1).Style.Font.FontSize = 14;
        wsMember.Cell(1, 1).Style.Font.FontColor = XLColor.Indigo;

        string[] memberHeaders = { "No", "Nama Personel", "Total Sesi", "Total Jam Kerja", "Rata-rata Jam/Sesi" };
        for (int i = 0; i < memberHeaders.Length; i++)
        {
            var cell = wsMember.Cell(3, i + 1);
            cell.Value = memberHeaders[i];
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#4F46E5");
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        var memberGroups = sessions
            .GroupBy(s => s.User?.FullName ?? s.UserId)
            .OrderByDescending(g => g.Sum(x => x.Duration))
            .ToList();

        int rowMem = 4;
        foreach (var grp in memberGroups)
        {
            double totalHours = Math.Round(grp.Sum(x => x.Duration) / 3600.0, 2);
            double avgHours = grp.Any() ? Math.Round(totalHours / grp.Count(), 2) : 0.0;

            wsMember.Cell(rowMem, 1).Value = rowMem - 3;
            wsMember.Cell(rowMem, 2).Value = grp.Key;
            wsMember.Cell(rowMem, 3).Value = grp.Count();
            wsMember.Cell(rowMem, 4).Value = totalHours;
            wsMember.Cell(rowMem, 5).Value = avgHours;
            rowMem++;
        }

        SafeAdjustColumns(wsMember);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<byte[]> GenerateTasksExcelAsync(
        TaskExportFilterDto filter,
        int? companyId,
        string currentUserId,
        bool isAdmin,
        bool isProjectManager = false,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Tasks
            .IgnoreQueryFilters()
            .Include(t => t.Project)
            .Include(t => t.Category)
            .Include(t => t.AssignedToUser)
            .Include(t => t.ParentTask)
            .Include(t => t.Sessions)
            .AsNoTracking()
            .AsQueryable();

        // 1. Company & Project RBAC Scoping
        if (isAdmin)
        {
            // Administrator memiliki full akses keseluruhan perusahaan berdasarkan task dan proyek.
            // Filter per perusahaan hanya jika dispesifikasikan (lewat filter.CompanyId atau companyId).
            var targetCompanyId = filter.CompanyId ?? companyId;
            if (targetCompanyId.HasValue)
            {
                query = query.Where(t => t.CompanyId == targetCompanyId.Value || (t.Project != null && t.Project.CompanyId == targetCompanyId.Value));
            }
        }
        else if (isProjectManager)
        {
            // Project Manager hanya dapat melakukan export khusus untuk proyek dan perusahaannya sendiri
            if (companyId.HasValue)
            {
                query = query.Where(t => t.CompanyId == companyId.Value || (t.Project != null && t.Project.CompanyId == companyId.Value));
            }

            // Batasi hanya untuk proyek yang dia kelola / p.ProjectManagerId == currentUserId atau proyek di perusahaannya jika tidak ada PM lain
            query = query.Where(t => t.ProjectId.HasValue &&
                (t.Project!.ProjectManagerId == currentUserId || (companyId.HasValue && t.Project.CompanyId == companyId.Value && (t.Project.ProjectManagerId == null || t.Project.ProjectManagerId == currentUserId))));
        }
        else
        {
            // Staf/Developer: dibatasi hanya tugas yang ditugaskan ke dirinya dan perusahaannya
            if (companyId.HasValue)
            {
                query = query.Where(t => t.CompanyId == companyId.Value || (t.Project != null && t.Project.CompanyId == companyId.Value));
            }
            query = query.Where(t => t.AssignedToUserId == currentUserId);
        }

        // 2. Personal / User Scope (jika user memilih cakupan "mine")
        if (filter.Scope?.ToLowerInvariant() == "mine")
        {
            query = query.Where(t => t.AssignedToUserId == currentUserId);
        }

        // 3. Project Filter
        if (filter.ProjectId.HasValue)
        {
            query = query.Where(t => t.ProjectId == filter.ProjectId.Value);
        }

        // 4. Status Filter
        if (filter.Status.HasValue)
        {
            var targetStatus = (Domain.Enums.TaskStatus)filter.Status.Value;
            query = query.Where(t => t.Status == targetStatus);
        }

        // 5. Date Filter
        if (filter.StartDate.HasValue && filter.EndDate.HasValue &&
            filter.StartDate.Value.Date == filter.EndDate.Value.Date)
        {
            var dayStart = new DateTimeOffset(filter.StartDate.Value.Year, filter.StartDate.Value.Month, filter.StartDate.Value.Day, 0, 0, 0, TimeSpan.Zero);
            var dayEnd = dayStart.AddDays(1).AddTicks(-1);

            query = query.Where(t =>
                (t.StartDate.HasValue && t.StartDate.Value <= dayEnd && (t.DueDate == null || t.DueDate.Value >= dayStart)) ||
                (t.DueDate.HasValue && t.DueDate.Value >= dayStart && t.DueDate.Value <= dayEnd) ||
                (t.CreatedAt >= dayStart && t.CreatedAt <= dayEnd) ||
                (t.UpdatedAt >= dayStart && t.UpdatedAt <= dayEnd) ||
                t.Sessions.Any(s => s.StartTime >= dayStart && s.StartTime <= dayEnd)
            );
        }
        else
        {
            if (filter.StartDate.HasValue)
            {
                query = query.Where(t => (t.DueDate ?? t.StartDate ?? t.CreatedAt) >= filter.StartDate.Value);
            }

            if (filter.EndDate.HasValue)
            {
                query = query.Where(t => (t.DueDate ?? t.StartDate ?? t.CreatedAt) <= filter.EndDate.Value);
            }
        }

        var tasks = await query.OrderBy(t => t.DueDate ?? t.CreatedAt).ToListAsync(cancellationToken);

        var isArms = filter.Format?.ToLowerInvariant() == "arms";
        using var workbook = isArms ? LoadOrCreateArmsWorkbook() : new XLWorkbook();

        if (isArms)
        {
            await PopulateArmsWorkbookAsync(workbook, tasks, filter, companyId, cancellationToken);
        }
        else
        {
            BuildStandardWorkbook(workbook, tasks, filter);
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private record TaskSpreadsheetRow(
        string ProjectName,
        string RequirementCode,
        string Title,
        string Status,
        string Priority,
        string JenisTask,
        string ModuleName,
        string BugType,
        int Progress,
        string StartDateStr,
        string DueDateStr,
        string CompletedDateStr,
        string DevEmails,
        string BaEmails,
        string InfraEmails,
        string MdEmails,
        string TesterEmails,
        string TwEmails,
        string QaEmails,
        string SaEmails,
        string Kendala,
        string Solusi,
        string TaskCode,
        string Milestone
    );

    private static TaskSpreadsheetRow MapTaskToSpreadsheetRow(WorkTask t)
    {
        var projectName = t.Project?.Name ?? "General";

        // requirement_code: hanya diisi bila ada kode eksplisit di Tags (tidak mengarang REQ-xxxx atau memasangkan kolom Lookup yang independen)
        string reqCode = "";
        if (!string.IsNullOrWhiteSpace(t.Tags))
        {
            var explicitReq = Regex.Match(t.Tags, @"req:([^\s,;]+)", RegexOptions.IgnoreCase);
            if (explicitReq.Success)
            {
                reqCode = explicitReq.Groups[1].Value.Trim();
            }
            else
            {
                var codeMatch = Regex.Match(t.Tags, @"(REQ|BRD|DC|FR)-[^\s,;]+", RegexOptions.IgnoreCase);
                if (codeMatch.Success)
                {
                    reqCode = codeMatch.Value.Trim();
                }
            }
        }

        // Status: TODO, IN_PROGRESS, IN_REVIEW, DONE
        string status = t.Status switch
        {
            Domain.Enums.TaskStatus.Done => "DONE",
            Domain.Enums.TaskStatus.InProgress => "IN_PROGRESS",
            Domain.Enums.TaskStatus.Review => "IN_REVIEW",
            _ => "TODO"
        };

        // Priority: LOW, MEDIUM, HIGH, CRITICAL
        string priority = t.Priority switch
        {
            TaskPriority.Low => "LOW",
            TaskPriority.Medium => "MEDIUM",
            TaskPriority.High => "HIGH",
            _ => "CRITICAL"
        };

        // Jenis Task: NEW_APPLICATION, ENHANCEMENT, BUG, MAINTENANCE, MIGRATION
        string jenisTask = "ENHANCEMENT";
        var catName = (t.Category?.Name ?? "").ToLowerInvariant();
        var titleLower = t.Title.ToLowerInvariant();
        var tagsLower = (t.Tags ?? "").ToLowerInvariant();

        if (catName.Contains("new") || catName.Contains("baru") || tagsLower.Contains("new_application"))
        {
            jenisTask = "NEW_APPLICATION";
        }
        else if (catName.Contains("bug") || titleLower.Contains("bug") || titleLower.Contains("fix") || tagsLower.Contains("bug"))
        {
            jenisTask = "BUG";
        }
        else if (catName.Contains("maint") || catName.Contains("sla") || tagsLower.Contains("maintenance"))
        {
            jenisTask = "MAINTENANCE";
        }
        else if (catName.Contains("migrat") || tagsLower.Contains("migration"))
        {
            jenisTask = "MIGRATION";
        }

        // Module Name: gunakan Milestone atau Category; kosong ("") bila keduanya tidak diisi (sesuai format ARMS)
        string moduleName = !string.IsNullOrWhiteSpace(t.Milestone)
            ? t.Milestone.Trim()
            : (!string.IsNullOrWhiteSpace(t.Category?.Name) ? t.Category.Name.Trim() : "");

        // Bug Type
        string bugType = "";
        if (jenisTask == "BUG")
        {
            bugType = "FUNCTIONAL_BUG";
            if (tagsLower.Contains("ui_bug") || titleLower.Contains("ui")) bugType = "UI_BUG";
            else if (tagsLower.Contains("integration_bug") || titleLower.Contains("api")) bugType = "INTEGRATION_BUG";
            else if (tagsLower.Contains("data_bug") || titleLower.Contains("data")) bugType = "DATA_BUG";
            else if (tagsLower.Contains("performance_bug") || titleLower.Contains("perf")) bugType = "PERFORMANCE_BUG";
            else if (tagsLower.Contains("security_bug") || titleLower.Contains("security")) bugType = "SECURITY_BUG";
        }

        int progress = status == "DONE" ? 100 : Math.Clamp(t.Progress, 0, 100);

        var startDateStr = (t.StartDate ?? t.CreatedAt).ToString("yyyy-MM-dd");
        var dueDateStr = (t.DueDate ?? t.StartDate ?? t.CreatedAt).ToString("yyyy-MM-dd");
        var completedDateStr = (status == "DONE" || progress == 100)
            ? (t.DueDate ?? t.UpdatedAt).ToString("yyyy-MM-dd")
            : "";

        string devEmails = "";
        string baEmails = "";
        string infraEmails = "";
        string mdEmails = "";
        string testerEmails = "";
        string twEmails = "";
        string qaEmails = "";
        string saEmails = "";

        var assignedEmail = t.AssignedToUser?.Email?.Trim();
        var jobTitle = (t.AssignedToUser?.JobTitle ?? "").ToLowerInvariant();

        if (!string.IsNullOrEmpty(assignedEmail))
        {
            if (titleLower.Contains("(ba)")) baEmails = assignedEmail;
            else if (titleLower.Contains("(sa)")) saEmails = assignedEmail;
            else if (titleLower.Contains("(tw)")) twEmails = assignedEmail;
            else if (titleLower.Contains("(qa)")) qaEmails = assignedEmail;
            else if (titleLower.Contains("(tester)")) testerEmails = assignedEmail;
            else if (titleLower.Contains("(infra)")) infraEmails = assignedEmail;
            else if (titleLower.Contains("(md)") || titleLower.Contains("(dba)")) mdEmails = assignedEmail;
            else if (titleLower.Contains("(dev)")) devEmails = assignedEmail;
            else if (jobTitle.Contains("business analyst") || Regex.IsMatch(jobTitle, @"\bba\b")) baEmails = assignedEmail;
            else if (jobTitle.Contains("system analyst") || Regex.IsMatch(jobTitle, @"\bsa\b")) saEmails = assignedEmail;
            else if (jobTitle.Contains("technical writer") || jobTitle.Contains("documentation") || Regex.IsMatch(jobTitle, @"\btw\b")) twEmails = assignedEmail;
            else if (jobTitle.Contains("quality") || Regex.IsMatch(jobTitle, @"\bqa\b")) qaEmails = assignedEmail;
            else if (jobTitle.Contains("tester") || jobTitle.Contains("testing")) testerEmails = assignedEmail;
            else if (jobTitle.Contains("infra") || jobTitle.Contains("devops") || jobTitle.Contains("cloud") || jobTitle.Contains("network")) infraEmails = assignedEmail;
            else if (jobTitle.Contains("database") || jobTitle.Contains("master data") || Regex.IsMatch(jobTitle, @"\bdba\b")) mdEmails = assignedEmail;
            else devEmails = assignedEmail;
        }

        // task_code: hanya diisi bila ada kode eksplisit di Tags (kosongkan sel bila belum ada, sesuai format ARMS)
        string taskCode = "";
        if (!string.IsNullOrWhiteSpace(t.Tags))
        {
            var match = Regex.Match(t.Tags, @"code:([^\s,;]+)", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                taskCode = match.Groups[1].Value.Trim();
            }
        }

        return new TaskSpreadsheetRow(
            projectName,
            reqCode,
            t.Title,
            status,
            priority,
            jenisTask,
            moduleName,
            bugType,
            progress,
            startDateStr,
            dueDateStr,
            completedDateStr,
            devEmails,
            baEmails,
            infraEmails,
            mdEmails,
            testerEmails,
            twEmails,
            qaEmails,
            saEmails,
            t.Obstacle ?? "",
            t.Solution ?? "",
            taskCode,
            t.Milestone ?? ""
        );
    }

    private static void BuildStandardWorkbook(XLWorkbook workbook, List<Domain.Entities.WorkTask> tasks, TaskExportFilterDto filter)
    {
        var ws = workbook.Worksheets.Add("Daftar Tugas");

        ws.Cell(1, 1).Value = "LAPORAN DAFTAR TUGAS OPERASIONAL";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(1, 1).Style.Font.FontColor = XLColor.FromHtml("#4F46E5");

        string[] headers = { "No", "Proyek", "Judul Tugas", "Prioritas", "Status", "Progres (%)", "PIC", "Tenggat Waktu", "Kendala & Solusi" };
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(3, i + 1);
            cell.Value = headers[i];
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#4F46E5");
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        int row = 4;
        for (int i = 0; i < tasks.Count; i++)
        {
            var t = tasks[i];
            ws.Cell(row, 1).Value = i + 1;
            ws.Cell(row, 2).Value = t.Project?.Name ?? "General";
            ws.Cell(row, 3).Value = t.Title;
            ws.Cell(row, 4).Value = t.Priority.ToString();
            ws.Cell(row, 5).Value = t.Status.ToString();
            ws.Cell(row, 6).Value = t.Progress;
            ws.Cell(row, 7).Value = t.AssignedToUser?.FullName ?? "Belum Ditugaskan";
            ws.Cell(row, 8).Value = t.DueDate.HasValue ? t.DueDate.Value.ToString("yyyy-MM-dd") : "-";

            var obstacleSolution = "";
            if (!string.IsNullOrWhiteSpace(t.Obstacle))
            {
                obstacleSolution += $"[Kendala: {t.Obstacle}] ";
            }
            if (!string.IsNullOrWhiteSpace(t.Solution))
            {
                obstacleSolution += $"[Solusi: {t.Solution}]";
            }
            ws.Cell(row, 9).Value = string.IsNullOrWhiteSpace(obstacleSolution) ? "-" : obstacleSolution.Trim();

            if (row % 2 == 1)
            {
                ws.Row(row).Style.Fill.BackgroundColor = XLColor.FromHtml("#F8FAFC");
            }

            row++;
        }

        SafeAdjustColumns(ws);
    }

    private static string? ResolveArmsTemplatePath()
    {
        var candidates = new[]
        {
            Path.Combine(Directory.GetCurrentDirectory(), "uploads", "templates", "task_tracker_company_export_template.xlsx"),
            Path.Combine(AppContext.BaseDirectory, "uploads", "templates", "task_tracker_company_export_template.xlsx"),
            Path.Combine(Directory.GetCurrentDirectory(), "..", "uploads", "templates", "task_tracker_company_export_template.xlsx"),
            Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "uploads", "templates", "task_tracker_company_export_template.xlsx"),
            Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "uploads", "templates", "task_tracker_company_export_template.xlsx"),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "uploads", "templates", "task_tracker_company_export_template.xlsx"),
            Path.Combine(Directory.GetCurrentDirectory(), "Sample Source DB", "task_tracker_company_export_Start_2026-11-13 (2).xlsx"),
            Path.Combine(AppContext.BaseDirectory, "Sample Source DB", "task_tracker_company_export_Start_2026-11-13 (2).xlsx"),
            Path.Combine(Directory.GetCurrentDirectory(), "..", "Sample Source DB", "task_tracker_company_export_Start_2026-11-13 (2).xlsx"),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Sample Source DB", "task_tracker_company_export_Start_2026-11-13 (2).xlsx"),
        };

        foreach (var c in candidates)
        {
            if (File.Exists(c)) return c;
        }

        return null;
    }

    private static XLWorkbook LoadOrCreateArmsWorkbook()
    {
        var templatePath = ResolveArmsTemplatePath();
        if (!string.IsNullOrEmpty(templatePath) && File.Exists(templatePath))
        {
            try
            {
                return new XLWorkbook(templatePath);
            }
            catch
            {
                // Fallback if template file is locked or corrupt
            }
        }

        return CreateFreshArmsWorkbook();
    }

    private static XLWorkbook CreateFreshArmsWorkbook()
    {
        var wb = new XLWorkbook();

        // 1. Template Sheet (23 Columns, Freeze Row 1 at A2)
        var wsTemplate = wb.Worksheets.Add("Template");
        wsTemplate.SheetView.FreezeRows(1);

        string[] headers =
        {
            "project_name", "requirement_code", "title", "status", "priority",
            "jenis_task", "module_name", "bug_type", "progress", "start_date",
            "due_date", "completed_date", "developer_emails", "ba_emails",
            "infra_emails", "master_data_emails", "tester_emails", "technical_writer_emails",
            "quality_assurance_emails", "system_analyst_emails", "kendala", "solusi", "task_code"
        };

        for (int i = 0; i < headers.Length; i++)
        {
            var cell = wsTemplate.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontName = "Calibri";
            cell.Style.Font.FontSize = 11;
        }

        // 2. Lookup Sheet (Hidden, sesuai format resmi ARMS)
        var wsLookup = wb.Worksheets.Add("Lookup");
        wsLookup.Visibility = XLWorksheetVisibility.Hidden;
        wsLookup.Cell(1, 1).Value = "project_name";
        wsLookup.Cell(1, 1).Style.Font.Bold = true;
        wsLookup.Cell(1, 1).Style.Font.FontName = "Calibri";
        wsLookup.Cell(1, 1).Style.Font.FontSize = 11;
        wsLookup.Cell(1, 2).Value = "requirement_code";
        wsLookup.Cell(1, 2).Style.Font.Bold = true;
        wsLookup.Cell(1, 2).Style.Font.FontName = "Calibri";
        wsLookup.Cell(1, 2).Style.Font.FontSize = 11;

        ApplyArmsDataValidations(wsTemplate, wsLookup, 500, 2, 2);

        return wb;
    }

    private static void ApplyArmsDataValidations(
        IXLWorksheet wsTemplate,
        IXLWorksheet wsLookup,
        int maxDataRow,
        int lastLookupProjectRow,
        int lastLookupReqRow)
    {
        wsTemplate.DataValidations.Delete(_ => true);

        if (lastLookupProjectRow >= 2)
        {
            var dvProj = wsTemplate.Range($"A2:A{maxDataRow}").CreateDataValidation();
            dvProj.List(wsLookup.Range($"A2:A{lastLookupProjectRow}"), true);
            dvProj.IgnoreBlanks = true;
        }

        if (lastLookupReqRow >= 2)
        {
            var dvReq = wsTemplate.Range($"B2:B{maxDataRow}").CreateDataValidation();
            dvReq.List(wsLookup.Range($"B2:B{lastLookupReqRow}"), true);
            dvReq.IgnoreBlanks = true;
        }

        var dvStatus = wsTemplate.Range($"D2:D{maxDataRow}").CreateDataValidation();
        dvStatus.List("\"TODO,IN_PROGRESS,IN_REVIEW,DONE\"", true);
        dvStatus.IgnoreBlanks = true;

        var dvPriority = wsTemplate.Range($"E2:E{maxDataRow}").CreateDataValidation();
        dvPriority.List("\"LOW,MEDIUM,HIGH,CRITICAL\"", true);
        dvPriority.IgnoreBlanks = true;

        var dvJenis = wsTemplate.Range($"F2:F{maxDataRow}").CreateDataValidation();
        dvJenis.List("\"NEW_APPLICATION,ENHANCEMENT,BUG,MAINTENANCE,MIGRATION\"", true);
        dvJenis.IgnoreBlanks = true;

        var dvBug = wsTemplate.Range($"H2:H{maxDataRow}").CreateDataValidation();
        dvBug.List("\"UI_BUG,FUNCTIONAL_BUG,INTEGRATION_BUG,DATA_BUG,PERFORMANCE_BUG,SECURITY_BUG,OTHER\"", true);
        dvBug.IgnoreBlanks = true;

        var dvDates = wsTemplate.Range($"J2:L{maxDataRow}").CreateDataValidation();
        dvDates.Date.Between(new DateTime(2000, 1, 1), new DateTime(2100, 12, 31));
        dvDates.IgnoreBlanks = true;
    }

    private async Task PopulateArmsWorkbookAsync(
        XLWorkbook workbook,
        List<WorkTask> tasks,
        TaskExportFilterDto filter,
        int? companyId,
        CancellationToken cancellationToken)
    {
        var wsTemplate = workbook.Worksheets.FirstOrDefault(w => w.Name == "Template")
                         ?? workbook.Worksheets.FirstOrDefault()
                         ?? workbook.Worksheets.Add("Template");

        var wsLookup = workbook.Worksheets.FirstOrDefault(w => w.Name == "Lookup")
                       ?? workbook.Worksheets.Add("Lookup");

        // Pastikan header freeze di A2 dan sheet Lookup tersembunyi (sesuai file ARMS resmi)
        wsTemplate.SheetView.FreezeRows(1);
        wsLookup.Visibility = XLWorksheetVisibility.Hidden;

        // Clear existing data rows (2..N) on Template
        var lastRow = wsTemplate.LastRowUsed()?.RowNumber() ?? 1;
        if (lastRow >= 2)
        {
            wsTemplate.Rows(2, Math.Max(lastRow, 500)).Clear(XLClearOptions.Contents);
        }

        // Baca daftar independen di Lookup: Kolom A (project_name) dan Kolom B (requirement_code)
        var existingLookupProjects = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var existingLookupReqs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int lastLookupProjectRow = 1;
        int lastLookupReqRow = 1;

        var lookupLastRow = wsLookup.LastRowUsed()?.RowNumber() ?? 1;
        for (int r = 2; r <= lookupLastRow; r++)
        {
            var pName = wsLookup.Cell(r, 1).GetString().Trim();
            if (!string.IsNullOrEmpty(pName))
            {
                existingLookupProjects.Add(pName);
                lastLookupProjectRow = r;
            }

            var rCode = wsLookup.Cell(r, 2).GetString().Trim();
            if (!string.IsNullOrEmpty(rCode))
            {
                existingLookupReqs.Add(rCode);
                lastLookupReqRow = r;
            }
        }

        // Pastikan seluruh proyek perusahaan dari DB terdaftar di Lookup Kolom A (tanpa mengarang kode di Kolom B)
        var dbProjectsQuery = _context.Projects.IgnoreQueryFilters().AsNoTracking().AsQueryable();
        if (companyId.HasValue)
        {
            dbProjectsQuery = dbProjectsQuery.Where(p => p.CompanyId == companyId.Value || p.CompanyId == null);
        }
        var dbProjects = await dbProjectsQuery.OrderBy(p => p.Name).ToListAsync(cancellationToken);

        foreach (var p in dbProjects)
        {
            var pName = p.Name?.Trim();
            if (!string.IsNullOrEmpty(pName) && existingLookupProjects.Add(pName))
            {
                lastLookupProjectRow++;
                wsLookup.Cell(lastLookupProjectRow, 1).SetValue(pName);
            }
        }

        // Populate task data rows (Row 2 onwards)
        int targetRow = 2;
        foreach (var t in tasks)
        {
            var data = MapTaskToSpreadsheetRow(t);

            if (!string.IsNullOrEmpty(data.ProjectName) && existingLookupProjects.Add(data.ProjectName))
            {
                lastLookupProjectRow++;
                wsLookup.Cell(lastLookupProjectRow, 1).SetValue(data.ProjectName);
            }
            if (!string.IsNullOrEmpty(data.RequirementCode) && existingLookupReqs.Add(data.RequirementCode))
            {
                lastLookupReqRow++;
                wsLookup.Cell(lastLookupReqRow, 2).SetValue(data.RequirementCode);
            }

            wsTemplate.Cell(targetRow, 1).SetValue(data.ProjectName);
            wsTemplate.Cell(targetRow, 2).SetValue(data.RequirementCode);
            wsTemplate.Cell(targetRow, 3).SetValue(data.Title);
            wsTemplate.Cell(targetRow, 4).SetValue(data.Status);
            wsTemplate.Cell(targetRow, 5).SetValue(data.Priority);
            wsTemplate.Cell(targetRow, 6).SetValue(data.JenisTask);
            wsTemplate.Cell(targetRow, 7).SetValue(data.ModuleName);
            wsTemplate.Cell(targetRow, 8).SetValue(data.BugType);
            wsTemplate.Cell(targetRow, 9).SetValue(data.Progress);
            wsTemplate.Cell(targetRow, 10).SetValue(data.StartDateStr);
            wsTemplate.Cell(targetRow, 11).SetValue(data.DueDateStr);
            wsTemplate.Cell(targetRow, 12).SetValue(data.CompletedDateStr);
            wsTemplate.Cell(targetRow, 13).SetValue(data.DevEmails);
            wsTemplate.Cell(targetRow, 14).SetValue(data.BaEmails);
            wsTemplate.Cell(targetRow, 15).SetValue(data.InfraEmails);
            wsTemplate.Cell(targetRow, 16).SetValue(data.MdEmails);
            wsTemplate.Cell(targetRow, 17).SetValue(data.TesterEmails);
            wsTemplate.Cell(targetRow, 18).SetValue(data.TwEmails);
            wsTemplate.Cell(targetRow, 19).SetValue(data.QaEmails);
            wsTemplate.Cell(targetRow, 20).SetValue(data.SaEmails);
            wsTemplate.Cell(targetRow, 21).SetValue(data.Kendala);
            wsTemplate.Cell(targetRow, 22).SetValue(data.Solusi);
            if (!string.IsNullOrEmpty(data.TaskCode))
            {
                wsTemplate.Cell(targetRow, 23).SetValue(data.TaskCode);
            }
            else
            {
                wsTemplate.Cell(targetRow, 23).Clear(XLClearOptions.Contents);
            }

            wsTemplate.Row(targetRow).Style.Font.FontName = "Calibri";
            wsTemplate.Row(targetRow).Style.Font.FontSize = 11;

            targetRow++;
        }

        // Sinkronkan Data Validation dropdown agar mencakup seluruh daftar Lookup & baris tugas
        var validationMaxRow = Math.Max(500, targetRow + 50);
        ApplyArmsDataValidations(wsTemplate, wsLookup, validationMaxRow, lastLookupProjectRow, lastLookupReqRow);
    }
}
