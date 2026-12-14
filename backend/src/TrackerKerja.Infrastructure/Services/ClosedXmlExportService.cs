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

    private static string SanitizeExcelSheetName(string rawName, HashSet<string> usedNames)
    {
        var cleaned = Regex.Replace(rawName ?? string.Empty, @"[:\\/\?\*\[\]]", " ").Trim();
        if (string.IsNullOrWhiteSpace(cleaned)) cleaned = "Unassigned";
        if (cleaned.Length > 31) cleaned = cleaned[..31].Trim();

        var candidate = cleaned;
        int suffix = 2;
        while (!usedNames.Add(candidate))
        {
            var tag = $" {suffix++}";
            var maxBase = Math.Max(1, 31 - tag.Length);
            candidate = (cleaned.Length > maxBase ? cleaned[..maxBase].Trim() : cleaned) + tag;
        }
        return candidate;
    }

    private static string ResolvePersonSheetLabel(WorkTask task)
    {
        var fullName = task.AssignedToUser?.FullName?.Trim();
        if (!string.IsNullOrWhiteSpace(fullName))
        {
            var firstToken = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            return string.IsNullOrWhiteSpace(firstToken) ? fullName : firstToken;
        }
        var email = task.AssignedToUser?.Email?.Trim();
        if (!string.IsNullOrWhiteSpace(email))
        {
            var at = email.IndexOf('@');
            return at > 0 ? email[..at] : email;
        }
        return "Unassigned";
    }

    private static void BuildStandardWorkbook(XLWorkbook workbook, List<Domain.Entities.WorkTask> tasks, TaskExportFilterDto filter)
    {
        // =========================================================================
        // 1. Sheet Lookup (Hidden) — sesuai struktur Task Tracker v2.xlsx
        // =========================================================================
        var wsLookup = workbook.Worksheets.Add("Lookup");
        wsLookup.Visibility = XLWorksheetVisibility.Hidden;
        wsLookup.Cell(1, 1).Value = "project_name";
        wsLookup.Cell(1, 2).Value = "requirement_code";
        wsLookup.Cell(1, 3).Value = "activity_type";
        wsLookup.Range("A1:C1").Style.Font.Bold = true;
        wsLookup.Range("A1:C1").Style.Font.FontName = "Calibri";
        wsLookup.Range("A1:C1").Style.Font.FontSize = 11;

        var uniqueProjects = tasks
            .Select(t => t.Project?.Name?.Trim())
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(n => n)
            .ToList();
        for (int i = 0; i < uniqueProjects.Count; i++)
        {
            wsLookup.Cell(i + 2, 1).Value = uniqueProjects[i];
        }

        string[] activityTypes = { "Development", "Bug Fixing", "Testing & QA", "Documentation", "Analysis", "Deployment", "Maintenance" };
        for (int i = 0; i < activityTypes.Length; i++)
        {
            wsLookup.Cell(i + 2, 3).Value = activityTypes[i];
        }

        // =========================================================================
        // 2. Sheet RealTime_Dashboard (Visible) — rekapitulasi real-time per PIC
        // =========================================================================
        var wsDash = workbook.Worksheets.Add("RealTime_Dashboard");
        wsDash.Cell(1, 1).Value = "REAL-TIME TASK ANALYSIS DASHBOARD";
        wsDash.Cell(1, 1).Style.Font.Bold = true;
        wsDash.Cell(1, 1).Style.Font.FontName = "Calibri";
        wsDash.Cell(1, 1).Style.Font.FontSize = 14;
        wsDash.Cell(1, 1).Style.Font.FontColor = XLColor.FromHtml("#1E3A8A");

        string[] dashHeaders = { "Person", "Total Tasks", "DONE", "IN_PROGRESS", "TODO/Other" };
        for (int i = 0; i < dashHeaders.Length; i++)
        {
            var hc = wsDash.Cell(3, i + 1);
            hc.Value = dashHeaders[i];
            hc.Style.Font.Bold = true;
            hc.Style.Font.FontName = "Calibri";
            hc.Style.Font.FontSize = 11;
            hc.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2");
            hc.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            hc.Style.Alignment.Horizontal = i == 0 ? XLAlignmentHorizontalValues.Left : XLAlignmentHorizontalValues.Center;
        }

        // =========================================================================
        // 3. Sheet per PIC / Person (26 Kolom identik dengan Task Tracker v2.xlsx)
        // =========================================================================
        string[] headers =
        {
            "No.", "project_name", "requirement_code", "title", "status",
            "priority", "jenis_task", "module_name", "bug_type", "progress",
            "start_date", "due_date", "completed_date", "developer_emails", "ba_emails",
            "infra_emails", "master_data_emails", "tester_emails", "technical_writer_emails",
            "quality_assurance_emails", "system_analyst_emails", "kendala", "solusi",
            "evidence", "kode_task", "Milestone"
        };

        double[] colWidths =
        {
            6, 28, 18, 45, 15,
            13, 20, 22, 18, 12,
            14, 14, 15, 25, 24,
            22, 22, 22, 26,
            26, 24, 30, 30,
            16, 14, 16
        };

        var usedSheetNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Lookup", "RealTime_Dashboard"
        };

        var groupedByPerson = tasks
            .GroupBy(t => t.AssignedToUserId ?? "__UNASSIGNED__")
            .OrderBy(g => ResolvePersonSheetLabel(g.First()))
            .ToList();

        if (groupedByPerson.Count == 0)
        {
            // Buat minimal 1 sheet kosong dengan 26 header bila tidak ada tugas
            var emptySheet = workbook.Worksheets.Add("Tasks");
            StyleStandardTaskSheetHeader(emptySheet, headers, colWidths);
            ApplyStandardTaskValidations(emptySheet, 500);
            SafeAdjustColumns(wsDash, 5);
            return;
        }

        var uniqueReqCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int lookupReqRow = 2;
        int dashRow = 4;

        foreach (var group in groupedByPerson)
        {
            var groupTasks = group.OrderBy(t => t.StartDate ?? t.DueDate ?? t.CreatedAt).ToList();
            var firstTask = groupTasks[0];
            var personDisplay = !string.IsNullOrWhiteSpace(firstTask.AssignedToUser?.FullName)
                ? (string.IsNullOrWhiteSpace(firstTask.AssignedToUser?.JobTitle)
                    ? firstTask.AssignedToUser.FullName
                    : $"{firstTask.AssignedToUser.FullName} ({firstTask.AssignedToUser.JobTitle})")
                : "Unassigned";

            var sheetName = SanitizeExcelSheetName(ResolvePersonSheetLabel(firstTask), usedSheetNames);
            var ws = workbook.Worksheets.Add(sheetName);
            StyleStandardTaskSheetHeader(ws, headers, colWidths);

            int row = 2;
            for (int i = 0; i < groupTasks.Count; i++)
            {
                var t = groupTasks[i];
                var data = MapTaskToSpreadsheetRow(t);

                if (!string.IsNullOrEmpty(data.RequirementCode) && uniqueReqCodes.Add(data.RequirementCode))
                {
                    wsLookup.Cell(lookupReqRow++, 2).Value = data.RequirementCode;
                }

                ws.Cell(row, 1).Value = i + 1;
                ws.Cell(row, 2).Value = data.ProjectName;
                ws.Cell(row, 3).Value = data.RequirementCode;
                ws.Cell(row, 4).Value = data.Title;
                ws.Cell(row, 5).Value = data.Status;
                ws.Cell(row, 6).Value = data.Priority;
                ws.Cell(row, 7).Value = data.JenisTask;
                ws.Cell(row, 8).Value = data.ModuleName;
                ws.Cell(row, 9).Value = data.BugType;

                // Progress dalam format persen 0% (sesuai Task Tracker v2.xlsx: 1 -> 100%)
                var progCell = ws.Cell(row, 10);
                progCell.Value = data.Progress / 100.0;
                progCell.Style.NumberFormat.Format = "0%";

                // Tanggal sebagai Excel DateTime (yyyy-mm-dd)
                var startDt = (t.StartDate ?? t.CreatedAt).UtcDateTime.Date;
                var dueDt = (t.DueDate ?? t.StartDate ?? t.CreatedAt).UtcDateTime.Date;
                ws.Cell(row, 11).Value = startDt;
                ws.Cell(row, 11).Style.NumberFormat.Format = "yyyy-mm-dd";
                ws.Cell(row, 12).Value = dueDt;
                ws.Cell(row, 12).Style.NumberFormat.Format = "yyyy-mm-dd";
                if (data.Status == "DONE" || data.Progress == 100)
                {
                    var doneDt = (t.DueDate ?? t.UpdatedAt).UtcDateTime.Date;
                    ws.Cell(row, 13).Value = doneDt;
                    ws.Cell(row, 13).Style.NumberFormat.Format = "yyyy-mm-dd";
                }

                ws.Cell(row, 14).Value = data.DevEmails;
                ws.Cell(row, 15).Value = data.BaEmails;
                ws.Cell(row, 16).Value = data.InfraEmails;
                ws.Cell(row, 17).Value = data.MdEmails;
                ws.Cell(row, 18).Value = data.TesterEmails;
                ws.Cell(row, 19).Value = data.TwEmails;
                ws.Cell(row, 20).Value = data.QaEmails;
                ws.Cell(row, 21).Value = data.SaEmails;
                ws.Cell(row, 22).Value = data.Kendala;
                ws.Cell(row, 23).Value = data.Solusi;
                ws.Cell(row, 24).Value = "";
                ws.Cell(row, 25).Value = string.IsNullOrEmpty(data.TaskCode) ? $"TK-{t.Id:D4}" : data.TaskCode;
                ws.Cell(row, 26).Value = data.Milestone;

                var rowRange = ws.Range(row, 1, row, 26);
                rowRange.Style.Font.FontName = "Calibri";
                rowRange.Style.Font.FontSize = 11;
                rowRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                rowRange.Style.Alignment.WrapText = true;
                rowRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                rowRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                row++;
            }

            int lastDataRow = row - 1;
            ws.Range(1, 1, lastDataRow, 26).SetAutoFilter();
            ApplyStandardTaskValidations(ws, Math.Max(500, lastDataRow + 50));

            // Tambahkan baris ringkasan ke RealTime_Dashboard
            var escapedSheet = sheetName.Replace("'", "''");
            wsDash.Cell(dashRow, 1).Value = personDisplay;
            wsDash.Cell(dashRow, 2).FormulaA1 = $"COUNTA('{escapedSheet}'!D2:D{Math.Max(2, lastDataRow)})";
            wsDash.Cell(dashRow, 3).FormulaA1 = $"COUNTIF('{escapedSheet}'!E2:E{Math.Max(2, lastDataRow)},\"DONE\")";
            wsDash.Cell(dashRow, 4).FormulaA1 = $"COUNTIF('{escapedSheet}'!E2:E{Math.Max(2, lastDataRow)},\"IN_PROGRESS\")";
            wsDash.Cell(dashRow, 5).FormulaA1 = $"B{dashRow}-C{dashRow}-D{dashRow}";
            var dashRange = wsDash.Range(dashRow, 1, dashRow, 5);
            dashRange.Style.Font.FontName = "Calibri";
            dashRange.Style.Font.FontSize = 11;
            dashRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            dashRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            dashRow++;
        }

        // Baris Total pada RealTime_Dashboard
        wsDash.Cell(dashRow, 1).Value = "TOTAL";
        wsDash.Cell(dashRow, 2).FormulaA1 = $"SUM(B4:B{dashRow - 1})";
        wsDash.Cell(dashRow, 3).FormulaA1 = $"SUM(C4:C{dashRow - 1})";
        wsDash.Cell(dashRow, 4).FormulaA1 = $"SUM(D4:D{dashRow - 1})";
        wsDash.Cell(dashRow, 5).FormulaA1 = $"SUM(E4:E{dashRow - 1})";
        var totalRange = wsDash.Range(dashRow, 1, dashRow, 5);
        totalRange.Style.Font.Bold = true;
        totalRange.Style.Font.FontName = "Calibri";
        totalRange.Style.Font.FontSize = 11;
        totalRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#EEF2FF");
        totalRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        totalRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

        wsDash.Column(1).Width = 36;
        wsDash.Column(2).Width = 14;
        wsDash.Column(3).Width = 12;
        wsDash.Column(4).Width = 15;
        wsDash.Column(5).Width = 14;
    }

    private static void StyleStandardTaskSheetHeader(IXLWorksheet ws, string[] headers, double[] colWidths)
    {
        ws.SheetView.FreezeRows(1);
        ws.Row(1).Height = 28;
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontName = "Calibri";
            cell.Style.Font.FontSize = 11;
            cell.Style.Font.FontColor = XLColor.Black;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.WrapText = true;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            ws.Column(i + 1).Width = colWidths[i];
        }
    }

    private static void ApplyStandardTaskValidations(IXLWorksheet ws, int maxRow)
    {
        var dvStatus = ws.Range($"E2:E{maxRow}").CreateDataValidation();
        dvStatus.List("\"TODO,IN_PROGRESS,IN_REVIEW,DONE\"", true);
        dvStatus.IgnoreBlanks = true;

        var dvPriority = ws.Range($"F2:F{maxRow}").CreateDataValidation();
        dvPriority.List("\"LOW,MEDIUM,HIGH,CRITICAL\"", true);
        dvPriority.IgnoreBlanks = true;

        var dvJenis = ws.Range($"G2:G{maxRow}").CreateDataValidation();
        dvJenis.List("\"NEW_APPLICATION,ENHANCEMENT,BUG,MAINTENANCE,MIGRATION\"", true);
        dvJenis.IgnoreBlanks = true;

        var dvBug = ws.Range($"I2:I{maxRow}").CreateDataValidation();
        dvBug.List("\"UI_BUG,FUNCTIONAL_BUG,INTEGRATION_BUG,DATA_BUG,PERFORMANCE_BUG,SECURITY_BUG,OTHER\"", true);
        dvBug.IgnoreBlanks = true;

        var dvMilestone = ws.Range($"Z2:Z{maxRow}").CreateDataValidation();
        dvMilestone.List("\"Requirement,System Design,Implementation,Testing,Deployment,Maintenance\"", true);
        dvMilestone.IgnoreBlanks = true;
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
