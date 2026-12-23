using TrackerKerja.Domain.Entities;
using TrackerKerja.Domain.Enums;

namespace TrackerKerja.Application.DTOs;

public record SyncPingResponse
{
    public string InstanceName { get; init; } = "TrackerKerja-Node";
    public string Version { get; init; } = "1.0.0";
    public DateTimeOffset ServerTime { get; init; } = DateTimeOffset.UtcNow;
    public int TotalCompanies { get; init; }
    public int TotalUsers { get; init; }
    public int TotalProjects { get; init; }
    public int TotalTasks { get; init; }
    public int TotalNotes { get; init; }
    public int TotalAttachments { get; init; }
    public int TotalSessions { get; init; }
    public int TotalAttendances { get; init; }
    public int TotalBadges { get; init; }
    public int TotalInvoices { get; init; }
    public int TotalInvoiceItems { get; init; }
    public int TotalInvoicePayments { get; init; }
    public int TotalMasterInvoiceItems { get; init; }
    public int TotalDocuments { get; init; }
    public int TotalMessages { get; init; }
    public int TotalTaskDependencies { get; init; }
    public int TotalDeliverableSignOffs { get; init; }
    public long TotalUploadsSizeBytes { get; init; }
    public bool Ready { get; init; } = true;
    public long ResponseLatencyMs { get; init; }
}

public record SyncPushRequest
{
    public string HostUrl { get; init; } = string.Empty;
    public string ApiKey { get; init; } = string.Empty;
    public bool IncludeFiles { get; init; } = true;
    public bool AllowUntrustedSsl { get; init; } = false;
    public bool ResumeFromCheckpoint { get; init; } = true;
    public bool ResetCheckpoint { get; init; } = false;
}

public record SyncCheckpointSummaryDto(
    string Direction,
    string Target,
    string Status,
    int TotalPlannedBatches,
    int CompletedBatches,
    int CompletedDataBatches,
    int CompletedFileBatches,
    int RemainingBatches,
    int CompletedRecordsCount,
    int CompletedFilesCount,
    string? LastErrorMessage,
    DateTimeOffset StartedAt,
    DateTimeOffset UpdatedAt
);

public record SyncPullRequest
{
    public string HostUrl { get; init; } = string.Empty;
    public string ApiKey { get; init; } = string.Empty;
    public bool IncludeFiles { get; init; } = true;
    public bool AllowUntrustedSsl { get; init; } = false;
    public bool CleanBeforeSync { get; init; } = false;
}

public record SyncManifest
{
    public string SourceInstance { get; init; } = "TrackerKerja-Node";
    public string Version { get; init; } = "1.0.0";
    public DateTimeOffset ExportedAt { get; init; } = DateTimeOffset.UtcNow;
    public bool IncludesFiles { get; init; }
    public int EntityCount { get; init; }
    public long UploadsSizeBytes { get; init; }
    public List<string> IncludedTables { get; init; } = new();
}

public record CompanySyncDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? Address { get; init; }
    public string? ContactEmail { get; init; }
    public bool EnableDms { get; init; } = true;
    public bool EnableTicketing { get; init; } = true;
    public bool EnableInvoicing { get; init; } = true;
    public bool EnableWorkload { get; init; } = true;
    public bool EnableSignOff { get; init; } = true;
    public long MaxStorageSizeBytes { get; init; } = 1073741824;
    public long MaxUploadFileSizeBytes { get; init; } = 52428800;
    public DateTimeOffset CreatedAt { get; init; }
}

public record UserSyncDto
{
    public string Id { get; init; } = string.Empty;
    public string? UserName { get; init; }
    public string? NormalizedUserName { get; init; }
    public string? Email { get; init; }
    public string? NormalizedEmail { get; init; }
    public bool EmailConfirmed { get; init; }
    public string? PasswordHash { get; init; }
    public string? SecurityStamp { get; init; }
    public string? ConcurrencyStamp { get; init; }
    public string? PhoneNumber { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string JobTitle { get; init; } = "Member";
    public string AvatarColor { get; init; } = "#6366F1";
    public string? ProfilePictureUrl { get; init; }
    public string? CoverPictureUrl { get; init; }
    public int? CompanyId { get; init; }
    public bool IsApproved { get; init; }
    public DateTimeOffset? ApprovedAt { get; init; }
    public string? ApprovedByUserId { get; init; }
    public string? RejectionReason { get; init; }
    public bool IsActive { get; init; } = true;
    public DateTimeOffset? ResignedAt { get; init; }
    public string? ResignationReason { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

public record CategorySyncDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Color { get; init; } = "#6366F1";
    public string? Description { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

public record MasterPrioritySyncDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Color { get; init; } = "#6366F1";
    public string Icon { get; init; } = "flag";
    public int OrderIndex { get; init; }
    public string? Description { get; init; }
    public bool IsDefault { get; init; }
}

public record MasterStatusSyncDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Color { get; init; } = "#6366F1";
    public bool IsDoneState { get; init; }
    public int OrderIndex { get; init; }
    public string? Description { get; init; }
    public bool IsDefault { get; init; }
}

public record MasterMilestoneSyncDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Phase { get; init; } = string.Empty;
    public string Color { get; init; } = "#6366F1";
    public string Icon { get; init; } = "milestone";
    public int OrderIndex { get; init; }
    public string? Description { get; init; }
    public bool IsDefault { get; init; }
}

public record ProjectSyncDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string Color { get; init; } = "#6366F1";
    public ProjectStatus Status { get; init; } = ProjectStatus.Active;
    public int? CompanyId { get; init; }
    public string? ClientName { get; init; }
    public string? ProjectManagerId { get; init; }
    public decimal Budget { get; init; }
    public decimal ActualCost { get; init; }
    public bool UseBudget { get; init; }
    public string? Tags { get; init; }
    public DateTimeOffset? Deadline { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

public record TaskSyncDto
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public TaskPriority Priority { get; init; } = TaskPriority.Medium;
    public Domain.Enums.TaskStatus Status { get; init; } = Domain.Enums.TaskStatus.Todo;
    public int Progress { get; init; }
    public string? Milestone { get; init; }
    public string? Obstacle { get; init; }
    public string? Solution { get; init; }
    public string? Tags { get; init; }
    public int? ProjectId { get; init; }
    public int? CategoryId { get; init; }
    public string? AssignedToUserId { get; init; }
    public string? CreatedByUserId { get; init; }
    public int? ParentTaskId { get; init; }
    public int? CompanyId { get; init; }
    public DateTimeOffset? StartDate { get; init; }
    public DateTimeOffset? DueDate { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public record SessionSyncDto
{
    public int Id { get; init; }
    public int TaskId { get; init; }
    public string UserId { get; init; } = string.Empty;
    public DateTimeOffset StartTime { get; init; }
    public DateTimeOffset? EndTime { get; init; }
    public long Duration { get; init; }
    public string? Notes { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

public record AttendanceSyncDto
{
    public int Id { get; init; }
    public string UserId { get; init; } = string.Empty;
    public DateOnly Date { get; init; }
    public AttendanceType Type { get; init; } = AttendanceType.Present;
    public WorkLocation WorkLocation { get; init; } = WorkLocation.WFO;
    public int Status { get; init; } = 1;
    public string? ApprovedByUserId { get; init; }
    public DateTimeOffset? ClockIn { get; init; }
    public DateTimeOffset? ClockOut { get; init; }
    public double TotalHours { get; init; }
    public string? LeaveReason { get; init; }
    public string? Notes { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public record WorkNoteSyncDto
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string ContentHtml { get; init; } = string.Empty;
    public string Category { get; init; } = "General";
    public string Color { get; init; } = "#6366F1";
    public bool IsPinned { get; init; }
    public string? AuthorUserId { get; init; }
    public int? TaskId { get; init; }
    public int? CompanyId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public record NoteAttachmentSyncDto
{
    public int Id { get; init; }
    public int NoteId { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string FilePath { get; init; } = string.Empty;
    public long FileSize { get; init; }
    public string? ContentType { get; init; }
    public string? FileExtension { get; init; }
    public string? UploadedByUserId { get; init; }
    public DateTimeOffset UploadedAt { get; init; }
}

public record CompanyDocumentSyncDto
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string FileStoragePath { get; init; } = string.Empty;
    public long FileSize { get; init; }
    public string ContentType { get; init; } = "application/octet-stream";
    public string Category { get; init; } = "Umum";
    public int CompanyId { get; init; }
    public int? ProjectId { get; init; }
    public string? UploadedByUserId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public record MasterBadgeSyncDto
{
    public int Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? Category { get; init; }
    public string Icon { get; init; } = "award";
    public string Color { get; init; } = "#10B981";
    public int Points { get; init; } = 0;
    public BadgeRarity Rarity { get; init; } = BadgeRarity.Common;
    public int TriggerType { get; init; } = 0;
    public int TriggerThreshold { get; init; } = 1;
    public bool IsActive { get; init; } = true;
    public int OrderIndex { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

public record RewardItemSyncDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public int PointCost { get; init; }
    public int Stock { get; init; } = 10;
    public string Category { get; init; } = "Voucher";
    public string? ImageUrl { get; init; }
    public string Icon { get; init; } = "gift";
    public string Color { get; init; } = "indigo";
    public bool IsActive { get; init; } = true;
    public bool IsMonthlyMilestoneReward { get; init; }
    public int OrderIndex { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

public record EmailTemplateSyncDto
{
    public int Id { get; init; }
    public string EventCode { get; init; } = string.Empty;
    public string EventName { get; init; } = string.Empty;
    public string? Category { get; init; }
    public string Subject { get; init; } = string.Empty;
    public string BodyHtml { get; init; } = string.Empty;
    public string? AvailableVariables { get; set; }
    public bool IsActive { get; init; } = true;
    public string? UpdatedByUserId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public record SystemSettingSyncDto
{
    public string Key { get; init; } = string.Empty;
    public string Value { get; init; } = string.Empty;
    public string? Description { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public record UserBadgeSyncDto
{
    public int Id { get; init; }
    public string UserId { get; init; } = string.Empty;
    public int BadgeId { get; init; }
    public string? BadgeCode { get; init; }
    public DateTimeOffset UnlockedAt { get; init; }
    public bool IsFeatured { get; init; }
    public string? AwardedBy { get; init; }
}

public record DailyCheckInSyncDto
{
    public int Id { get; init; }
    public string UserId { get; init; } = string.Empty;
    public DateOnly CheckInDate { get; init; }
    public DateTimeOffset CheckInTime { get; init; }
    public int PointsEarned { get; init; }
    public int StreakDay { get; init; }
    public bool IsMonthlyMilestone { get; init; }
    public string? Notes { get; init; }
}

public record RewardClaimSyncDto
{
    public int Id { get; init; }
    public string UserId { get; init; } = string.Empty;
    public int RewardItemId { get; init; }
    public string? RewardItemName { get; init; }
    public int PointsSpent { get; init; }
    public decimal PointValueSnapshot { get; init; } = 100.00m;
    public decimal RupiahEquivalent { get; init; }
    public ClaimStatus Status { get; init; }
    public string? UserNotes { get; init; }
    public string? AdminNotes { get; init; }
    public DateTimeOffset ClaimedAt { get; init; }
    public DateTimeOffset? ProcessedAt { get; init; }
    public string? ProcessedByUserId { get; init; }
}

public record ClientSyncDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string? ContactPerson { get; init; }
    public string? Address { get; init; }
    public string? TaxId { get; init; }
    public string? Notes { get; init; }
    public bool IsActive { get; init; } = true;
    public int? CompanyId { get; init; }
    public int? SourceCompanyId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public record RoleSyncDto
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string NormalizedName { get; init; } = string.Empty;
    public string? ConcurrencyStamp { get; init; }
}

public record UserRoleSyncDto
{
    public string UserId { get; init; } = string.Empty;
    public string RoleId { get; init; } = string.Empty;
    public string? RoleName { get; init; }
}

public record IssueTicketSyncDto
{
    public int Id { get; init; }
    public string TicketCode { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public IssueStatus Status { get; init; } = IssueStatus.Open;
    public IssuePriority Priority { get; init; } = IssuePriority.Medium;
    public string? Category { get; init; }
    public int CompanyId { get; init; }
    public int? ProjectId { get; init; }
    public string? ReportedByUserId { get; init; }
    public string? AssignedToUserId { get; init; }
    public DateTimeOffset? ResolvedAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public record IssueTicketCommentSyncDto
{
    public int Id { get; init; }
    public int TicketId { get; init; }
    public string UserId { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
}

public record InvoiceSyncDto
{
    public int Id { get; init; }
    public string InvoiceNumber { get; init; } = string.Empty;
    public int CompanyId { get; init; }
    public int? ProjectId { get; init; }
    public int? ClientId { get; init; }
    public string ClientName { get; init; } = string.Empty;
    public string? ClientEmail { get; init; }
    public string? ClientAddress { get; init; }
    public DateTimeOffset IssueDate { get; init; }
    public DateTimeOffset DueDate { get; init; }
    public InvoiceStatus Status { get; init; } = InvoiceStatus.Draft;
    public decimal TaxRatePercent { get; init; } = 11.00m;
    public decimal DiscountAmount { get; init; }
    public decimal SubTotal { get; init; }
    public decimal TaxAmount { get; init; }
    public decimal TotalAmount { get; init; }
    public string? Notes { get; init; }
    public string? CreatedByUserId { get; init; }
    public DateTimeOffset? PaidAt { get; init; }
    public string? PaymentMethod { get; init; }
    public string? PaymentProofUrl { get; init; }
    public string? PaymentNotes { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public record InvoiceItemSyncDto
{
    public int Id { get; init; }
    public int InvoiceId { get; init; }
    public string Description { get; init; } = string.Empty;
    public decimal Quantity { get; init; } = 1.00m;
    public decimal UnitPrice { get; init; }
    public decimal Amount { get; init; }
}

public record InvoicePaymentSyncDto
{
    public int Id { get; init; }
    public int? InvoiceId { get; init; }
    public int? ClientId { get; init; }
    public string ClientName { get; init; } = string.Empty;
    public int CompanyId { get; init; }
    public DateTimeOffset PaymentDate { get; init; }
    public string PaymentMethod { get; init; } = "CASH";
    public decimal Amount { get; init; }
    public string? Notes { get; init; }
    public string? PaymentProofUrl { get; init; }
    public string? CreatedByUserId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public record UserMessageSyncDto
{
    public int Id { get; init; }
    public string SenderId { get; init; } = string.Empty;
    public string ReceiverId { get; init; } = string.Empty;
    public int? SenderCompanyId { get; init; }
    public int? ReceiverCompanyId { get; init; }
    public string Subject { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public string? AttachmentUrl { get; init; }
    public string? AttachmentFileName { get; init; }
    public long? AttachmentFileSize { get; init; }
    public string? AttachmentContentType { get; init; }
    public bool IsRead { get; init; }
    public DateTimeOffset? ReadAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

public record MasterInvoiceItemSyncDto
{
    public int Id { get; init; }
    public int CompanyId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string Category { get; init; } = "Jasa";
    public string Unit { get; init; } = "Jam";
    public decimal UnitPrice { get; init; }
    public bool IsActive { get; init; } = true;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public record MasterItemCategorySyncDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string Color { get; init; } = "#6366F1";
    public string Icon { get; init; } = "tag";
    public int OrderIndex { get; init; }
    public bool IsActive { get; init; } = true;
    public int? CompanyId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public record TimesheetPeriodSyncDto
{
    public int Id { get; init; }
    public int CompanyId { get; init; }
    public string PeriodCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public int WorkingDaysCount { get; init; }
    public bool IsClosed { get; init; }
    public string? Notes { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public record CompanyTimesheetConfigSyncDto
{
    public int Id { get; init; }
    public int CompanyId { get; init; }
    public string? TemplateFilePath { get; init; }
    public string HeaderTitle { get; init; } = "ELISTEC - Timesheet";
    public string ClientName { get; init; } = "Tugu Insurance";
    public string? SowNumber { get; init; }
    public string ApproverTitle { get; init; } = "Mengetahui,";
    public string ApproverName { get; init; } = "xxxx";
    public string ResourceTitle { get; init; } = "Resource,";
    public bool IncludeWeekends { get; init; } = true;
    public string WeekendTaskTextFormat { get; init; } = "Hari Libur Akhir Pekan ({DayName}) - Tidak Ada Pengerjaan Task";
    public int HeaderRowIndex { get; init; } = 7;
    public int DataStartRowIndex { get; init; } = 8;
    public string ColumnsMappingJson { get; init; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; init; }
}

public record HolidaySyncDto
{
    public int Id { get; init; }
    public DateOnly Date { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsNational { get; init; } = true;
    public int? CompanyId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public record AnnouncementSyncDto
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public string Type { get; init; } = "Pengumuman Umum";
    public DateTimeOffset StartDate { get; init; }
    public DateTimeOffset EndDate { get; init; }
    public bool IsActive { get; init; } = true;
    public int? CompanyId { get; init; }
    public string? CreatedByUserId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public record TaskDependencySyncDto
{
    public int Id { get; init; }
    public int CompanyId { get; init; }
    public int? ProjectId { get; init; }
    public int PredecessorTaskId { get; init; }
    public int SuccessorTaskId { get; init; }
    public string DependencyType { get; init; } = "FinishToStart";
    public int LagDays { get; init; }
    public string? Notes { get; init; }
    public string? CreatedByUserId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

public record DeliverableSignOffSyncDto
{
    public int Id { get; init; }
    public string DocumentNumber { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string SignOffType { get; init; } = "UAT & BAST";
    public string? MilestoneName { get; init; }
    public string? Description { get; init; }
    public string? DeliverableItemsJson { get; init; }
    public string? AttachmentUrl { get; init; }
    public SignOffStatus Status { get; init; } = SignOffStatus.Draft;
    public int CompanyId { get; init; }
    public int? ProjectId { get; init; }
    public int? ClientCompanyId { get; init; }
    public string ClientName { get; init; } = string.Empty;
    public string? ClientRepresentativeName { get; init; }
    public string? ClientRepresentativeTitle { get; init; }
    public string? SubmittedByUserId { get; init; }
    public DateTimeOffset? SubmittedAt { get; init; }
    public string? ReviewedByUserId { get; init; }
    public DateTimeOffset? ReviewedAt { get; init; }
    public string? DecisionNotes { get; init; }
    public string? DigitalSignatureHash { get; init; }
    public int RevisionCount { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}

public record DeliverableSignOffHistorySyncDto
{
    public int Id { get; init; }
    public int SignOffId { get; init; }
    public string? ActorUserId { get; init; }
    public string ActorName { get; init; } = string.Empty;
    public string Action { get; init; } = "Created";
    public string? Notes { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

public record SyncDatabaseData
{
    public List<CompanySyncDto> Companies { get; init; } = new();
    public List<RoleSyncDto> Roles { get; init; } = new();
    public List<UserSyncDto> Users { get; init; } = new();
    public List<UserRoleSyncDto> UserRoles { get; init; } = new();
    public List<CategorySyncDto> Categories { get; init; } = new();
    public List<MasterPrioritySyncDto> MasterPriorities { get; init; } = new();
    public List<MasterStatusSyncDto> MasterStatuses { get; init; } = new();
    public List<MasterMilestoneSyncDto> MasterMilestones { get; init; } = new();
    public List<ClientSyncDto> Clients { get; init; } = new();
    public List<MasterBadgeSyncDto> MasterBadges { get; init; } = new();
    public List<UserBadgeSyncDto> UserBadges { get; init; } = new();
    public List<DailyCheckInSyncDto> DailyCheckIns { get; init; } = new();
    public List<RewardItemSyncDto> RewardItems { get; init; } = new();
    public List<RewardClaimSyncDto> RewardClaims { get; init; } = new();
    public List<EmailTemplateSyncDto> EmailTemplates { get; init; } = new();
    public List<SystemSettingSyncDto> SystemSettings { get; init; } = new();
    public List<AnnouncementSyncDto> Announcements { get; init; } = new();
    public List<ProjectSyncDto> Projects { get; init; } = new();
    public List<TaskSyncDto> Tasks { get; init; } = new();
    public List<SessionSyncDto> Sessions { get; init; } = new();
    public List<AttendanceSyncDto> Attendances { get; init; } = new();
    public List<WorkNoteSyncDto> Notes { get; init; } = new();
    public List<NoteAttachmentSyncDto> NoteAttachments { get; init; } = new();
    public List<CompanyDocumentSyncDto> Documents { get; init; } = new();
    public List<UserMessageSyncDto> Messages { get; init; } = new();
    public List<IssueTicketSyncDto> IssueTickets { get; init; } = new();
    public List<IssueTicketCommentSyncDto> IssueTicketComments { get; init; } = new();
    public List<InvoiceSyncDto> Invoices { get; init; } = new();
    public List<InvoiceItemSyncDto> InvoiceItems { get; init; } = new();
    public List<InvoicePaymentSyncDto> InvoicePayments { get; init; } = new();
    public List<MasterInvoiceItemSyncDto> MasterInvoiceItems { get; init; } = new();
    public List<MasterItemCategorySyncDto> MasterItemCategories { get; init; } = new();
    public List<TimesheetPeriodSyncDto> TimesheetPeriods { get; init; } = new();
    public List<CompanyTimesheetConfigSyncDto> CompanyTimesheetConfigs { get; init; } = new();
    public List<HolidaySyncDto> Holidays { get; init; } = new();
    public List<TaskDependencySyncDto> TaskDependencies { get; init; } = new();
    public List<DeliverableSignOffSyncDto> DeliverableSignOffs { get; init; } = new();
    public List<DeliverableSignOffHistorySyncDto> DeliverableSignOffHistories { get; init; } = new();
}

public record SyncPayload
{
    public SyncManifest Manifest { get; init; } = new();
    public SyncDatabaseData Data { get; init; } = new();
    public string? FilesZipBase64 { get; init; }
}

public record SyncOperationResult
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public int RecordsProcessed { get; init; }
    public long FileSizeBytes { get; init; }
    public SyncStatus Status { get; init; } = SyncStatus.Success;
    public List<string> Details { get; init; } = new();
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}

public record SyncHistoryDto(
    int Id,
    string Direction,
    string Status,
    string TargetHost,
    int TotalRecordsSynced,
    long FileSizeBytes,
    string? SummaryJson,
    string? ErrorMessage,
    DateTimeOffset CreatedAt,
    string? TriggeredByUserId
);

public class SyncImportJobStatus
{
    public string JobId { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string Status { get; set; } = "Running"; // "Running" | "Completed" | "Failed"
    public bool IsRunning => Status == "Running";
    public int ProgressPercent { get; set; }
    public string CurrentPhase { get; set; } = "Memulai proses impor paket...";
    public string Message { get; set; } = string.Empty;
    public int RecordsProcessed { get; set; }
    public int FilesExtracted { get; set; }
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }
}

public static class SyncImportJobTracker
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SyncImportJobStatus> _jobs = new();
    private static string? _latestJobId;

    public static SyncImportJobStatus StartNewJob(string fileName, long fileSizeBytes)
    {
        var jobId = $"imp_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}_{Guid.NewGuid().ToString("N")[..6]}";
        var status = new SyncImportJobStatus
        {
            JobId = jobId,
            FileName = fileName,
            FileSizeBytes = fileSizeBytes,
            Status = "Running",
            ProgressPercent = 5,
            CurrentPhase = "Menyiapkan dan memvalidasi paket sinkronisasi...",
            Message = $"Sedang memproses berkas {fileName} di latar belakang...",
            StartedAt = DateTimeOffset.UtcNow
        };
        _jobs[jobId] = status;
        _latestJobId = jobId;
        return status;
    }

    public static void UpdateCurrentProgress(int percent, string currentPhase, int? recordsProcessed = null, int? filesExtracted = null)
    {
        var id = _latestJobId;
        if (string.IsNullOrEmpty(id) || !_jobs.TryGetValue(id, out var job) || job.Status != "Running") return;
        job.ProgressPercent = Math.Clamp(percent, job.ProgressPercent, 99);
        job.CurrentPhase = currentPhase;
        if (recordsProcessed.HasValue) job.RecordsProcessed = recordsProcessed.Value;
        if (filesExtracted.HasValue) job.FilesExtracted = filesExtracted.Value;
    }

    public static void CompleteJob(string jobId, SyncOperationResult result)
    {
        if (!_jobs.TryGetValue(jobId, out var job)) return;
        job.Status = result.Success ? "Completed" : "Failed";
        job.ProgressPercent = 100;
        job.CurrentPhase = result.Success ? "Impor & Pemulihan Data Selesai!" : "Proses Impor Gagal";
        job.Message = result.Message;
        job.RecordsProcessed = result.RecordsProcessed;
        job.CompletedAt = DateTimeOffset.UtcNow;
        if (!result.Success) job.ErrorMessage = result.Message;
    }

    public static void FailJob(string jobId, string errorMessage)
    {
        if (!_jobs.TryGetValue(jobId, out var job)) return;
        job.Status = "Failed";
        job.ProgressPercent = 100;
        job.CurrentPhase = "Proses Impor Gagal";
        job.Message = errorMessage;
        job.ErrorMessage = errorMessage;
        job.CompletedAt = DateTimeOffset.UtcNow;
    }

    public static SyncImportJobStatus? GetStatus(string? jobId = null)
    {
        var targetId = !string.IsNullOrWhiteSpace(jobId) ? jobId : _latestJobId;
        if (string.IsNullOrEmpty(targetId)) return null;
        return _jobs.TryGetValue(targetId, out var job) ? job : null;
    }

    public static void ClearCompletedStatus(string? jobId = null)
    {
        var targetId = !string.IsNullOrWhiteSpace(jobId) ? jobId : _latestJobId;
        if (!string.IsNullOrEmpty(targetId))
        {
            _jobs.TryRemove(targetId, out _);
            if (_latestJobId == targetId) _latestJobId = null;
        }
    }
}
