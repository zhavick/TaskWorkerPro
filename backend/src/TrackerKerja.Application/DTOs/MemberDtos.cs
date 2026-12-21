namespace TrackerKerja.Application.DTOs;

public record UserCareerDto(
    int Id,
    string CompanyName,
    int StartYear,
    int StartMonth,
    int? EndYear,
    int? EndMonth,
    bool IsCurrent,
    string JobTitle,
    string Position,
    string? Description = null
);

public record UserCareerItemRequest(
    string CompanyName,
    int StartYear,
    int StartMonth,
    int? EndYear,
    int? EndMonth,
    bool IsCurrent,
    string JobTitle,
    string? Position = "",
    string? Description = null
);

public record UserSkillDto(
    int Id,
    string Name,
    int Percentage
);

public record UserSkillItemRequest(
    string Name,
    int Percentage
);

public record UpdateProfileDetailsRequest(
    List<UserCareerItemRequest>? Careers = null,
    List<UserSkillItemRequest>? Skills = null
);

public record UserProfileDto(
    string Id,
    string FullName,
    string Email,
    string JobTitle,
    string AvatarColor,
    string? ProfilePictureUrl,
    string? CoverPictureUrl,
    int? CompanyId,
    string? CompanyName,
    string? CompanyCode,
    bool IsApproved,
    IList<string> Roles,
    string? PhoneNumber = null,
    DateTimeOffset? CreatedAt = null,
    bool EnableDms = true,
    bool EnableTicketing = true,
    bool EnableInvoicing = true,
    bool EnableGamification = true,
    int ConsecutiveTaskDays = 0,
    string? Gender = null,
    string? Religion = null,
    string? Hobby = null,
    List<UserCareerDto>? Careers = null,
    List<UserSkillDto>? Skills = null,
    DateTimeOffset? LastLoginAt = null,
    bool EnableWorkload = true,
    bool EnableSignOff = true
);

public record MemberListItemDto(
    string Id,
    string FullName,
    string Email,
    string JobTitle,
    string AvatarColor,
    string? ProfilePictureUrl,
    int? CompanyId,
    string? CompanyName,
    string? CompanyCode,
    bool IsApproved,
    DateTimeOffset? ApprovedAt,
    DateTimeOffset CreatedAt,
    IList<string> Roles,
    bool IsLockedOut = false,
    int TotalTasks = 0,
    int CompletedTasks = 0,
    double TotalHours = 0.0,
    string? PhoneNumber = null,
    List<string>? Projects = null,
    string? CoverPictureUrl = null,
    bool CanPurgeData = false,
    bool IsActive = true,
    DateTimeOffset? ResignedAt = null,
    string? ResignationReason = null,
    string? RejectionReason = null,
    string? RelationshipType = null
);

public record CreateMemberRequest(
    string FullName,
    string Email,
    string Password,
    string JobTitle,
    int CompanyId,
    string? PhoneNumber = null,
    string? Role = "Staff",
    string? AvatarColor = "#6366F1",
    List<int>? AssignedProjectIds = null,
    List<int>? AssignedTaskIds = null
);

public record DeactivateMemberRequest(
    string? Reason = null
);

public record AssignMemberProjectsTasksRequest(
    List<int>? ProjectIds = null,
    List<int>? TaskIds = null
);

public record UpdateMemberRequest(
    string FullName,
    string JobTitle,
    string? PhoneNumber = null,
    string? AvatarColor = null,
    int? CompanyId = null,
    string? Email = null,
    string? Role = null,
    bool? CanPurgeData = null,
    string? Gender = null,
    string? Religion = null,
    string? Hobby = null
);

public record BulkChangeCompanyRequest(
    List<string> UserIds,
    int TargetCompanyId
);

public record CompanyMemberGroupDto(
    int? CompanyId,
    string CompanyName,
    string CompanyCode,
    int TotalMembers,
    int TotalTasks,
    int CompletedTasks,
    double TotalHours,
    List<MemberListItemDto> Members
);

public record AdminResetPasswordRequest(
    string NewPassword
);

public record DeleteMemberConfirmationRequest(
    string? TargetFullName,
    string? AdminPassword
);

public record ApproveMemberRequest(
    string? AdminNotes
);

public record RejectMemberRequest(
    string RejectionReason
);

public record UpdateProfileRequest(
    string FullName,
    string JobTitle,
    string AvatarColor,
    string? PhoneNumber = null,
    string? ProfilePictureUrl = null,
    string? CoverPictureUrl = null,
    string? Gender = null,
    string? Religion = null,
    string? Hobby = null
);

public record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword
);

public record AdminGroupEmailRequest(
    string Email
);

public record AdminGroupMemberDto(
    string UserId,
    string FullName,
    string Email,
    string JobTitle,
    string AvatarColor,
    DateTimeOffset AddedAt
);
