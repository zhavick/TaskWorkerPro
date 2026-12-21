using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.WebApi.Controllers;
using Xunit;

namespace TrackerKerja.Tests;

public class MasterHolidaysTests
{
    private sealed class FakeTenantService : ICurrentTenantService
    {
        public int? CompanyId { get; set; } = 1;
        public string? CompanyCode { get; set; } = "COMP1";
        public string? UserId { get; set; } = "usr-admin";
        public bool IsAdmin { get; set; } = true;
        public bool IsSuperAdmin { get; set; } = false;
        public bool IsProjectManager { get; set; } = false;
        public bool IsPurgeAdmin => true;
    }

    private static (AppDbContext db, MasterDataController controller) CreateSut()
    {
        var tenant = new FakeTenantService { CompanyId = 1, IsAdmin = true, IsSuperAdmin = false };
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"MasterHolidays_{Guid.NewGuid()}")
            .Options;
        var db = new AppDbContext(opts, tenant);

        db.Companies.AddRange(
            new Company { Id = 1, Name = "MaktabIT", Code = "MKT" },
            new Company { Id = 2, Name = "Elistec", Code = "ELS" }
        );
        db.SaveChanges();

        var controller = new MasterDataController(db)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, "usr-admin"),
                        new Claim(ClaimTypes.Role, "Administrator")
                    }, "mock"))
                }
            }
        };

        return (db, controller);
    }

    [Fact]
    public async Task CreateHoliday_NationalAndOtherCompany_BothImmediatelyAppearInGetHolidays()
    {
        var (db, controller) = CreateSut();

        // 1. Create national holiday
        var createNat = await controller.CreateHoliday(new CreateHolidayRequest(
            new DateOnly(2026, 8, 17),
            "Hari Kemerdekaan RI",
            "Libur Nasional",
            true,
            null));
        var natOk = createNat.Should().BeOfType<OkObjectResult>().Subject;
        var natDto = natOk.Value!.GetType().GetProperty("data")!.GetValue(natOk.Value) as HolidayDto;
        natDto.Should().NotBeNull();
        natDto!.Name.Should().Be("Hari Kemerdekaan RI");
        natDto.IsNational.Should().BeTrue();

        // 2. Create company-specific holiday for Company 2 while Admin belongs to Company 1
        var createComp2 = await controller.CreateHoliday(new CreateHolidayRequest(
            new DateOnly(2026, 12, 24),
            "Cuti Bersama Elistec",
            "Khusus Elistec",
            false,
            2));
        var comp2Ok = createComp2.Should().BeOfType<OkObjectResult>().Subject;
        var comp2Dto = comp2Ok.Value!.GetType().GetProperty("data")!.GetValue(comp2Ok.Value) as HolidayDto;
        comp2Dto.Should().NotBeNull();
        comp2Dto!.CompanyId.Should().Be(2);
        comp2Dto.CompanyName.Should().Be("Elistec");

        // 3. GetHolidays for 2026 must return BOTH holidays (not filtered out by CompanyId=1 tenant filter)
        var listRes = await controller.GetHolidays(year: 2026, companyId: null);
        var listOk = listRes.Should().BeOfType<OkObjectResult>().Subject;
        var listData = listOk.Value!.GetType().GetProperty("data")!.GetValue(listOk.Value) as List<HolidayDto>;
        listData.Should().NotBeNull();
        listData!.Should().HaveCount(2);
        listData.Select(h => h.Name).Should().Contain(new[] { "Hari Kemerdekaan RI", "Cuti Bersama Elistec" });

        // 4. Update & Delete holiday for Company 2 also work cleanly for Admin
        var updRes = await controller.UpdateHoliday(comp2Dto.Id, new UpdateHolidayRequest(
            new DateOnly(2026, 12, 25),
            "Cuti Akhir Tahun Elistec",
            null,
            false,
            2));
        updRes.Should().BeOfType<OkObjectResult>();

        var delRes = await controller.DeleteHoliday(comp2Dto.Id);
        delRes.Should().BeOfType<OkObjectResult>();
        (await db.Holidays.IgnoreQueryFilters().CountAsync()).Should().Be(1);
    }
}
