using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Domain.Enums;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;
using Xunit;

namespace TrackerKerja.Tests;

public class AutomatedTimesheetGeneratorServiceTests
{
    private readonly AppDbContext _context;
    private readonly AutomatedTimesheetGeneratorService _service;

    public AutomatedTimesheetGeneratorServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new AppDbContext(options);

        // Seed Company, Users, Tasks, Period
        var company = new Company { Id = 10, Name = "ELISTEC Corporation", Code = "ELISTEC" };
        _context.Companies.Add(company);

        var user = new AppUser
        {
            Id = "syafix",
            Email = "syafix@elistec.com",
            FullName = "Syafix Said",
            UserName = "Syafix",
            CompanyId = 10,
            IsApproved = true
        };
        _context.Users.Add(user);

        // Period from Thursday 2026-09-03 to Monday 2026-09-07 (3 working days: Thu, Fri, Mon)
        var period = new TimesheetPeriod
        {
            Id = 1,
            CompanyId = 10,
            PeriodCode = "09/26",
            Name = "September 2026",
            StartDate = new DateOnly(2026, 9, 3),
            EndDate = new DateOnly(2026, 9, 7),
            WorkingDaysCount = 3
        };
        _context.TimesheetPeriods.Add(period);

        var project = new Project { Id = 1, Name = "Integrasi TCES TICS", CompanyId = 10 };
        _context.Projects.Add(project);

        _context.SaveChanges();

        _service = new AutomatedTimesheetGeneratorService(_context);
    }

    [Fact]
    public async Task GenerateTimesheets_WithSingleTask_ShouldAllocate8Hours_ForSingleDayOnly_AndSingleSession()
    {
        var task = new WorkTask
        {
            Id = 101,
            Title = "Task Tunggal",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.Medium,
            StartDate = new DateTimeOffset(2026, 9, 3, 0, 0, 0, TimeSpan.Zero),
            DueDate = new DateTimeOffset(2026, 9, 3, 0, 0, 0, TimeSpan.Zero)
        };
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        var request = new AutoGenerateTimesheetRequest(
            CompanyId: 10,
            PeriodId: 1,
            UserId: "syafix",
            Mode: "Overwrite"
        );

        var result = await _service.GenerateTimesheetsAsync(request, 10);

        result.Success.Should().BeTrue();
        result.UsersProcessedCount.Should().Be(1);
        result.TotalHoursGenerated.Should().Be(8.0); // Only 1 task = 1 day = 8 hours

        // Verify sessions: exactly 1 day and 1 session (not split into morning/afternoon)
        var sessions = await _context.Sessions.Where(s => s.UserId == "syafix").ToListAsync();
        sessions.Should().HaveCount(1);
        sessions[0].Duration.Should().Be(28800);
        sessions[0].TaskId.Should().Be(101);

        // Group by Date: only 1 day (Thu 2026-09-03)
        var dates = sessions.Select(s => DateOnly.FromDateTime(s.StartTime.Date)).Distinct().ToList();
        dates.Should().Equal(new DateOnly(2026, 9, 3));

        // Attendance records created for only that 1 working day
        var attendances = await _context.Attendances.Where(a => a.UserId == "syafix").ToListAsync();
        attendances.Should().HaveCount(1);
        attendances[0].Date.Should().Be(new DateOnly(2026, 9, 3));
        attendances[0].WorkLocation.Should().Be(WorkLocation.WFO);
    }

    [Fact]
    public async Task GenerateTimesheets_WithTwoTasks_ShouldGenerateTwoDaysOnly_WithoutArtificialRepetition()
    {
        var task1 = new WorkTask
        {
            Id = 102,
            Title = "Task Pertama",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.High,
            StartDate = new DateTimeOffset(2026, 9, 3, 0, 0, 0, TimeSpan.Zero),
            DueDate = new DateTimeOffset(2026, 9, 3, 0, 0, 0, TimeSpan.Zero)
        };
        var task2 = new WorkTask
        {
            Id = 103,
            Title = "Task Kedua",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.Medium,
            StartDate = new DateTimeOffset(2026, 9, 4, 0, 0, 0, TimeSpan.Zero),
            DueDate = new DateTimeOffset(2026, 9, 4, 0, 0, 0, TimeSpan.Zero)
        };
        _context.Tasks.AddRange(task1, task2);
        await _context.SaveChangesAsync();

        var request = new AutoGenerateTimesheetRequest(10, 1, "syafix", "Overwrite");
        var result = await _service.GenerateTimesheetsAsync(request, 10);

        result.Success.Should().BeTrue();
        result.TotalHoursGenerated.Should().Be(16.0); // 2 tasks = 2 days = 16 hours

        var sessions = await _context.Sessions.Where(s => s.UserId == "syafix").ToListAsync();
        sessions.Should().HaveCount(2); // 1 session per task per day
        sessions.All(s => s.Duration == 28800).Should().BeTrue();

        var dates = sessions.Select(s => DateOnly.FromDateTime(s.StartTime.Date)).Distinct().OrderBy(d => d).ToList();
        dates.Should().Equal(new DateOnly(2026, 9, 3), new DateOnly(2026, 9, 4));

        // Monday 2026-09-07 should NOT have any sessions or attendances
        dates.Should().NotContain(new DateOnly(2026, 9, 7));

        var attendances = await _context.Attendances.Where(a => a.UserId == "syafix").ToListAsync();
        attendances.Should().HaveCount(2);
    }

    [Fact]
    public async Task GenerateTimesheets_WithMultipleTasks_ShouldAllocateOneDayPerTask_SummingTo8HoursEach()
    {
        // 2 tasks: Critical and Low
        var taskCritical = new WorkTask
        {
            Id = 201,
            Title = "Task Critical",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.Critical,
            StartDate = new DateTimeOffset(2026, 9, 3, 0, 0, 0, TimeSpan.Zero),
            DueDate = new DateTimeOffset(2026, 9, 3, 0, 0, 0, TimeSpan.Zero)
        };
        var taskLow = new WorkTask
        {
            Id = 202,
            Title = "Task Low",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.Low,
            StartDate = new DateTimeOffset(2026, 9, 4, 0, 0, 0, TimeSpan.Zero),
            DueDate = new DateTimeOffset(2026, 9, 4, 0, 0, 0, TimeSpan.Zero)
        };
        _context.Tasks.AddRange(taskCritical, taskLow);
        await _context.SaveChangesAsync();

        var request = new AutoGenerateTimesheetRequest(
            CompanyId: 10,
            PeriodId: 1,
            UserId: "syafix",
            Mode: "Overwrite"
        );

        var result = await _service.GenerateTimesheetsAsync(request, 10);
        result.Success.Should().BeTrue();
        result.TotalHoursGenerated.Should().Be(16.0);

        var sessions = await _context.Sessions.Where(s => s.UserId == "syafix").ToListAsync();
        sessions.Should().HaveCount(2);

        // Check for Thursday 2026-09-03
        var thuSessions = sessions.Where(s => DateOnly.FromDateTime(s.StartTime.Date) == new DateOnly(2026, 9, 3)).ToList();
        thuSessions.Should().HaveCount(1);
        thuSessions[0].Duration.Should().Be(28800);
        thuSessions[0].TaskId.Should().Be(201);

        // Check for Friday 2026-09-04
        var friSessions = sessions.Where(s => DateOnly.FromDateTime(s.StartTime.Date) == new DateOnly(2026, 9, 4)).ToList();
        friSessions.Should().HaveCount(1);
        friSessions[0].Duration.Should().Be(28800);
        friSessions[0].TaskId.Should().Be(202);
    }

    [Fact]
    public async Task GenerateTimesheets_ShouldSkipWeekends()
    {
        var task = new WorkTask
        {
            Id = 301,
            Title = "Tugas Harian",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.Medium,
            StartDate = new DateOnly(2026, 9, 1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            DueDate = new DateOnly(2026, 9, 30).ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc)
        };
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        var request = new AutoGenerateTimesheetRequest(
            CompanyId: 10,
            PeriodId: 1,
            UserId: "syafix",
            Mode: "Overwrite"
        );

        await _service.GenerateTimesheetsAsync(request, 10);

        var sessions = await _context.Sessions.Where(s => s.UserId == "syafix").ToListAsync();
        // Saturday 2026-09-05 and Sunday 2026-09-06 should NOT have sessions
        sessions.Any(s => s.StartTime.DayOfWeek == DayOfWeek.Saturday).Should().BeFalse();
        sessions.Any(s => s.StartTime.DayOfWeek == DayOfWeek.Sunday).Should().BeFalse();
    }

    [Fact]
    public async Task GenerateTimesheets_EndToEnd_ShouldExportToValidElistecExcel()
    {
        // 1. Setup Tasks
        var task1 = new WorkTask
        {
            Id = 501,
            Title = "Implementasi Backend API",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.High,
            StartDate = new DateOnly(2026, 9, 3).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            DueDate = new DateOnly(2026, 9, 4).ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc)
        };
        var task2 = new WorkTask
        {
            Id = 502,
            Title = "Review Security & Auth",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.Medium,
            StartDate = new DateOnly(2026, 9, 4).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            DueDate = new DateOnly(2026, 9, 4).ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc)
        };
        _context.Tasks.AddRange(task1, task2);
        await _context.SaveChangesAsync();

        // 2. Auto Generate
        var request = new AutoGenerateTimesheetRequest(10, 1, "syafix", "Overwrite");
        var genResult = await _service.GenerateTimesheetsAsync(request, 10);
        genResult.Success.Should().BeTrue();

        // 3. Export to Excel using ClosedXmlCompanyTimesheetExportService
        var exportService = new ClosedXmlCompanyTimesheetExportService(_context);
        var bytes = await exportService.ExportUserTimesheetAsync(10, 1, "syafix");
        bytes.Should().NotBeNull();
        bytes.Length.Should().BeGreaterThan(0);

        // 4. Save and inspect
        Directory.CreateDirectory("test-results");
        var outputPath = Path.Combine("test-results", "auto_generated_elistec_timesheet.xlsx");
        await File.WriteAllBytesAsync(outputPath, bytes);

        using var ms = new MemoryStream(bytes);
        using var workbook = new ClosedXML.Excel.XLWorkbook(ms);
        var ws = workbook.Worksheet(1);

        ws.Cell("B4").GetString().Should().Contain("3 DAYS");
        ws.Cell("B5").GetString().Should().Be("Syafix Said");

        // Verify that there are sessions generated
        var row8 = ws.Cell("A8").GetString();
        row8.Should().StartWith("TSK-");
    }

    [Fact]
    public async Task GenerateTimesheets_WithEmptyTimesheetTasks_ShouldTakeAndGenerateAllEmptyTasks()
    {
        // 3 tasks with empty timesheet (no sessions) within September period
        var emptyTask1 = new WorkTask
        {
            Id = 601,
            Title = "Task Kosong 1",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.High,
            StartDate = new DateOnly(2026, 9, 3).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            DueDate = new DateOnly(2026, 9, 3).ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc)
        };
        var emptyTask2 = new WorkTask
        {
            Id = 602,
            Title = "Task Kosong 2",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.Medium,
            StartDate = new DateOnly(2026, 9, 4).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            DueDate = new DateOnly(2026, 9, 4).ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc)
        };
        var emptyTask3 = new WorkTask
        {
            Id = 603,
            Title = "Task Kosong 3",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.Low,
            StartDate = new DateOnly(2026, 9, 7).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            DueDate = new DateOnly(2026, 9, 7).ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc)
        };
        _context.Tasks.AddRange(emptyTask1, emptyTask2, emptyTask3);
        await _context.SaveChangesAsync();

        var request = new AutoGenerateTimesheetRequest(10, 1, "syafix", "Overwrite");
        var result = await _service.GenerateTimesheetsAsync(request, 10);

        result.Success.Should().BeTrue();

        // Verify that all 3 empty tasks now have generated sessions
        var taskIdsWithSessions = await _context.Sessions
            .Where(s => s.UserId == "syafix")
            .Select(s => s.TaskId)
            .Distinct()
            .ToListAsync();

        taskIdsWithSessions.Should().Contain(601);
        taskIdsWithSessions.Should().Contain(602);
        taskIdsWithSessions.Should().Contain(603);
    }

    [Fact]
    public async Task GenerateTimesheets_WithCrossCompanyTasksAssignedToUser_ShouldSynchronizeAndGenerate()
    {
        // Task assigned to user in company 10, but task's CompanyId is 99
        var crossTask = new WorkTask
        {
            Id = 701,
            Title = "Task Cross Company",
            CompanyId = 99,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.High,
            StartDate = new DateOnly(2026, 9, 3).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            DueDate = new DateOnly(2026, 9, 7).ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc)
        };
        _context.Tasks.Add(crossTask);
        await _context.SaveChangesAsync();

        var request = new AutoGenerateTimesheetRequest(10, 1, "syafix", "Overwrite");
        var result = await _service.GenerateTimesheetsAsync(request, 10);

        result.Success.Should().BeTrue();

        // Check task CompanyId was synced to 10
        var updatedTask = await _context.Tasks.FindAsync(701);
        updatedTask!.CompanyId.Should().Be(10);

        // Check sessions generated for this task
        var sessions = await _context.Sessions.Where(s => s.TaskId == 701).ToListAsync();
        sessions.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GenerateTimesheets_TasksShouldMatchTheirExactDates_AndConsolidateMultipleOccurrencesInDay()
    {
        // 3 tasks with distinct specific dates in September 2026:
        // Task A on 2026-09-03 (Thu)
        // Task B on 2026-09-04 (Fri)
        // Task C on 2026-09-07 (Mon)
        var taskA1 = new WorkTask
        {
            Id = 801,
            Title = "Task A Pertemuan Kickoff",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.High,
            StartDate = new DateTimeOffset(2026, 9, 3, 8, 0, 0, TimeSpan.FromHours(7)),
            DueDate = new DateTimeOffset(2026, 9, 3, 17, 0, 0, TimeSpan.FromHours(7))
        };
        // Duplicate Task A on same day 2026-09-03
        var taskA2 = new WorkTask
        {
            Id = 802,
            Title = "Task A Pertemuan Kickoff",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.High,
            StartDate = new DateTimeOffset(2026, 9, 3, 10, 0, 0, TimeSpan.FromHours(7)),
            DueDate = new DateTimeOffset(2026, 9, 3, 15, 0, 0, TimeSpan.FromHours(7))
        };
        var taskB = new WorkTask
        {
            Id = 803,
            Title = "Task B Konfigurasi Router",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.Medium,
            StartDate = new DateTimeOffset(2026, 9, 7, 8, 0, 0, TimeSpan.FromHours(7)), // Scheduled for Monday Sep 7, NOT Sep 4!
            DueDate = new DateTimeOffset(2026, 9, 7, 17, 0, 0, TimeSpan.FromHours(7))
        };

        _context.Tasks.AddRange(taskA1, taskA2, taskB);
        await _context.SaveChangesAsync();

        var request = new AutoGenerateTimesheetRequest(10, 1, "syafix", "Overwrite");
        var result = await _service.GenerateTimesheetsAsync(request, 10);

        result.Success.Should().BeTrue();

        var sessions = await _context.Sessions
            .Include(s => s.Task)
            .Where(s => s.UserId == "syafix" && (s.TaskId == 801 || s.TaskId == 802 || s.TaskId == 803))
            .ToListAsync();

        // Task A was scheduled on Sep 3
        var sep3Sessions = sessions.Where(s => DateOnly.FromDateTime(s.StartTime.ToOffset(TimeSpan.FromHours(7)).DateTime) == new DateOnly(2026, 9, 3)).ToList();
        sep3Sessions.Should().NotBeEmpty();
        sep3Sessions.Sum(s => s.Duration).Should().Be(28800); // exactly 8 hours on Sep 3

        // Task B was scheduled on Sep 7, so it MUST be on Sep 7, NOT Sep 4!
        var sep7Sessions = sessions.Where(s => DateOnly.FromDateTime(s.StartTime.ToOffset(TimeSpan.FromHours(7)).DateTime) == new DateOnly(2026, 9, 7)).ToList();
        sep7Sessions.Should().HaveCount(1);
        sep7Sessions[0].Task.Title.Should().Be("Task B Konfigurasi Router");
        sep7Sessions[0].Duration.Should().Be(28800);

        // Friday Sep 4 should NOT have Task B mistakenly placed on it
        var sep4Sessions = sessions.Where(s => DateOnly.FromDateTime(s.StartTime.ToOffset(TimeSpan.FromHours(7)).DateTime) == new DateOnly(2026, 9, 4)).ToList();
        sep4Sessions.Should().BeEmpty();
    }

    [Fact]
    public async Task GenerateTimesheets_TasksFromPreviousMonths_ShouldNeverBeIncludedOrCarriedOverToNewPeriod()
    {
        // Task from August 2026 (StartDate: 2026-08-07, DueDate: 2026-08-12)
        var augustTask = new WorkTask
        {
            Id = 901,
            Title = "Membuat Diagram HLD dan LLD API Integration",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.High,
            StartDate = new DateTimeOffset(2026, 8, 7, 8, 0, 0, TimeSpan.FromHours(7)),
            DueDate = new DateTimeOffset(2026, 8, 12, 17, 0, 0, TimeSpan.FromHours(7))
        };

        // Task from September 2026 within Period 1 (StartDate: 2026-09-03, DueDate: 2026-09-07)
        var septemberTask = new WorkTask
        {
            Id = 902,
            Title = "Implementasi Fitur Reporting Periode September",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.Medium,
            StartDate = new DateTimeOffset(2026, 9, 3, 8, 0, 0, TimeSpan.FromHours(7)),
            DueDate = new DateTimeOffset(2026, 9, 3, 17, 0, 0, TimeSpan.FromHours(7))
        };

        _context.Tasks.AddRange(augustTask, septemberTask);
        await _context.SaveChangesAsync();

        // Run generator for September 2026 (Period 1: 2026-09-03 to 2026-09-07)
        var request = new AutoGenerateTimesheetRequest(10, 1, "syafix", "Overwrite");
        var result = await _service.GenerateTimesheetsAsync(request, 10);

        result.Success.Should().BeTrue();

        var sessions = await _context.Sessions
            .Include(s => s.Task)
            .Where(s => s.UserId == "syafix" && (s.TaskId == 901 || s.TaskId == 902))
            .ToListAsync();

        // The September task should have generated sessions
        sessions.Any(s => s.TaskId == 902).Should().BeTrue();

        // The August task (Membuat Diagram HLD dan LLD API Integration) MUST NOT have any sessions generated in September!
        sessions.Any(s => s.TaskId == 901).Should().BeFalse();
    }

    [Fact]
    public async Task GenerateTimesheets_MultiDayTask_ShouldCarryOverToEveryWorkingDayInDateRange()
    {
        // Period 1: 2026-09-03 (Thu) to 2026-09-07 (Mon) -> Working days: Sep 3 (Thu), Sep 4 (Fri), Sep 7 (Mon)
        var multiDayTask = new WorkTask
        {
            Id = 950,
            Title = "Pengembangan Modul Integrasi Pembayaran",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.High,
            StartDate = new DateTimeOffset(2026, 9, 3, 8, 0, 0, TimeSpan.FromHours(7)),
            DueDate = new DateTimeOffset(2026, 9, 7, 17, 0, 0, TimeSpan.FromHours(7))
        };

        _context.Tasks.Add(multiDayTask);
        await _context.SaveChangesAsync();

        var request = new AutoGenerateTimesheetRequest(10, 1, "syafix", "Overwrite");
        var result = await _service.GenerateTimesheetsAsync(request, 10);

        result.Success.Should().BeTrue();

        var sessions = await _context.Sessions
            .Where(s => s.UserId == "syafix" && s.TaskId == 950)
            .OrderBy(s => s.StartTime)
            .ToListAsync();

        // Must be generated on all 3 working days (Sep 3, Sep 4, Sep 7)
        sessions.Should().HaveCount(3);

        var dates = sessions.Select(s => DateOnly.FromDateTime(s.StartTime.ToOffset(TimeSpan.FromHours(7)).DateTime)).ToList();
        dates.Should().ContainInOrder(new DateOnly(2026, 9, 3), new DateOnly(2026, 9, 4), new DateOnly(2026, 9, 7));

        // Each working day should receive 8 hours (28,800 seconds)
        sessions.All(s => s.Duration == 28800).Should().BeTrue();
    }

    [Fact]
    public async Task GenerateTimesheets_MultiDayTask_ShouldSkipHolidaysInPeriod()
    {
        // Add a holiday on Friday 2026-09-04
        _context.Holidays.Add(new Holiday
        {
            Date = new DateOnly(2026, 9, 4),
            Name = "Hari Cuti Bersama Khusus",
            IsNational = true,
            CompanyId = null
        });

        // Task spans Sep 3 to Sep 7
        var multiDayTask = new WorkTask
        {
            Id = 960,
            Title = "Audit Arsitektur Sistem Pembayaran",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.High,
            StartDate = new DateTimeOffset(2026, 9, 3, 8, 0, 0, TimeSpan.FromHours(7)),
            DueDate = new DateTimeOffset(2026, 9, 7, 17, 0, 0, TimeSpan.FromHours(7))
        };

        _context.Tasks.Add(multiDayTask);
        await _context.SaveChangesAsync();

        var request = new AutoGenerateTimesheetRequest(10, 1, "syafix", "Overwrite");
        var result = await _service.GenerateTimesheetsAsync(request, 10);

        result.Success.Should().BeTrue();

        var sessions = await _context.Sessions
            .Where(s => s.UserId == "syafix" && s.TaskId == 960)
            .OrderBy(s => s.StartTime)
            .ToListAsync();

        // Friday Sep 4 is a holiday, so it MUST be skipped! Only Sep 3 and Sep 7 generated.
        sessions.Should().HaveCount(2);

        var dates = sessions.Select(s => DateOnly.FromDateTime(s.StartTime.ToOffset(TimeSpan.FromHours(7)).DateTime)).ToList();
        dates.Should().ContainInOrder(new DateOnly(2026, 9, 3), new DateOnly(2026, 9, 7));
        dates.Should().NotContain(new DateOnly(2026, 9, 4));
    }

    [Fact]
    public async Task GenerateTimesheets_ShouldCreateOrUpdateAttendancesWithEightHoursAndApprovedStatus()
    {
        var task = new WorkTask
        {
            Id = 980,
            Title = "Implementasi Fitur Rekonsiliasi Otomatis",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.High,
            StartDate = new DateTimeOffset(2026, 9, 3, 8, 0, 0, TimeSpan.FromHours(7)),
            DueDate = new DateTimeOffset(2026, 9, 3, 17, 0, 0, TimeSpan.FromHours(7))
        };

        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        var request = new AutoGenerateTimesheetRequest(10, 1, "syafix", "Overwrite");
        var result = await _service.GenerateTimesheetsAsync(request, 10);

        result.Success.Should().BeTrue();
        result.AttendancesCreatedCount.Should().BeGreaterThan(0);

        var attendance = await _context.Attendances
            .FirstOrDefaultAsync(a => a.UserId == "syafix" && a.Date == new DateOnly(2026, 9, 3));

        attendance.Should().NotBeNull();
        attendance!.TotalHours.Should().Be(8.0);
        attendance.Status.Should().Be(2); // Approved
        attendance.Type.Should().Be(AttendanceType.Present);
        attendance.WorkLocation.Should().Be(WorkLocation.WFO);
        attendance.Notes.Should().Contain("8 Jam");
        attendance.Notes.Should().Contain("Implementasi Fitur Rekonsiliasi Otomatis");
    }

    [Fact]
    public async Task GenerateTimesheets_SameDueDateMultipleTasks_AndOverlappingDueDates_ShouldSplitTo8HoursPerDay_AndOverwriteRepeatedly()
    {
        // Aturan 2: 2 task dengan tanggal start & due date yang sama (2026-09-03) -> masing-masing 4 jam (total 8 jam)
        // Aturan 3: task3 (2026-09-03 s/d 2026-09-04) beririsan dengan keduanya pada 2026-09-03 (3 task = 8 jam)
        //           dan pada 2026-09-04 beririsan dengan task4 (2026-09-04 s/d 2026-09-07) -> 2 task = masing-masing 4 jam (total 8 jam)
        //           sedangkan 2026-09-07 hanya task4 -> full 8 jam (Aturan 1)
        var t1 = new WorkTask
        {
            Id = 991,
            Title = "Task Sama A",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.High,
            StartDate = new DateTimeOffset(2026, 9, 3, 8, 0, 0, TimeSpan.FromHours(7)),
            DueDate = new DateTimeOffset(2026, 9, 3, 17, 0, 0, TimeSpan.FromHours(7))
        };
        var t2 = new WorkTask
        {
            Id = 992,
            Title = "Task Sama B",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.Medium,
            StartDate = new DateTimeOffset(2026, 9, 3, 8, 0, 0, TimeSpan.FromHours(7)),
            DueDate = new DateTimeOffset(2026, 9, 3, 17, 0, 0, TimeSpan.FromHours(7))
        };
        var t3 = new WorkTask
        {
            Id = 993,
            Title = "Task Irisan C",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.Low,
            StartDate = new DateTimeOffset(2026, 9, 3, 8, 0, 0, TimeSpan.FromHours(7)),
            DueDate = new DateTimeOffset(2026, 9, 4, 17, 0, 0, TimeSpan.FromHours(7))
        };
        var t4 = new WorkTask
        {
            Id = 994,
            Title = "Task Lanjut D",
            CompanyId = 10,
            ProjectId = 1,
            AssignedToUserId = "syafix",
            Priority = TaskPriority.Medium,
            StartDate = new DateTimeOffset(2026, 9, 4, 8, 0, 0, TimeSpan.FromHours(7)),
            DueDate = new DateTimeOffset(2026, 9, 7, 17, 0, 0, TimeSpan.FromHours(7))
        };
        _context.Tasks.AddRange(t1, t2, t3, t4);
        await _context.SaveChangesAsync();

        var request = new AutoGenerateTimesheetRequest(10, 1, "syafix", "Overwrite");

        // Jalankan Overwrite 2x berturut-turut untuk memastikan tidak error/bentrok di ChangeTracker
        var res1 = await _service.GenerateTimesheetsAsync(request, 10);
        res1.Success.Should().BeTrue();
        var res2 = await _service.GenerateTimesheetsAsync(request, 10);
        res2.Success.Should().BeTrue();
        res2.TotalHoursGenerated.Should().Be(24.0); // 3 hari kerja x 8 jam

        var tz = TimeSpan.FromHours(7);
        var sessions = await _context.Sessions.Where(s => s.UserId == "syafix").ToListAsync();

        // 2026-09-03: 3 task (t1, t2, t3) dibagi rata hingga 28800 detik (8 jam)
        var sep3 = sessions.Where(s => DateOnly.FromDateTime(s.StartTime.ToOffset(tz).DateTime) == new DateOnly(2026, 9, 3)).ToList();
        sep3.Should().HaveCount(3);
        sep3.Sum(s => s.Duration).Should().Be(28800);

        // 2026-09-04: 2 task beririsan (t3, t4) -> masing-masing 14400 detik (4 jam), total 8 jam
        var sep4 = sessions.Where(s => DateOnly.FromDateTime(s.StartTime.ToOffset(tz).DateTime) == new DateOnly(2026, 9, 4)).ToList();
        sep4.Should().HaveCount(2);
        sep4.Sum(s => s.Duration).Should().Be(28800);
        sep4.All(s => s.Duration == 14400).Should().BeTrue();

        // 2026-09-07: hanya 1 task (t4) -> full 28800 detik (8 jam)
        var sep7 = sessions.Where(s => DateOnly.FromDateTime(s.StartTime.ToOffset(tz).DateTime) == new DateOnly(2026, 9, 7)).ToList();
        sep7.Should().HaveCount(1);
        sep7[0].TaskId.Should().Be(994);
        sep7[0].Duration.Should().Be(28800);

        // Pastikan absensi tersimpan 3 hari masing-masing 8.0 jam setelah Overwrite kedua
        var attendances = await _context.Attendances.Where(a => a.UserId == "syafix").ToListAsync();
        attendances.Should().HaveCount(3);
        attendances.All(a => Math.Abs(a.TotalHours - 8.0) < 0.001).Should().BeTrue();
    }
}
