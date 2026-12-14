using TrackerKerja.Domain.Enums;

namespace TrackerKerja.Application.DTOs;

public record SharedCompanyInfoDto(
    int CompanyId,
    string CompanyName,
    string CompanyCode
);

public record ShareTargetUserDto(
    string Id,
    string FullName,
    string Email,
    string JobTitle,
    bool IsApproved,
    bool IsActive,
    bool CanLogin
);

public record ShareTargetCompanyDto(
    int Id,
    string Name,
    string Code,
    string? ContactEmail,
    string RelationshipRole,
    List<ShareTargetUserDto> Users
);

public record ProjectShareRequest(
    List<int> SharedCompanyIds,
    int? ClientCompanyId = null,
    bool IsSharedWithClient = true,
    List<string>? TargetUserIds = null
);

public record ProjectListDto(
    int Id,
    string Name,
    string? Description,
    string Color,
    ProjectStatus Status,
    string? ClientName,
    string? ProjectManagerId,
    string? ProjectManagerName,
    decimal Budget,
    decimal ActualCost,
    double BurnRatePercent,
    string BurnRateStatus, // "Safe", "Warning", "Overbudget"
    int TotalTasks,
    int CompletedTasks,
    int ProgressPercent,
    DateTimeOffset? Deadline,
    DateTimeOffset CreatedAt,
    int? CompanyId = null,
    string? CompanyName = null,
    string? CompanyCode = null,
    int? ClientCompanyId = null,
    string? ClientCompanyName = null,
    bool IsSharedWithClient = false,
    List<int>? SharedCompanyIds = null,
    List<SharedCompanyInfoDto>? SharedCompanies = null,
    bool IsSharedToCurrentUser = false
);

public record CreateProjectRequest(
    string Name,
    string? Description,
    string Color,
    ProjectStatus Status,
    string? ClientName,
    string? ProjectManagerId,
    decimal Budget,
    decimal ActualCost,
    DateTimeOffset? Deadline,
    int? CompanyId = null,
    int? ClientCompanyId = null,
    bool IsSharedWithClient = false,
    List<int>? SharedCompanyIds = null
);

public record UpdateProjectRequest(
    string Name,
    string? Description,
    string Color,
    ProjectStatus Status,
    string? ClientName,
    string? ProjectManagerId,
    decimal Budget,
    decimal ActualCost,
    DateTimeOffset? Deadline,
    int? CompanyId = null,
    int? ClientCompanyId = null,
    bool IsSharedWithClient = false,
    List<int>? SharedCompanyIds = null
);

public record BulkAssignTasksRequest(
    List<int> TaskIds
);

public record ProjectTaskItemDto(
    int Id,
    string TaskCode,
    string Title,
    string? Description,
    Domain.Enums.TaskStatus Status,
    TaskPriority Priority,
    int Progress,
    string? Milestone,
    string? CategoryName,
    string? AssignedToUserId,
    string? AssignedToUserName,
    string? AssignedToUserAvatarColor,
    DateTimeOffset? DueDate,
    long TotalDurationSeconds,
    string? AssignedToUserCompanyName = null
);

public record ProjectDetailDto(
    int Id,
    string Name,
    string? Description,
    string Color,
    ProjectStatus Status,
    string? ClientName,
    string? ProjectManagerId,
    string? ProjectManagerName,
    string? ProjectManagerEmail,
    string? ProjectManagerAvatarColor,
    decimal Budget,
    decimal ActualCost,
    double BurnRatePercent,
    string BurnRateStatus, // "Safe", "Warning", "Overbudget"
    int TotalTasks,
    int CompletedTasks,
    int ProgressPercent,
    long TotalWorkDurationSeconds,
    DateTimeOffset? Deadline,
    DateTimeOffset CreatedAt,
    List<ProjectTaskItemDto> Tasks,
    int? CompanyId = null,
    string? CompanyName = null,
    string? CompanyCode = null,
    int? ClientCompanyId = null,
    string? ClientCompanyName = null,
    bool IsSharedWithClient = false,
    List<int>? SharedCompanyIds = null,
    List<SharedCompanyInfoDto>? SharedCompanies = null,
    bool IsSharedToCurrentUser = false
);
