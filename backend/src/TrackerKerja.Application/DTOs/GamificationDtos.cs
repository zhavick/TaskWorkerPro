using TrackerKerja.Domain.Enums;

namespace TrackerKerja.Application.DTOs;

public record GamificationSummaryDto(
    int TotalCurrentPoints,
    int MonthlyCheckInPoints,
    int BadgePoints,
    int CurrentStreakDays,
    bool HasCheckedInToday,
    int DaysCheckedInThisMonth,
    bool Reached15DaysMilestone,
    bool Reached30DaysMilestone,
    int TotalBadgesUnlocked,
    bool HasCreatedTask = true,
    int ConsecutiveTaskDays = 0,
    int RequiredConsecutiveTaskDays = 2,
    bool RequireMonthlyLoginForBadgeUnlock = true,
    int MonthlyBadgeUnlockDaysThreshold = 22,
    bool IsMonthlyBadgeUnlocked = false,
    int LockedBadgePoints = 0
);

public record LeaderboardItemDto(
    string UserId,
    string UserName,
    string? UserAvatar,
    int Points,
    int StreakDays,
    int Rank
);

public record BadgeItemDto(
    int Id,
    string Code,
    string Name,
    string? Description,
    string? Category,
    string Icon,
    string Color,
    int Points,
    BadgeRarity Rarity,
    bool IsUnlocked,
    DateTimeOffset? UnlockedAt
);

public record RewardItemDto(
    int Id,
    string Name,
    string? Description,
    int PointCost,
    decimal RupiahEquivalent,
    int Stock,
    string Category,
    string Icon,
    string Color,
    bool IsActive
);

public record ClaimRewardRequest(
    int RewardItemId,
    string? UserNotes
);

public record ProcessRewardClaimRequest(
    bool IsApproved,
    string? AdminNotes
);

public record RewardClaimDto(
    int Id,
    string UserId,
    string UserName,
    int RewardItemId,
    string RewardItemName,
    int PointsSpent,
    decimal RupiahEquivalent,
    ClaimStatus Status,
    string? UserNotes,
    string? AdminNotes,
    DateTimeOffset ClaimedAt,
    DateTimeOffset? ProcessedAt,
    string? ProcessedByUserName
);

public record CreateOrUpdateRewardItemRequest(
    string Name,
    string? Description,
    int PointCost,
    int Stock,
    string Category,
    string Icon,
    string Color,
    bool IsActive,
    bool IsMonthlyMilestoneReward = false,
    int OrderIndex = 0
);

public record AwardBadgeRequest(
    string UserId,
    int BadgeId
);

public record UserBadgeItemDto(
    int Id,
    string UserId,
    string UserName,
    int BadgeId,
    string BadgeName,
    string BadgeCode,
    string BadgeIcon,
    string BadgeColor,
    int Points,
    BadgeRarity Rarity,
    DateTimeOffset UnlockedAt,
    string? AwardedBy
);

public record MasterBadgeDto(
    int Id,
    string Code,
    string Name,
    string? Description,
    string? Category,
    string Icon,
    string Color,
    int Points,
    BadgeRarity Rarity,
    int TriggerType,
    int TriggerThreshold,
    bool IsActive,
    int OrderIndex,
    DateTimeOffset CreatedAt
);

public record CreateOrUpdateMasterBadgeRequest(
    string Code,
    string Name,
    string? Description,
    string? Category,
    string Icon,
    string Color,
    int Points,
    BadgeRarity Rarity,
    int TriggerType = 0,
    int TriggerThreshold = 1,
    bool IsActive = true,
    int OrderIndex = 0
);

public record ResetGamificationPointsRequest(
    string? UserId = null,
    bool ResetCheckIns = true,
    bool ResetBadges = true,
    bool ResetClaims = true
);

public record GamificationConfigDto(
    decimal PointRupiahValue,
    int PointReferenceBase,
    decimal PointReferenceRupiah,
    decimal MonthlyClaimBudget,
    int MinClaimPoints,
    int MaxClaimPointsPerTx,
    int DailyCheckInPoints,
    int MonthlyMilestonePoints,
    bool EnableRewardClaims,
    int TotalClaimsCount,
    int TotalPointsClaimed,
    decimal TotalApprovedAmount,
    decimal TotalPendingAmount,
    decimal TotalSpentMonth,
    decimal RemainingMonthlyBudget,
    double BudgetUtilizationPercent,
    bool RequireMonthlyLoginForBadgeUnlock = true,
    int MonthlyBadgeUnlockDaysThreshold = 22,
    bool BadgeDirectPointsEnabled = false
);

public record UpdateGamificationConfigRequest(
    int? PointReferenceBase = null,
    decimal? PointReferenceRupiah = null,
    decimal? PointRupiahValue = null,
    decimal? MonthlyClaimBudget = null,
    int? MinClaimPoints = null,
    int? MaxClaimPointsPerTx = null,
    int? DailyCheckInPoints = null,
    int? MonthlyMilestonePoints = null,
    bool? EnableRewardClaims = null,
    bool? RequireMonthlyLoginForBadgeUnlock = null,
    int? MonthlyBadgeUnlockDaysThreshold = null,
    bool? BadgeDirectPointsEnabled = null
);



