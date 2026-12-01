using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Domain.Enums;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;

namespace TrackerKerja.WebApi.Controllers;

[ApiController]
[Route("api/attendances")]
[Route("api/attendance")]
[Authorize]
public class AttendancesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _tenantService;

    public AttendancesController(AppDbContext context, ICurrentTenantService tenantService)
    {
        _context = context;
        _tenantService = tenantService;
    }

    private int? ResolveTargetCompanyId(int? requestCompanyId)
    {
        if (_tenantService.IsSuperAdmin)
        {
            if (requestCompanyId.HasValue)
            {
                if (requestCompanyId.Value == -1) return null; // -1 = Semua Perusahaan (SuperAdmin)
                if (requestCompanyId.Value > 0) return requestCompanyId.Value;
            }

            // Untuk SuperAdmin:
            // Cek apakah _tenantService.CompanyId memiliki data operasional (tugas atau pengguna)
            if (_tenantService.CompanyId.HasValue)
            {
                var adminComp = _tenantService.CompanyId.Value;
                var hasOperationalData = _context.Tasks.Any(t => t.CompanyId == adminComp) ||
                                         _context.Users.Any(u => u.CompanyId == adminComp);
                if (hasOperationalData)
                {
                    return adminComp;
                }
            }

            // Jika holding/company admin tidak memiliki data, arahkan ke primary company operasional dari Tasks atau Users
            var primaryCompWithData = _context.Tasks
                .Where(t => t.CompanyId.HasValue)
                .Select(t => t.CompanyId!.Value)
                .FirstOrDefault();

            if (primaryCompWithData == 0)
            {
                primaryCompWithData = _context.Users
                    .Where(u => u.CompanyId.HasValue)
                    .Select(u => u.CompanyId!.Value)
                    .FirstOrDefault();
            }

            return primaryCompWithData > 0 ? primaryCompWithData : _tenantService.CompanyId;
        }

        // Non-superadmin: strictly restricted to their own corporation!
        return _tenantService.CompanyId;
    }

    private static DateOnly GetCurrentWibDate()
    {
        var tzOffset = TimeSpan.FromHours(7); // WIB
        return DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(tzOffset).DateTime);
    }

    [HttpGet("today")]
    public async Task<IActionResult> GetTodayStatus()
    {
        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var tzOffset = TimeSpan.FromHours(7); // WIB
        var today = GetCurrentWibDate();

        var attendance = await _context.Attendances
            .FirstOrDefaultAsync(a => a.UserId == userId && a.Date == today);

        // Auto-reflect today's active tasks if attendance is not set or has 0 hours
        if (attendance == null || (attendance.TotalHours == 0.0 && attendance.Type == AttendanceType.Present))
        {
            var isWeekend = today.DayOfWeek == DayOfWeek.Saturday || today.DayOfWeek == DayOfWeek.Sunday;
            var isHoliday = await _context.Holidays.AsNoTracking().AnyAsync(h => h.Date == today);

            if (!isWeekend && !isHoliday)
            {
                var todayStartUtc = new DateTimeOffset(today.Year, today.Month, today.Day, 0, 0, 0, tzOffset).ToUniversalTime();
                var todayEndUtc = new DateTimeOffset(today.Year, today.Month, today.Day, 23, 59, 59, tzOffset).ToUniversalTime();

                var activeTasks = await _context.Tasks
                    .AsNoTracking()
                    .Where(t => t.AssignedToUserId == userId &&
                                (t.StartDate == null || t.StartDate <= todayEndUtc) &&
                                (t.DueDate == null || t.DueDate >= todayStartUtc))
                    .ToListAsync();

                if (activeTasks.Count > 0)
                {
                    var schedule = await WorkScheduleHelper.GetUserWorkScheduleAsync(_context, userId);
                    var (clockIn, clockOut, totalHours) = WorkScheduleHelper.BuildAttendanceTimes(
                        today,
                        schedule.WorkStartTime,
                        schedule.WorkEndTime,
                        schedule.RandomizeEnabled,
                        schedule.RandomizeRangeMinutes);
                    var taskTitles = string.Join(", ", activeTasks.Take(2).Select(t => t.Title.Length > 80 ? t.Title.Substring(0, 77) + "..." : t.Title));
                    if (activeTasks.Count > 2) taskTitles += $" (+{activeTasks.Count - 2} lainnya)";
                    var notesText = $"Presensi sinkronisasi tugas hari ini ({schedule.WorkStartTime}-{schedule.WorkEndTime}): {taskTitles}";
                    if (notesText.Length > 450) notesText = notesText.Substring(0, 447) + "...";

                    if (attendance == null)
                    {
                        attendance = new Attendance
                        {
                            UserId = userId,
                            Date = today,
                            Type = AttendanceType.Present,
                            WorkLocation = WorkLocation.WFO,
                            ClockIn = clockIn,
                            ClockOut = clockOut,
                            TotalHours = totalHours,
                            Status = 2,
                            Notes = notesText,
                            CreatedAt = DateTimeOffset.UtcNow,
                            UpdatedAt = DateTimeOffset.UtcNow
                        };
                        _context.Attendances.Add(attendance);
                    }
                    else
                    {
                        attendance.ClockIn ??= clockIn;
                        attendance.ClockOut ??= clockOut;
                        attendance.TotalHours = totalHours;
                        attendance.Status = 2;
                        attendance.Notes = notesText;
                        attendance.UpdatedAt = DateTimeOffset.UtcNow;
                    }

                    await _context.SaveChangesAsync();
                }
            }
        }

        if (attendance == null)
        {
            return Ok(new { success = true, data = new TodayAttendanceStatusDto(false, false, null, null, 0.0, AttendanceType.Present, WorkLocation.WFO, null) });
        }

        return Ok(new
        {
            success = true,
            data = new TodayAttendanceStatusDto(
                attendance.ClockIn.HasValue,
                attendance.ClockOut.HasValue,
                attendance.ClockIn,
                attendance.ClockOut,
                attendance.TotalHours,
                attendance.Type,
                attendance.WorkLocation,
                attendance.Notes
            )
        });
    }

    [HttpPost("clock-in")]
    [HttpPost("clockin")]
    public async Task<IActionResult> ClockIn([FromBody] ClockInRequest request)
    {
        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var today = GetCurrentWibDate();
        var existing = await _context.Attendances.FirstOrDefaultAsync(a => a.UserId == userId && a.Date == today);
        if (existing != null && existing.ClockIn.HasValue)
        {
            return BadRequest(new { success = false, message = "Anda sudah melakukan Clock In untuk hari ini." });
        }

        var now = DateTimeOffset.UtcNow;
        if (existing == null)
        {
            existing = new Attendance
            {
                UserId = userId,
                Date = today,
                Type = AttendanceType.Present,
                WorkLocation = request.WorkLocation,
                ClockIn = now,
                Notes = request.Notes?.Trim(),
                CreatedAt = now,
                UpdatedAt = now
            };
            _context.Attendances.Add(existing);
        }
        else
        {
            existing.ClockIn = now;
            existing.WorkLocation = request.WorkLocation;
            existing.Notes = request.Notes?.Trim();
            existing.UpdatedAt = now;
        }

        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Presensi masuk (Clock In) berhasil dicatat.", clockInTime = now });
    }

    [HttpPost("clock-out")]
    [HttpPost("clockout")]
    public async Task<IActionResult> ClockOut([FromBody] ClockOutRequest request)
    {
        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var today = GetCurrentWibDate();
        var existing = await _context.Attendances.FirstOrDefaultAsync(a => a.UserId == userId && a.Date == today);
        if (existing == null || !existing.ClockIn.HasValue)
        {
            return BadRequest(new { success = false, message = "Anda belum melakukan Clock In hari ini." });
        }

        if (existing.ClockOut.HasValue)
        {
            return BadRequest(new { success = false, message = "Anda sudah melakukan Clock Out hari ini." });
        }

        var now = DateTimeOffset.UtcNow;
        existing.ClockOut = now;
        var diff = (now - existing.ClockIn.Value).TotalHours;
        existing.TotalHours = Math.Round(Math.Max(0.1, diff), 2);
        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            existing.Notes = string.IsNullOrEmpty(existing.Notes) ? request.Notes : $"{existing.Notes} | Out: {request.Notes}";
        }
        existing.UpdatedAt = now;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Presensi pulang (Clock Out) berhasil dicatat.",
            clockOutTime = now,
            totalHours = existing.TotalHours
        });
    }

    [HttpPost("leave")]
    [HttpPost("request-leave")]
    [HttpPost("requestleave")]
    public async Task<IActionResult> SubmitLeave([FromBody] SubmitLeaveRequest request)
    {
        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        if (request.Type == AttendanceType.Present)
        {
            return BadRequest(new { success = false, message = "Untuk kehadiran normal, silakan gunakan fitur Clock In." });
        }

        var targetDate = request.Date;
        var existing = await _context.Attendances.FirstOrDefaultAsync(a => a.UserId == userId && a.Date == targetDate);
        var now = DateTimeOffset.UtcNow;

        if (existing != null)
        {
            existing.Type = request.Type;
            existing.LeaveReason = request.LeaveReason?.Trim();
            existing.Notes = request.Notes?.Trim();
            existing.ClockIn = null;
            existing.ClockOut = null;
            existing.TotalHours = 0.0;
            existing.UpdatedAt = now;
        }
        else
        {
            existing = new Attendance
            {
                UserId = userId,
                Date = targetDate,
                Type = request.Type,
                WorkLocation = WorkLocation.WFO,
                ClockIn = null,
                ClockOut = null,
                TotalHours = 0.0,
                LeaveReason = request.LeaveReason?.Trim(),
                Notes = request.Notes?.Trim(),
                CreatedAt = now,
                UpdatedAt = now
            };
            _context.Attendances.Add(existing);
        }

        await _context.SaveChangesAsync();
        return Ok(new { success = true, message = $"Pencatatan {request.Type} pada tanggal {targetDate:yyyy-MM-dd} berhasil disimpan.", data = existing });
    }

    [HttpPost("approve/{id}")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Approve(int id)
    {
        var attendance = await _context.Attendances.FirstOrDefaultAsync(a => a.Id == id);
        if (attendance == null)
            return NotFound(new { success = false, message = "Catatan presensi/izin tidak ditemukan." });

        attendance.Status = 2; // Approved
        attendance.ApprovedByUserId = _tenantService.UserId;
        attendance.UpdatedAt = DateTimeOffset.UtcNow;
        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = $"Pengajuan presensi/izin #{id} berhasil disetujui.", data = attendance });
    }

    [HttpGet("summary")]
    [HttpGet("my-summary")]
    public async Task<IActionResult> GetMySummary([FromQuery] int? month = null, [FromQuery] int? year = null, [FromQuery] string? userId = null)
    {
        var currentUserId = _tenantService.UserId;
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        var targetUserId = _tenantService.IsAdmin && !string.IsNullOrEmpty(userId) ? userId : currentUserId;

        var now = DateTime.UtcNow;
        int targetMonth = month ?? now.Month;
        int targetYear = year ?? now.Year;

        var records = await _context.Attendances
            .AsNoTracking()
            .Where(a => a.UserId == targetUserId && a.Date.Month == targetMonth && a.Date.Year == targetYear)
            .ToListAsync();

        int presentDays = records.Count(a => a.Type == AttendanceType.Present);
        int leaveDays = records.Count(a => a.Type == AttendanceType.Leave);
        int sickDays = records.Count(a => a.Type == AttendanceType.Sick);
        int permissionDays = records.Count(a => a.Type == AttendanceType.Permission);
        int tripDays = records.Count(a => a.Type == AttendanceType.BusinessTrip);
        double totalHours = Math.Round(records.Sum(a => a.TotalHours), 2);
        double avgDailyHours = presentDays > 0 ? Math.Round(totalHours / presentDays, 2) : 0.0;

        var summary = new AttendanceMonthlySummaryDto(
            presentDays,
            leaveDays,
            sickDays,
            permissionDays,
            tripDays,
            totalHours,
            avgDailyHours
        );

        return Ok(new { success = true, month = targetMonth, year = targetYear, data = summary });
    }

    [HttpGet]
    [HttpGet("my-history")]
    public async Task<IActionResult> GetMyHistory([FromQuery] int? month = null, [FromQuery] int? year = null, [FromQuery] string? userId = null)
    {
        var currentUserId = _tenantService.UserId;
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        var targetUserId = _tenantService.IsAdmin && !string.IsNullOrEmpty(userId) ? userId : currentUserId;

        var now = DateTime.UtcNow;
        int targetMonth = month ?? now.Month;
        int targetYear = year ?? now.Year;

        var records = await _context.Attendances
            .Include(a => a.User)
            .AsNoTracking()
            .Where(a => a.UserId == targetUserId && a.Date.Month == targetMonth && a.Date.Year == targetYear)
            .OrderByDescending(a => a.Date)
            .Select(a => new AttendanceHistoryDto(
                a.Id,
                a.UserId,
                a.User.FullName,
                a.Date,
                a.Type,
                a.WorkLocation,
                a.ClockIn,
                a.ClockOut,
                a.TotalHours,
                a.LeaveReason,
                a.Notes,
                a.CreatedAt
            ))
            .ToListAsync();

        return Ok(new { success = true, data = records });
    }

    [HttpGet("reconciliation")]
    public async Task<IActionResult> GetReconciliation(
        [FromQuery] DateOnly? date = null,
        [FromQuery] int? companyId = null)
    {
        var targetDate = date ?? GetCurrentWibDate();
        var targetCompany = ResolveTargetCompanyId(companyId);

        var records = await _context.Attendances
            .Include(a => a.User)
            .AsNoTracking()
            .Where(a => a.Date == targetDate && (!targetCompany.HasValue || a.User.CompanyId == targetCompany.Value || a.User.CompanyId == null))
            .OrderBy(a => a.User.FullName)
            .Select(a => new AttendanceHistoryDto(
                a.Id,
                a.UserId,
                a.User.FullName,
                a.Date,
                a.Type,
                a.WorkLocation,
                a.ClockIn,
                a.ClockOut,
                a.TotalHours,
                a.LeaveReason,
                a.Notes,
                a.CreatedAt
            ))
            .ToListAsync();

        return Ok(new { success = true, date = targetDate, data = records });
    }

    [HttpGet("monthly")]
    public async Task<IActionResult> GetMonthlyTeamReconciliation(
        [FromQuery] int? month = null,
        [FromQuery] int? year = null,
        [FromQuery] int? companyId = null)
    {
        var now = DateTime.UtcNow;
        int targetMonth = month ?? now.Month;
        int targetYear = year ?? now.Year;
        var targetCompany = ResolveTargetCompanyId(companyId);

        var membersQuery = _context.Users.AsNoTracking().Where(u => u.IsApproved);
        if (targetCompany.HasValue)
        {
            membersQuery = membersQuery.Where(u => u.CompanyId == targetCompany.Value || u.CompanyId == null);
        }

        var members = await membersQuery
            .OrderBy(u => u.FullName)
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.JobTitle,
                AvatarUrl = u.ProfilePictureUrl
            })
            .ToListAsync();

        var memberIds = members.Select(m => m.Id).ToList();

        var records = await _context.Attendances
            .AsNoTracking()
            .Where(a => memberIds.Contains(a.UserId) && a.Date.Month == targetMonth && a.Date.Year == targetYear)
            .ToListAsync();

        int daysInMonth = DateTime.DaysInMonth(targetYear, targetMonth);
        var memberItems = new List<TeamMemberMonthlyAttendanceItemDto>();
        double grandTotalHours = 0.0;

        foreach (var member in members)
        {
            var userRecords = records.Where(r => r.UserId == member.Id).ToList();
            int present = userRecords.Count(r => r.Type == AttendanceType.Present);
            int leave = userRecords.Count(r => r.Type == AttendanceType.Leave);
            int sick = userRecords.Count(r => r.Type == AttendanceType.Sick);
            int permission = userRecords.Count(r => r.Type == AttendanceType.Permission);
            int trip = userRecords.Count(r => r.Type == AttendanceType.BusinessTrip);
            double totalHours = Math.Round(userRecords.Sum(r => r.TotalHours), 2);
            grandTotalHours += totalHours;

            var dailyList = userRecords
                .OrderBy(r => r.Date.Day)
                .Select(r => new TeamMemberDailyAttendanceDto(
                    r.Date.Day,
                    r.Type,
                    r.TotalHours,
                    r.WorkLocation,
                    r.ClockIn,
                    r.ClockOut
                ))
                .ToList();

            memberItems.Add(new TeamMemberMonthlyAttendanceItemDto(
                member.Id,
                member.FullName,
                member.JobTitle,
                member.AvatarUrl,
                present,
                leave,
                sick,
                permission,
                trip,
                totalHours,
                dailyList
            ));
        }

        var report = new TeamMonthlyAttendanceReportDto(
            targetMonth,
            targetYear,
            daysInMonth,
            members.Count,
            Math.Round(grandTotalHours, 2),
            memberItems
        );

        return Ok(new { success = true, data = report });
    }

    [HttpPut("reconciliation/{id}")]
    public async Task<IActionResult> ReconcileAttendance(int id, [FromBody] ReconcileAttendanceRequest request)
    {
        var attendance = await _context.Attendances.FirstOrDefaultAsync(a => a.Id == id);
        if (attendance == null) return NotFound(new { success = false, message = "Catatan presensi tidak ditemukan." });

        // Enforce RBAC: Non-admin can only update their own attendance record
        if (!_tenantService.IsAdmin && attendance.UserId != _tenantService.UserId)
        {
            return StatusCode(403, new { success = false, message = "Anda hanya dapat memperbarui data presensi Anda sendiri." });
        }

        attendance.Type = request.Type;
        attendance.WorkLocation = request.WorkLocation;
        attendance.ClockIn = request.ClockIn;
        attendance.ClockOut = request.ClockOut;
        attendance.LeaveReason = request.LeaveReason;
        attendance.Notes = request.Notes;

        if (request.ClockIn.HasValue && request.ClockOut.HasValue)
        {
            attendance.TotalHours = Math.Round(Math.Max(0.0, (request.ClockOut.Value - request.ClockIn.Value).TotalHours), 2);
        }
        else
        {
            attendance.TotalHours = 0.0;
        }

        attendance.UpdatedAt = DateTimeOffset.UtcNow;
        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Presensi berhasil direkonsiliasi.", data = attendance });
    }

    [HttpPost("reconciliation/manual-entry")]
    [HttpPost("manual-entry")]
    [Authorize]
    public async Task<IActionResult> CreateManualEntry([FromBody] ManualAttendanceEntryRequest request)
    {
        var currentUserId = _tenantService.UserId;
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        // Enforce RBAC: Non-admin can only record manual entry for themselves
        string targetUserId;
        if (!_tenantService.IsAdmin)
        {
            targetUserId = currentUserId;
        }
        else
        {
            targetUserId = string.IsNullOrWhiteSpace(request.UserId) ? currentUserId : request.UserId;

            if (targetUserId != currentUserId && _tenantService.CompanyId.HasValue)
            {
                var targetMember = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == targetUserId);
                if (targetMember == null || (targetMember.CompanyId.HasValue && targetMember.CompanyId != _tenantService.CompanyId.Value))
                {
                    return BadRequest(new { success = false, message = "Anggota tidak ditemukan pada perusahaan ini." });
                }
            }
        }

        var existing = await _context.Attendances
            .FirstOrDefaultAsync(a => a.UserId == targetUserId && a.Date == request.Date);

        if (existing != null)
        {
            return BadRequest(new { success = false, message = "Catatan kehadiran anggota pada tanggal ini sudah ada. Gunakan menu koreksi (Reconcile)." });
        }

        double totalHours = 0.0;
        if (request.ClockIn.HasValue && request.ClockOut.HasValue)
        {
            totalHours = Math.Round(Math.Max(0.0, (request.ClockOut.Value - request.ClockIn.Value).TotalHours), 2);
        }

        var entry = new Attendance
        {
            UserId = targetUserId,
            Date = request.Date,
            Type = request.Type,
            WorkLocation = request.WorkLocation,
            ClockIn = request.ClockIn,
            ClockOut = request.ClockOut,
            TotalHours = totalHours,
            LeaveReason = request.LeaveReason,
            Notes = request.Notes,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _context.Attendances.Add(entry);
        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Entri presensi manual berhasil ditambahkan.", data = entry });
    }

    [HttpGet("work-schedule")]
    public async Task<IActionResult> GetWorkSchedule([FromQuery] string? userId = null)
    {
        var currentUserId = _tenantService.UserId;
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        var targetUserId = _tenantService.IsAdmin && !string.IsNullOrWhiteSpace(userId)
            ? userId.Trim()
            : currentUserId;

        var schedule = await WorkScheduleHelper.GetUserWorkScheduleAsync(_context, targetUserId);
        return Ok(new { success = true, data = schedule });
    }

    [HttpPut("work-schedule")]
    public async Task<IActionResult> UpdateWorkSchedule(
        [FromBody] UpdateUserWorkScheduleRequest request,
        [FromQuery] string? userId = null)
    {
        var currentUserId = _tenantService.UserId;
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        if (!WorkScheduleHelper.TryParseTime(request.WorkStartTime, out _) ||
            !WorkScheduleHelper.TryParseTime(request.WorkEndTime, out _))
        {
            return BadRequest(new { success = false, message = "Format jam masuk/pulang tidak valid. Gunakan format HH:mm (contoh: 08:00 dan 17:00)." });
        }

        var targetUserId = _tenantService.IsAdmin && !string.IsNullOrWhiteSpace(userId)
            ? userId.Trim()
            : currentUserId;

        var updated = await WorkScheduleHelper.SaveUserWorkScheduleAsync(_context, targetUserId, request);
        return Ok(new
        {
            success = true,
            message = $"Jadwal kerja berhasil diperbarui ({updated.WorkStartTime} - {updated.WorkEndTime}).",
            data = updated
        });
    }

    [HttpPost("generate-schedule")]
    public async Task<IActionResult> GenerateScheduleAttendance([FromBody] GenerateScheduleAttendanceRequest request)
    {
        var currentUserId = _tenantService.UserId;
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        var targetUserId = _tenantService.IsAdmin && !string.IsNullOrWhiteSpace(request.UserId)
            ? request.UserId.Trim()
            : currentUserId;

        var schedule = await WorkScheduleHelper.GetUserWorkScheduleAsync(_context, targetUserId);
        var startStr = WorkScheduleHelper.NormalizeTimeString(request.WorkStartTime, schedule.WorkStartTime);
        var endStr = WorkScheduleHelper.NormalizeTimeString(request.WorkEndTime, schedule.WorkEndTime);
        var randomize = request.Randomize;
        var rangeMinutes = request.RandomizeRangeMinutes > 0 ? request.RandomizeRangeMinutes : schedule.RandomizeRangeMinutes;

        var today = GetCurrentWibDate();
        DateOnly rangeStart;
        DateOnly rangeEnd;

        if (request.StartDate.HasValue && request.EndDate.HasValue)
        {
            rangeStart = request.StartDate.Value;
            rangeEnd = request.EndDate.Value;
            if (rangeStart > rangeEnd)
            {
                (rangeStart, rangeEnd) = (rangeEnd, rangeStart);
            }
        }
        else
        {
            var singleDate = request.Date ?? request.StartDate ?? request.EndDate ?? today;
            rangeStart = singleDate;
            rangeEnd = singleDate;
        }

        if (rangeEnd.DayNumber - rangeStart.DayNumber > 62)
        {
            return BadRequest(new { success = false, message = "Rentang pembuatan presensi maksimal 62 hari dalam sekali proses." });
        }

        var isRangeMode = rangeEnd > rangeStart;
        HashSet<DateOnly> holidaySet = new();
        if (isRangeMode)
        {
            try
            {
                var holidays = await _context.Holidays
                    .AsNoTracking()
                    .Where(h => h.Date >= rangeStart && h.Date <= rangeEnd)
                    .Select(h => h.Date)
                    .ToListAsync();
                holidaySet = holidays.ToHashSet();
            }
            catch
            {
                // Abaikan jika tabel libur kosong/belum tersedia
            }
        }

        var existingRecords = await _context.Attendances
            .Where(a => a.UserId == targetUserId && a.Date >= rangeStart && a.Date <= rangeEnd)
            .ToListAsync();
        var existingMap = existingRecords.GroupBy(a => a.Date).ToDictionary(g => g.Key, g => g.First());

        var createdCount = 0;
        var updatedCount = 0;
        var skippedCount = 0;
        var nowUtc = DateTimeOffset.UtcNow;
        var generatedSamples = new List<object>();

        for (var d = rangeStart; d <= rangeEnd; d = d.AddDays(1))
        {
            if (isRangeMode && (d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday || holidaySet.Contains(d)))
            {
                continue;
            }

            var (clockInUtc, clockOutUtc, totalHours) = WorkScheduleHelper.BuildAttendanceTimes(
                d,
                startStr,
                endStr,
                randomize,
                rangeMinutes);

            var modeLabel = randomize
                ? $"Presensi acak (±{Math.Clamp(rangeMinutes, 1, 120)} mnt dari {startStr}-{endStr})"
                : $"Presensi jadwal kerja ({startStr}-{endStr})";
            var notes = string.IsNullOrWhiteSpace(request.Notes)
                ? modeLabel
                : $"{request.Notes.Trim()} ({modeLabel})";

            if (existingMap.TryGetValue(d, out var existing))
            {
                if (!request.OverwriteExisting)
                {
                    skippedCount++;
                    continue;
                }

                existing.Type = AttendanceType.Present;
                existing.WorkLocation = request.WorkLocation;
                existing.ClockIn = clockInUtc;
                existing.ClockOut = clockOutUtc;
                existing.TotalHours = totalHours;
                existing.Status = 2;
                existing.Notes = notes;
                existing.UpdatedAt = nowUtc;
                updatedCount++;
            }
            else
            {
                var entry = new Attendance
                {
                    UserId = targetUserId,
                    Date = d,
                    Type = AttendanceType.Present,
                    WorkLocation = request.WorkLocation,
                    ClockIn = clockInUtc,
                    ClockOut = clockOutUtc,
                    TotalHours = totalHours,
                    Status = 2,
                    Notes = notes,
                    CreatedAt = nowUtc,
                    UpdatedAt = nowUtc
                };
                _context.Attendances.Add(entry);
                existingMap[d] = entry;
                createdCount++;
            }

            if (generatedSamples.Count < 5)
            {
                generatedSamples.Add(new
                {
                    date = d.ToString("yyyy-MM-dd"),
                    clockIn = clockInUtc.ToOffset(WorkScheduleHelper.WibOffset).ToString("HH:mm"),
                    clockOut = clockOutUtc.ToOffset(WorkScheduleHelper.WibOffset).ToString("HH:mm"),
                    totalHours
                });
            }
        }

        await _context.SaveChangesAsync();

        var totalAffected = createdCount + updatedCount;
        var summaryMsg = totalAffected == 1 && generatedSamples.Count == 1
            ? $"Presensi berhasil dicatat ({((dynamic)generatedSamples[0]).clockIn} - {((dynamic)generatedSamples[0]).clockOut}, {((dynamic)generatedSamples[0]).totalHours} Jam)."
            : $"Presensi berhasil diproses: {createdCount} baru, {updatedCount} diperbarui" + (skippedCount > 0 ? $", {skippedCount} dilewati." : ".");

        return Ok(new
        {
            success = true,
            message = summaryMsg,
            createdCount,
            updatedCount,
            skippedCount,
            samples = generatedSamples
        });
    }

    [HttpPost("sync-from-tasks")]
    [Authorize]
    public async Task<IActionResult> SyncFromTasks(
        [FromQuery] int? companyId = null,
        [FromQuery] string? userId = null,
        [FromQuery] DateOnly? date = null,
        [FromQuery] int? month = null,
        [FromQuery] int? year = null,
        [FromQuery] bool? randomize = null,
        [FromQuery] int? randomizeRangeMinutes = null)
    {
        var currentUserId = _tenantService.UserId;
        if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

        try
        {
            var isAdmin = _tenantService.IsAdmin;
            int? targetCompanyId = ResolveTargetCompanyId(companyId);
            string? targetUserId = isAdmin ? userId : currentUserId;

            var usersQuery = _context.Users.Where(u => u.IsApproved);
            if (targetCompanyId.HasValue)
            {
                usersQuery = usersQuery.Where(u => u.CompanyId == targetCompanyId.Value || u.CompanyId == null);
            }
            if (!string.IsNullOrEmpty(targetUserId))
            {
                usersQuery = usersQuery.Where(u => u.Id == targetUserId);
            }

            var users = await usersQuery.ToListAsync();
            if (users.Count == 0)
            {
                return Ok(new { success = true, message = "Tidak ada pengguna yang memenuhi kriteria sinkronisasi.", syncedCount = 0 });
            }

            HashSet<DateOnly> holidaySet;
            try
            {
                var holidays = await _context.Holidays.AsNoTracking().ToListAsync();
                holidaySet = holidays.Select(h => h.Date).ToHashSet();
            }
            catch
            {
                // Fallback anggun jika tabel libur belum terpasang atau terjadi kendala query
                var defaultHolidays = DbInitializer.GetDefaultNationalHolidays(DateTime.UtcNow.Year);
                holidaySet = defaultHolidays.Select(h => h.Date).ToHashSet();
            }

            var tzOffset = TimeSpan.FromHours(7);
            var today = DateOnly.FromDateTime(DateTime.UtcNow.Add(tzOffset));
            var minAllowedDate = new DateOnly(2020, 1, 1);
            var maxAllowedDate = new DateOnly(2035, 12, 31);

            int totalSynced = 0;

            foreach (var user in users)
            {
                var userTasks = await _context.Tasks
                    .AsNoTracking()
                    .Where(t => t.AssignedToUserId == user.Id)
                    .ToListAsync();

                if (userTasks.Count == 0) continue;

                // Collect active dates for user
                var dateTaskMap = new Dictionary<DateOnly, List<WorkTask>>();

                foreach (var task in userTasks)
                {
                    DateOnly taskStart;
                    DateOnly taskDue;

                    if (task.StartDate.HasValue && task.DueDate.HasValue)
                    {
                        taskStart = DateOnly.FromDateTime(task.StartDate.Value.ToOffset(tzOffset).DateTime);
                        taskDue = DateOnly.FromDateTime(task.DueDate.Value.ToOffset(tzOffset).DateTime);
                    }
                    else if (task.StartDate.HasValue)
                    {
                        taskStart = DateOnly.FromDateTime(task.StartDate.Value.ToOffset(tzOffset).DateTime);
                        taskDue = taskStart;
                    }
                    else if (task.DueDate.HasValue)
                    {
                        taskDue = DateOnly.FromDateTime(task.DueDate.Value.ToOffset(tzOffset).DateTime);
                        taskStart = taskDue;
                    }
                    else
                    {
                        var created = DateOnly.FromDateTime(task.CreatedAt.ToOffset(tzOffset).DateTime);
                        taskStart = created;
                        taskDue = created;
                    }

                    if (taskStart > taskDue)
                    {
                        var tmp = taskStart;
                        taskStart = taskDue;
                        taskDue = tmp;
                    }

                    // Jika tugas masih berjalan (belum selesai) dan dueDate di masa lampau, anggap berlanjut hingga hari ini
                    if (task.Status != Domain.Enums.TaskStatus.Done)
                    {
                        if (taskDue < today && taskStart <= today)
                        {
                            taskDue = today;
                        }
                    }

                    // Batasi ke rentang tanggal yang valid dan wajar
                    if (taskStart < minAllowedDate) taskStart = minAllowedDate;
                    if (taskDue > maxAllowedDate) taskDue = maxAllowedDate;
                    if (taskStart > taskDue) taskStart = taskDue;

                    // If specific date requested, clamp or filter
                    if (date.HasValue)
                    {
                        if (date.Value < taskStart || date.Value > taskDue) continue;
                        taskStart = date.Value;
                        taskDue = date.Value;
                    }
                    else if (month.HasValue && year.HasValue)
                    {
                        var mStart = new DateOnly(year.Value, month.Value, 1);
                        var mEnd = new DateOnly(year.Value, month.Value, DateTime.DaysInMonth(year.Value, month.Value));
                        if (taskDue < mStart || taskStart > mEnd) continue;
                        taskStart = taskStart < mStart ? mStart : taskStart;
                        taskDue = taskDue > mEnd ? mEnd : taskDue;
                    }

                    for (var cur = taskStart; cur <= taskDue; cur = cur.AddDays(1))
                    {
                        // Skip weekends & holidays
                        if (cur.DayOfWeek == DayOfWeek.Saturday || cur.DayOfWeek == DayOfWeek.Sunday || holidaySet.Contains(cur))
                        {
                            continue;
                        }

                        if (!dateTaskMap.ContainsKey(cur))
                        {
                            dateTaskMap[cur] = new List<WorkTask>();
                        }
                        if (!dateTaskMap[cur].Any(t => t.Id == task.Id))
                        {
                            dateTaskMap[cur].Add(task);
                        }
                    }
                }

                if (dateTaskMap.Count == 0) continue;

                // Load existing attendances for this user in batch (O(1) memory lookup)
                var userActiveDates = dateTaskMap.Keys.ToList();
                var minDate = userActiveDates.Min();
                var maxDate = userActiveDates.Max();

                var existingAttendances = await _context.Attendances
                    .Where(a => a.UserId == user.Id && a.Date >= minDate && a.Date <= maxDate)
                    .ToListAsync();

                var existingAttMap = existingAttendances
                    .GroupBy(a => a.Date)
                    .ToDictionary(g => g.Key, g => g.First());

                var userSchedule = await WorkScheduleHelper.GetUserWorkScheduleAsync(_context, user.Id);
                var useRandomize = randomize ?? userSchedule.RandomizeEnabled;
                var rangeMinutes = randomizeRangeMinutes ?? userSchedule.RandomizeRangeMinutes;

                foreach (var kvp in dateTaskMap)
                {
                    var curDate = kvp.Key;
                    var tasksOnDate = kvp.Value;

                    var (clockInUtc, clockOutUtc, totalHours) = WorkScheduleHelper.BuildAttendanceTimes(
                        curDate,
                        userSchedule.WorkStartTime,
                        userSchedule.WorkEndTime,
                        useRandomize,
                        rangeMinutes);
                    var taskTitles = string.Join(", ", tasksOnDate.Take(2).Select(t => t.Title.Length > 80 ? t.Title.Substring(0, 77) + "..." : t.Title));
                    if (tasksOnDate.Count > 2) taskTitles += $" (+{tasksOnDate.Count - 2} lainnya)";
                    var modeInfo = useRandomize
                        ? $"{userSchedule.WorkStartTime}-{userSchedule.WorkEndTime} Acak"
                        : $"{userSchedule.WorkStartTime}-{userSchedule.WorkEndTime}";
                    var notesText = $"Presensi sinkronisasi tugas harian ({modeInfo}): {taskTitles}";
                    if (notesText.Length > 450) notesText = notesText.Substring(0, 447) + "...";

                    if (!existingAttMap.TryGetValue(curDate, out var existingAtt))
                    {
                        existingAtt = new Attendance
                        {
                            UserId = user.Id,
                            Date = curDate,
                            Type = AttendanceType.Present,
                            WorkLocation = WorkLocation.WFO,
                            ClockIn = clockInUtc,
                            ClockOut = clockOutUtc,
                            TotalHours = totalHours,
                            Status = 2, // Approved
                            Notes = notesText,
                            CreatedAt = DateTimeOffset.UtcNow,
                            UpdatedAt = DateTimeOffset.UtcNow
                        };
                        _context.Attendances.Add(existingAtt);
                        existingAttMap[curDate] = existingAtt;
                        totalSynced++;
                    }
                    else
                    {
                        existingAtt.Type = AttendanceType.Present;
                        existingAtt.WorkLocation = WorkLocation.WFO;
                        existingAtt.ClockIn = clockInUtc;
                        existingAtt.ClockOut = clockOutUtc;
                        existingAtt.TotalHours = totalHours;
                        existingAtt.Status = 2; // Approved
                        existingAtt.Notes = notesText;
                        existingAtt.UpdatedAt = DateTimeOffset.UtcNow;
                        totalSynced++;
                    }
                }
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                message = $"Presensi berhasil disinkronkan: {totalSynced} entri kehadiran (8 Jam/hari) diperbarui untuk {users.Count} personel.",
                syncedCount = totalSynced,
                usersCount = users.Count
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                success = false,
                message = $"Gagal sinkronisasi presensi: {ex.Message}",
                error = ex.ToString()
            });
        }
    }
}
