using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;
using TrackerKerja.WebApi.Controllers;
using Xunit;

namespace TrackerKerja.Tests;

public class DevToolsSaveAsNoteTests
{
    private sealed class FakeTenantService : ICurrentTenantService
    {
        public int? CompanyId { get; set; } = 1;
        public string? CompanyCode { get; set; } = "MKT";
        public string? UserId { get; set; } = "usr-dev";
        public bool IsAdmin { get; set; } = false;
        public bool IsSuperAdmin { get; set; } = false;
        public bool IsProjectManager { get; set; } = false;
        public bool IsPurgeAdmin => false;
    }

    private static (AppDbContext db, FakeTenantService tenant) CreateDb()
    {
        var tenant = new FakeTenantService();
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"DevToolsSaveNote_{Guid.NewGuid()}")
            .Options;
        var db = new AppDbContext(opts, tenant);
        db.Companies.Add(new Company { Id = 1, Name = "MaktabIT", Code = "MKT" });
        db.Users.Add(new AppUser { Id = "usr-dev", FullName = "Dev", Email = "dev@mkt.local", UserName = "dev@mkt.local", CompanyId = 1, IsApproved = true });
        db.Tasks.Add(new WorkTask { Id = 42, Title = "Integrasi API", CompanyId = 1, AssignedToUserId = "usr-dev" });
        db.SaveChanges();
        return (db, tenant);
    }

    [Fact]
    public async Task JsonBeautifier_WithName_SavesFormattedJsonAsWorkNoteAndHistory()
    {
        var (db, tenant) = CreateDb();
        var controller = new DevToolsController(db, tenant);

        var res = await controller.FormatJson(new JsonFormatRequest(
            JsonString: "{\"hello\":\"world\",\"count\":3}",
            Name: "Payload API Integrasi",
            TaskId: 42));

        res.Should().BeOfType<OkObjectResult>();

        var note = await db.Notes.IgnoreQueryFilters().FirstOrDefaultAsync(n => n.Title == "Payload API Integrasi");
        note.Should().NotBeNull();
        note!.Category.Should().Be("JSON");
        note.TaskId.Should().Be(42);
        note.CompanyId.Should().Be(1);
        note.AuthorUserId.Should().Be("usr-dev");
        note.ContentHtml.Should().Contain("language-json");
        note.ContentHtml.Should().Contain("&quot;hello&quot;: &quot;world&quot;");

        var hist = await db.JsonHistories.FirstOrDefaultAsync(h => h.Name == "Payload API Integrasi");
        hist.Should().NotBeNull();
    }

    [Fact]
    public async Task SqlBeautifier_WithName_SavesFormattedSqlAsWorkNoteAndHistory()
    {
        var (db, tenant) = CreateDb();
        var formatter = new SqlFormatterService();
        var controller = new SqlToolsController(db, formatter, tenant);

        var res = await controller.FormatSql(new SqlFormatRequest(
            Sql: "select id, name from users where is_active = true",
            Dialect: "postgresql",
            Name: "Query User Aktif",
            TaskId: 42));

        res.Should().BeOfType<OkObjectResult>();

        var note = await db.Notes.IgnoreQueryFilters().FirstOrDefaultAsync(n => n.Title == "Query User Aktif");
        note.Should().NotBeNull();
        note!.Category.Should().Be("SQL");
        note.TaskId.Should().Be(42);
        note.CompanyId.Should().Be(1);
        note.AuthorUserId.Should().Be("usr-dev");
        note.ContentHtml.Should().Contain("language-sql");
        note.ContentHtml.Should().Contain("SELECT");

        var hist = await db.SqlHistories.FirstOrDefaultAsync(h => h.Name == "Query User Aktif");
        hist.Should().NotBeNull();
    }
}
