using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.WebApi.Controllers;
using Xunit;

namespace TrackerKerja.Tests;

public class MasterDataItemCategoriesControllerTests
{
    private readonly AppDbContext _context;

    public MasterDataItemCategoriesControllerTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new AppDbContext(options);

        var company = new Company { Id = 1, Name = "Elistec", Code = "ELISTEC" };
        _context.Companies.Add(company);
        _context.SaveChanges();
    }

    [Fact]
    public async Task GetItemCategories_WhenEmpty_ShouldSeedAndReturnDefaultPresets()
    {
        // Arrange
        var controller = new MasterDataController(_context);

        // Act
        var actionResult = await controller.GetItemCategories();

        // Assert
        var okResult = actionResult as OkObjectResult;
        okResult.Should().NotBeNull();
        okResult!.StatusCode.Should().Be(200);

        var categories = await _context.MasterItemCategories.ToListAsync();
        categories.Should().NotBeEmpty();
        categories.Should().Contain(c => c.Name == "Jasa Pengembangan");
        categories.Should().Contain(c => c.Name == "Desain & Kreatif");
        categories.Should().Contain(c => c.Name == "Quality Assurance");
    }

    [Fact]
    public async Task CreateItemCategory_ShouldAddNewCategorySuccessfully()
    {
        // Arrange
        var controller = new MasterDataController(_context);
        var request = new CreateMasterItemCategoryRequest(
            Name: "Keamanan Siber & Pentest",
            Code: "SEC",
            Description: "Audit penetrasi dan pengujian vulnerability",
            Color: "#EF4444",
            Icon: "shield",
            OrderIndex: 10,
            IsActive: true,
            CompanyId: 1
        );

        // Act
        var result = await controller.CreateItemCategory(request) as OkObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var created = await _context.MasterItemCategories.FirstOrDefaultAsync(c => c.Name == "Keamanan Siber & Pentest");
        created.Should().NotBeNull();
        created!.Code.Should().Be("SEC");
        created.Color.Should().Be("#EF4444");
        created.CompanyId.Should().Be(1);
    }

    [Fact]
    public async Task CreateItemCategory_WhenDuplicateName_ShouldReturnBadRequest()
    {
        // Arrange
        var controller = new MasterDataController(_context);
        _context.MasterItemCategories.Add(new MasterItemCategory
        {
            Name = "Konsultasi IT",
            Code = "CONSULT",
            Color = "#06B6D4"
        });
        await _context.SaveChangesAsync();

        var request = new CreateMasterItemCategoryRequest(
            Name: "konsultasi it", // Case-insensitive duplicate
            Code: "CONSULT2"
        );

        // Act
        var result = await controller.CreateItemCategory(request) as BadRequestObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(400);
    }

    [Fact]
    public async Task UpdateItemCategory_ShouldModifyFieldsAndSyncExistingInvoiceItems()
    {
        // Arrange
        var controller = new MasterDataController(_context);
        var category = new MasterItemCategory
        {
            Id = 50,
            Name = "Desain Grafis Lama",
            Code = "DES",
            Color = "#EC4899",
            IsActive = true
        };
        _context.MasterItemCategories.Add(category);

        // Add invoice item using the old category name
        _context.MasterInvoiceItems.Add(new MasterInvoiceItem
        {
            Id = 101,
            CompanyId = 1,
            Code = "SVC-01",
            Name = "Pembuatan Banner",
            Category = "Desain Grafis Lama",
            UnitPrice = 500000
        });
        await _context.SaveChangesAsync();

        var updateRequest = new UpdateMasterItemCategoryRequest(
            Name: "Desain Grafis & Motion",
            Code: "DSGN",
            Description: "Desain visual dan animasi",
            Color: "#F43F5E",
            Icon: "palette",
            OrderIndex: 2,
            IsActive: true,
            CompanyId: null
        );

        // Act
        var result = await controller.UpdateItemCategory(50, updateRequest) as OkObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var updated = await _context.MasterItemCategories.FindAsync(50);
        updated!.Name.Should().Be("Desain Grafis & Motion");
        updated.Code.Should().Be("DSGN");

        // Existing invoice item category name should be synchronized
        var syncedItem = await _context.MasterInvoiceItems.FindAsync(101);
        syncedItem!.Category.Should().Be("Desain Grafis & Motion");
    }

    [Fact]
    public async Task DeleteItemCategory_WhenUsedByInvoiceItems_ShouldBlockDeletion()
    {
        // Arrange
        var controller = new MasterDataController(_context);
        var category = new MasterItemCategory
        {
            Id = 60,
            Name = "Pemeliharaan Server",
            Code = "SRV"
        };
        _context.MasterItemCategories.Add(category);

        _context.MasterInvoiceItems.Add(new MasterInvoiceItem
        {
            Id = 102,
            CompanyId = 1,
            Code = "SRV-01",
            Name = "Maintenance Bulanan",
            Category = "Pemeliharaan Server",
            UnitPrice = 2500000
        });
        await _context.SaveChangesAsync();

        // Act
        var result = await controller.DeleteItemCategory(60) as BadRequestObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(400);

        var stillExists = await _context.MasterItemCategories.FindAsync(60);
        stillExists.Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteItemCategory_WhenNotUsed_ShouldDeleteSuccessfully()
    {
        // Arrange
        var controller = new MasterDataController(_context);
        var category = new MasterItemCategory
        {
            Id = 70,
            Name = "Kategori Eksperimental",
            Code = "EXP"
        };
        _context.MasterItemCategories.Add(category);
        await _context.SaveChangesAsync();

        // Act
        var result = await controller.DeleteItemCategory(70) as OkObjectResult;

        // Assert
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var exists = await _context.MasterItemCategories.FindAsync(70);
        exists.Should().BeNull();
    }
}
