using System.Text.Json;
using Microsoft.AspNetCore.Http;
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

public class ProfileControllerTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly FakeTenantService _tenantService;
    private readonly ProfileController _controller;

    public ProfileControllerTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _tenantService = new FakeTenantService(1, "TEST", "test-user-id", false);
        _context = new AppDbContext(options, _tenantService);
        _controller = new ProfileController(_context, _tenantService);

        // Seed initial company and user
        var company = new Company
        {
            Id = 1,
            Name = "PT Wahana Digital",
            Code = "WAHANA",
            CreatedAt = DateTimeOffset.UtcNow
        };
        _context.Companies.Add(company);

        var user = new AppUser
        {
            Id = "test-user-id",
            FullName = "Ahmad Developer",
            Email = "ahmad@wahana.com",
            JobTitle = "Senior Frontend Engineer",
            AvatarColor = "#6366F1",
            PhoneNumber = "+6281234567890",
            CompanyId = 1,
            IsApproved = true,
            PasswordHash = PasswordHasher.HashPassword("OldSecretPass123!"),
            ProfilePictureUrl = "/images/avatars/avatar1.png",
            CoverPictureUrl = "/images/covers/cover1.jpg",
            CreatedAt = DateTimeOffset.UtcNow.AddMonths(-3)
        };
        _context.Users.Add(user);
        _context.SaveChanges();
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    private static JsonElement ToJsonElement(object? value)
    {
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var json = JsonSerializer.Serialize(value, options);
        return JsonDocument.Parse(json).RootElement;
    }

    [Fact]
    public async Task GetProfile_ReturnsCurrentLoggedInUserProfileWithPhoneAndDates()
    {
        // Act
        var result = await _controller.GetProfile();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var json = ToJsonElement(okResult.Value);
        Assert.True(json.GetProperty("success").GetBoolean());

        var data = json.GetProperty("data");
        Assert.Equal("test-user-id", data.GetProperty("id").GetString());
        Assert.Equal("Ahmad Developer", data.GetProperty("fullName").GetString());
        Assert.Equal("ahmad@wahana.com", data.GetProperty("email").GetString());
        Assert.Equal("Senior Frontend Engineer", data.GetProperty("jobTitle").GetString());
        Assert.Equal("#6366F1", data.GetProperty("avatarColor").GetString());
        Assert.Equal("+6281234567890", data.GetProperty("phoneNumber").GetString());
        Assert.Equal("PT Wahana Digital", data.GetProperty("companyName").GetString());
        Assert.Equal("WAHANA", data.GetProperty("companyCode").GetString());
    }

    [Fact]
    public async Task UpdateProfile_UpdatesAllFieldsCorrectly()
    {
        // Arrange
        var request = new UpdateProfileRequest(
            FullName: "Ahmad Maulana",
            JobTitle: "Lead Fullstack Architect",
            AvatarColor: "#10B981",
            PhoneNumber: "+628999888777",
            ProfilePictureUrl: "/images/avatars/new-avatar.png",
            CoverPictureUrl: "/images/covers/nebula.jpg"
        );

        // Act
        var result = await _controller.UpdateProfile(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var json = ToJsonElement(okResult.Value);
        Assert.True(json.GetProperty("success").GetBoolean());

        var updatedUser = await _context.Users.FindAsync("test-user-id");
        Assert.NotNull(updatedUser);
        Assert.Equal("Ahmad Maulana", updatedUser.FullName);
        Assert.Equal("Lead Fullstack Architect", updatedUser.JobTitle);
        Assert.Equal("#10B981", updatedUser.AvatarColor);
        Assert.Equal("+628999888777", updatedUser.PhoneNumber);
        Assert.Equal("/images/avatars/new-avatar.png", updatedUser.ProfilePictureUrl);
        Assert.Equal("/images/covers/nebula.jpg", updatedUser.CoverPictureUrl);
    }

    [Fact]
    public async Task UpdateProfile_WhenPicturesAreNull_PreservesExistingPictures()
    {
        // Arrange
        var request = new UpdateProfileRequest(
            FullName: "Ahmad Maulana Updated",
            JobTitle: "Lead Fullstack Architect",
            AvatarColor: "#10B981",
            PhoneNumber: "+628999888777",
            ProfilePictureUrl: null, // should NOT wipe existing picture
            CoverPictureUrl: null    // should NOT wipe existing cover
        );

        // Act
        var result = await _controller.UpdateProfile(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var updatedUser = await _context.Users.FindAsync("test-user-id");
        Assert.NotNull(updatedUser);
        Assert.Equal("Ahmad Maulana Updated", updatedUser.FullName);
        Assert.Equal("/images/avatars/avatar1.png", updatedUser.ProfilePictureUrl);
        Assert.Equal("/images/covers/cover1.jpg", updatedUser.CoverPictureUrl);
    }

    [Fact]
    public async Task UploadAvatar_SavesIntoUserSpecificDirectory_AndUpdatesProfilePictureUrl()
    {
        // Arrange
        var bytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        using var stream = new MemoryStream(bytes);
        var formFile = new FormFile(stream, 0, bytes.Length, "file", "photo.png")
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/png"
        };

        // Act
        var result = await _controller.UploadAvatar(formFile);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var json = ToJsonElement(okResult.Value);
        Assert.True(json.GetProperty("success").GetBoolean());

        var url = json.GetProperty("url").GetString();
        Assert.NotNull(url);
        Assert.Contains("/uploads/users/", url);
        Assert.Contains("/avatar/", url);

        var updatedUser = await _context.Users.FindAsync("test-user-id");
        Assert.NotNull(updatedUser);
        Assert.Equal(url, updatedUser.ProfilePictureUrl);
    }

    [Fact]
    public async Task UploadCover_SavesIntoUserSpecificDirectory_AndUpdatesCoverPictureUrl()
    {
        // Arrange
        var bytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        using var stream = new MemoryStream(bytes);
        var formFile = new FormFile(stream, 0, bytes.Length, "file", "banner.webp")
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/webp"
        };

        // Act
        var result = await _controller.UploadCover(formFile);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var json = ToJsonElement(okResult.Value);
        Assert.True(json.GetProperty("success").GetBoolean());

        var url = json.GetProperty("url").GetString();
        Assert.NotNull(url);
        Assert.Contains("/uploads/users/", url);
        Assert.Contains("/cover/", url);

        var updatedUser = await _context.Users.FindAsync("test-user-id");
        Assert.NotNull(updatedUser);
        Assert.Equal(url, updatedUser.CoverPictureUrl);
    }

    [Fact]
    public async Task ChangePassword_ValidCurrentPassword_ChangesPasswordSuccessfully()
    {
        // Arrange
        var request = new ChangePasswordRequest(
            CurrentPassword: "OldSecretPass123!",
            NewPassword: "BrandNewSecurePass456!"
        );

        // Act
        var result = await _controller.ChangePassword(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var json = ToJsonElement(okResult.Value);
        Assert.True(json.GetProperty("success").GetBoolean());

        var user = await _context.Users.FindAsync("test-user-id");
        Assert.NotNull(user);
        Assert.True(PasswordHasher.VerifyPassword("BrandNewSecurePass456!", user.PasswordHash!));
        Assert.False(PasswordHasher.VerifyPassword("OldSecretPass123!", user.PasswordHash!));
    }

    [Fact]
    public async Task ChangePassword_InvalidCurrentPassword_ReturnsBadRequest()
    {
        // Arrange
        var request = new ChangePasswordRequest(
            CurrentPassword: "WrongCurrentPassword!",
            NewPassword: "BrandNewSecurePass456!"
        );

        // Act
        var result = await _controller.ChangePassword(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        var json = ToJsonElement(badRequestResult.Value);
        Assert.False(json.GetProperty("success").GetBoolean());
    }

    [Fact]
    public async Task UpdateProfile_UpdatesPersonalDataGenderReligionHobbyCorrectly()
    {
        // Arrange
        var request = new UpdateProfileRequest(
            FullName: "Ahmad Developer",
            JobTitle: "Senior Frontend Engineer",
            AvatarColor: "#6366F1",
            PhoneNumber: "+6281234567890",
            Gender: "Laki-laki",
            Religion: "Islam",
            Hobby: "Membaca, Coding, Bersepeda"
        );

        // Act
        var updateResult = await _controller.UpdateProfile(request);
        Assert.IsType<OkObjectResult>(updateResult);

        var getResult = await _controller.GetProfile();
        var okResult = Assert.IsType<OkObjectResult>(getResult);
        var data = ToJsonElement(okResult.Value).GetProperty("data");

        // Assert
        Assert.Equal("Laki-laki", data.GetProperty("gender").GetString());
        Assert.Equal("Islam", data.GetProperty("religion").GetString());
        Assert.Equal("Membaca, Coding, Bersepeda", data.GetProperty("hobby").GetString());
    }

    [Fact]
    public async Task UpdateProfile_WithInvalidGender_ReturnsBadRequest()
    {
        var request = new UpdateProfileRequest(
            FullName: "Ahmad Developer",
            JobTitle: "Senior Frontend Engineer",
            AvatarColor: "#6366F1",
            Gender: "Tidak Diketahui"
        );

        var result = await _controller.UpdateProfile(request);
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var json = ToJsonElement(badRequest.Value);
        Assert.False(json.GetProperty("success").GetBoolean());
    }

    [Fact]
    public async Task UpdateProfileDetails_SavesSortedCareerTimelineAndSkills()
    {
        var request = new UpdateProfileDetailsRequest(
            Careers: new List<UserCareerItemRequest>
            {
                new("PT Masa Lalu", 2019, 3, 2021, 12, false, "Junior Dev", "Full-time", "Backend"),
                new("PT Sekarang", 2022, 1, null, null, true, "Lead Engineer", "Tech Lead", "Architecture")
            },
            Skills: new List<UserSkillItemRequest>
            {
                new("TypeScript", 90),
                new(".NET Core", 85)
            }
        );

        var result = await _controller.UpdateProfileDetails(request);
        var okResult = Assert.IsType<OkObjectResult>(result);
        var json = ToJsonElement(okResult.Value);
        Assert.True(json.GetProperty("success").GetBoolean());

        var getResult = await _controller.GetProfile();
        var profileData = ToJsonElement(Assert.IsType<OkObjectResult>(getResult).Value).GetProperty("data");
        var careers = profileData.GetProperty("careers");
        var skills = profileData.GetProperty("skills");

        Assert.Equal(2, careers.GetArrayLength());
        Assert.Equal("PT Sekarang", careers[0].GetProperty("companyName").GetString());
        Assert.True(careers[0].GetProperty("isCurrent").GetBoolean());
        Assert.Equal("PT Masa Lalu", careers[1].GetProperty("companyName").GetString());

        Assert.Equal(2, skills.GetArrayLength());
        Assert.Equal("TypeScript", skills[0].GetProperty("name").GetString());
        Assert.Equal(90, skills[0].GetProperty("percentage").GetInt32());
    }

    [Fact]
    public async Task UpdateProfileDetails_WhenMoreThanTenSkills_ReturnsBadRequest()
    {
        var skills = Enumerable.Range(1, 11)
            .Select(i => new UserSkillItemRequest($"Skill {i}", 75))
            .ToList();

        var request = new UpdateProfileDetailsRequest(
            Careers: new List<UserCareerItemRequest>(),
            Skills: skills
        );

        var result = await _controller.UpdateProfileDetails(request);
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var json = ToJsonElement(badRequest.Value);
        Assert.False(json.GetProperty("success").GetBoolean());
    }

    [Fact]
    public async Task UpdateProfileDetails_WhenCareerEndBeforeStart_ReturnsBadRequest()
    {
        var request = new UpdateProfileDetailsRequest(
            Careers: new List<UserCareerItemRequest>
            {
                new("PT Salah Tanggal", 2023, 6, 2022, 5, false, "Staff", "Full-time")
            },
            Skills: new List<UserSkillItemRequest>()
        );

        var result = await _controller.UpdateProfileDetails(request);
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var json = ToJsonElement(badRequest.Value);
        Assert.False(json.GetProperty("success").GetBoolean());
    }

    [Fact]
    public async Task GetPublicProfileById_ReturnsTaskSummaryChartsProjectsLastLoginAndCoversForPeer()
    {
        var peerUser = new AppUser
        {
            Id = "peer-user-id",
            FullName = "Rina Product",
            Email = "rina@wahana.com",
            JobTitle = "Product Lead",
            AvatarColor = "#10B981",
            CompanyId = 1,
            IsApproved = true,
            ProfilePictureUrl = "/uploads/users/rina/avatar.png",
            CoverPictureUrl = "/uploads/users/rina/cover.jpg",
            LastLoginAt = new DateTimeOffset(2026, 11, 28, 15, 30, 0, TimeSpan.Zero),
            CreatedAt = DateTimeOffset.UtcNow.AddMonths(-6)
        };
        _context.Users.Add(peerUser);

        var project = new Project
        {
            Id = 901,
            Name = "Website Redesign",
            Color = "#6366F1",
            CompanyId = 1,
            Status = Domain.Enums.ProjectStatus.Active
        };
        _context.Projects.Add(project);

        _context.Tasks.AddRange(
            new WorkTask
            {
                Id = 9101,
                Title = "Wireframe Homepage",
                CompanyId = 1,
                ProjectId = 901,
                AssignedToUserId = "peer-user-id",
                Status = Domain.Enums.TaskStatus.Done,
                Priority = Domain.Enums.TaskPriority.High,
                Progress = 100
            },
            new WorkTask
            {
                Id = 9102,
                Title = "Design System Tokens",
                CompanyId = 1,
                ProjectId = 901,
                AssignedToUserId = "peer-user-id",
                Status = Domain.Enums.TaskStatus.InProgress,
                Priority = Domain.Enums.TaskPriority.Medium,
                Progress = 60
            }
        );
        await _context.SaveChangesAsync();

        var result = await _controller.GetPublicProfileById("peer-user-id");
        var okResult = Assert.IsType<OkObjectResult>(result);
        var json = ToJsonElement(okResult.Value);
        Assert.True(json.GetProperty("success").GetBoolean());

        var data = json.GetProperty("data");
        Assert.Equal("Rina Product", data.GetProperty("fullName").GetString());
        Assert.Equal("/uploads/users/rina/avatar.png", data.GetProperty("profilePictureUrl").GetString());
        Assert.Equal("/uploads/users/rina/cover.jpg", data.GetProperty("coverPictureUrl").GetString());
        Assert.NotEqual(JsonValueKind.Null, data.GetProperty("lastLoginAt").ValueKind);

        var kpi = data.GetProperty("kpi");
        Assert.Equal(2, kpi.GetProperty("totalTasks").GetInt32());
        Assert.Equal(1, kpi.GetProperty("completedTasks").GetInt32());
        Assert.Equal(1, kpi.GetProperty("inProgressTasks").GetInt32());
        Assert.Equal(50, kpi.GetProperty("completionRate").GetInt32());

        var projects = data.GetProperty("projects");
        Assert.Equal(1, projects.GetArrayLength());
        Assert.Equal("Website Redesign", projects[0].GetProperty("name").GetString());

        var charts = data.GetProperty("charts");
        Assert.Equal(2, charts.GetProperty("statusDistribution").GetArrayLength());
        Assert.Equal(1, charts.GetProperty("projectDistribution").GetArrayLength());
    }

    private class FakeTenantService : ICurrentTenantService
    {
        public FakeTenantService(int? companyId, string? companyCode, string? userId, bool isAdmin)
        {
            CompanyId = companyId;
            CompanyCode = companyCode;
            UserId = userId;
            IsAdmin = isAdmin;
        }

        public int? CompanyId { get; }
        public string? CompanyCode { get; }
        public string? UserId { get; }
        public bool IsAdmin { get; }
    }
}
