using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Domain.Enums;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;
using TrackerKerja.WebApi.Controllers;
using Xunit;

namespace TrackerKerja.Tests;

public class WorkScheduleAndTaskDurationTests
{
    private sealed class TestTenantService : ICurrentTenantService
    {
        public int? CompanyId { get; set; } = 1;
        public string? CompanyCode { get; set; } = "DEMO";
        public string? UserId { get; set; } = "usr-demo-1";
        public bool IsAdmin { get; set; } = false;
        public bool IsSuperAdmin { get; set; } = false;
        public bool IsProjectManager { get; set; } = false;
        public bool IsPurgeAdmin => IsAdmin;
    }

    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"WorkScheduleTests_{Guid.NewGuid()}")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task TaskDuration_WhenAlignEnabled_FollowsDefault08To17AndChainsSessions()
    {
        using var db = CreateDbContext();
        var userId = "usr-align-1";
        var targetDate = new DateOnly(2026, 12, 1);

        // Default align is true and default schedule is 08:00 - 17:00
        var first = await WorkScheduleHelper.ResolveTaskSessionWindowAsync(db, userId, 120, targetDate);
        Assert.True(first.AlignedWithWorkingHours);
        Assert.Equal("08:00", first.WorkStartTime);
        Assert.Equal("17:00", first.WorkEndTime);
        Assert.Equal(8, first.StartTimeUtc.ToOffset(WorkScheduleHelper.WibOffset).Hour);
        Assert.Equal(0, first.StartTimeUtc.ToOffset(WorkScheduleHelper.WibOffset).Minute);
        Assert.Equal(10, first.EndTimeUtc.ToOffset(WorkScheduleHelper.WibOffset).Hour);
        Assert.Equal(0, first.EndTimeUtc.ToOffset(WorkScheduleHelper.WibOffset).Minute);

        // Record first session and resolve a second 180-min session on same day -> should chain 10:00 - 13:00
        db.Sessions.Add(new WorkSession
        {
            TaskId = 1,
            UserId = userId,
            StartTime = first.StartTimeUtc,
            EndTime = first.EndTimeUtc,
            Duration = 7200,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var second = await WorkScheduleHelper.ResolveTaskSessionWindowAsync(db, userId, 180, targetDate);
        Assert.True(second.AlignedWithWorkingHours);
        Assert.Equal(10, second.StartTimeUtc.ToOffset(WorkScheduleHelper.WibOffset).Hour);
        Assert.Equal(13, second.EndTimeUtc.ToOffset(WorkScheduleHelper.WibOffset).Hour);
    }

    [Fact]
    public async Task TaskDuration_WhenAlignDisabled_StartsFromCurrentTime()
    {
        using var db = CreateDbContext();
        db.SystemSettings.Add(new SystemSetting
        {
            Key = WorkScheduleHelper.AlignWithWorkingHoursKey,
            Value = "false",
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var fixedNowUtc = new DateTimeOffset(2026, 12, 1, 14, 25, 0, TimeSpan.Zero);
        var resolved = await WorkScheduleHelper.ResolveTaskSessionWindowAsync(
            db, "usr-now-1", 90, null, fixedNowUtc);

        Assert.False(resolved.AlignedWithWorkingHours);
        Assert.Equal(fixedNowUtc, resolved.StartTimeUtc);
        Assert.Equal(fixedNowUtc.AddMinutes(90), resolved.EndTimeUtc);
    }

    [Fact]
    public async Task TaskDuration_RespectsUserCustomWorkScheduleFromAttendance()
    {
        using var db = CreateDbContext();
        var userId = "usr-custom-schedule";
        await WorkScheduleHelper.SaveUserWorkScheduleAsync(db, userId, new UpdateUserWorkScheduleRequest(
            "09:30",
            "18:30",
            true,
            15));

        var resolved = await WorkScheduleHelper.ResolveTaskSessionWindowAsync(
            db, userId, 120, new DateOnly(2026, 12, 1));

        Assert.True(resolved.AlignedWithWorkingHours);
        Assert.Equal("09:30", resolved.WorkStartTime);
        Assert.Equal("18:30", resolved.WorkEndTime);
        Assert.Equal(9, resolved.StartTimeUtc.ToOffset(WorkScheduleHelper.WibOffset).Hour);
        Assert.Equal(30, resolved.StartTimeUtc.ToOffset(WorkScheduleHelper.WibOffset).Minute);
        Assert.Equal(11, resolved.EndTimeUtc.ToOffset(WorkScheduleHelper.WibOffset).Hour);
        Assert.Equal(30, resolved.EndTimeUtc.ToOffset(WorkScheduleHelper.WibOffset).Minute);
    }

    [Fact]
    public void BuildAttendanceTimes_DefaultIs08To17_AndRandomizeStaysWithinRange()
    {
        var date = new DateOnly(2026, 12, 1);

        var (inDef, outDef, hrsDef) = WorkScheduleHelper.BuildAttendanceTimes(
            date, "08:00", "17:00", randomize: false, randomizeRangeMinutes: 15);
        Assert.Equal("08:00", inDef.ToOffset(WorkScheduleHelper.WibOffset).ToString("HH:mm"));
        Assert.Equal("17:00", outDef.ToOffset(WorkScheduleHelper.WibOffset).ToString("HH:mm"));
        Assert.Equal(8.0, hrsDef);

        var rng = new Random(42);
        for (int i = 0; i < 20; i++)
        {
            var (inRnd, outRnd, hrsRnd) = WorkScheduleHelper.BuildAttendanceTimes(
                date, "08:00", "17:00", randomize: true, randomizeRangeMinutes: 15, rng: rng);
            var inWib = inRnd.ToOffset(WorkScheduleHelper.WibOffset);
            var outWib = outRnd.ToOffset(WorkScheduleHelper.WibOffset);
            var baseIn = new DateTimeOffset(2026, 12, 1, 8, 0, 0, WorkScheduleHelper.WibOffset);
            var baseOut = new DateTimeOffset(2026, 12, 1, 17, 0, 0, WorkScheduleHelper.WibOffset);

            Assert.InRange((inWib - baseIn).TotalMinutes, -15, 15);
            Assert.InRange((outWib - baseOut).TotalMinutes, -15, 15);
            Assert.True(hrsRnd > 0);
        }
    }

    [Fact]
    public async Task AttendancesController_GenerateScheduleAndUpdateWorkSchedule_WorksForRegularUser()
    {
        using var db = CreateDbContext();
        var tenant = new TestTenantService { UserId = "usr-att-1", IsAdmin = false };
        var controller = new AttendancesController(db, tenant);

        var updateRes = await controller.UpdateWorkSchedule(new UpdateUserWorkScheduleRequest("08:00", "17:00", true, 10));
        Assert.IsType<OkObjectResult>(updateRes);

        var genRes = await controller.GenerateScheduleAttendance(new GenerateScheduleAttendanceRequest(
            Date: new DateOnly(2026, 12, 1),
            WorkLocation: WorkLocation.WFO,
            WorkStartTime: "08:00",
            WorkEndTime: "17:00",
            Randomize: false,
            RandomizeRangeMinutes: 10,
            OverwriteExisting: true));
        Assert.IsType<OkObjectResult>(genRes);

        var saved = await db.Attendances.FirstOrDefaultAsync(a => a.UserId == "usr-att-1" && a.Date == new DateOnly(2026, 12, 1));
        Assert.NotNull(saved);
        Assert.Equal("08:00", saved!.ClockIn!.Value.ToOffset(WorkScheduleHelper.WibOffset).ToString("HH:mm"));
        Assert.Equal("17:00", saved.ClockOut!.Value.ToOffset(WorkScheduleHelper.WibOffset).ToString("HH:mm"));
        Assert.Equal(8.0, saved.TotalHours);
    }

    [Fact]
    public async Task TasksController_AddTaskDuration_CreatesAlignedSession()
    {
        using var db = CreateDbContext();
        var tenant = new TestTenantService { UserId = "usr-task-1", CompanyId = 1 };
        db.Companies.Add(new Company { Id = 1, Name = "PT Demo", Code = "DEMO" });
        db.Tasks.Add(new WorkTask
        {
            Id = 500,
            Title = "Uji Durasi Kerja",
            CompanyId = 1,
            AssignedToUserId = "usr-task-1",
            CreatedByUserId = "usr-task-1",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var controller = new TasksController(db, tenant);
        var result = await controller.AddTaskDuration(500, new AddTaskDurationRequest(
            DurationMinutes: 120,
            WorkDate: new DateOnly(2026, 12, 1),
            Notes: "Implementasi modul"));

        Assert.IsType<OkObjectResult>(result);
        var session = await db.Sessions.FirstOrDefaultAsync(s => s.TaskId == 500);
        Assert.NotNull(session);
        Assert.Equal(7200, session!.Duration);
        Assert.Equal("08:00", session.StartTime.ToOffset(WorkScheduleHelper.WibOffset).ToString("HH:mm"));
        Assert.Equal("10:00", session.EndTime!.Value.ToOffset(WorkScheduleHelper.WibOffset).ToString("HH:mm"));
    }
}
