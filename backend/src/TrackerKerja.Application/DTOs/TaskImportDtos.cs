using TrackerKerja.Domain.Enums;

namespace TrackerKerja.Application.DTOs;

public enum TaskImportValidationStatus
{
    Valid,
    Warning,
    Error
}

public record ImportDiscrepancyItemDto(
    int RowIndex,
    int ExcelRowNumber,
    string? SheetName,
    string Title,
    string Category,
    string Reason
);

public record TaskImportRowDto(
    int RowIndex,
    string? TaskCode,
    string? ParentTaskCode,
    string Title,
    string? Description,
    string? ProjectName,
    int? MatchedProjectId,
    string? PicIdentifier,
    string? MatchedUserId,
    string? MatchedUserName,
    TaskPriority Priority,
    Domain.Enums.TaskStatus Status,
    int Progress,
    DateTimeOffset? StartDate,
    DateTimeOffset? DueDate,
    string? Milestone,
    string? Obstacle,
    string? Solution,
    TaskImportValidationStatus ValidationStatus,
    List<string> ValidationMessages,
    bool IsUpdate = false,
    int? ExistingTaskId = null,
    string? PicEmail = null,
    string? Notes = null,
    List<string>? Differences = null,
    bool HasDifferences = false,
    bool IsDuplicateInFile = false,
    int? DuplicateOfRowIndex = null,
    string? SheetName = null,
    int ExcelRowNumber = 0,
    string? JenisTask = null,
    string? ModuleName = null,
    DateTimeOffset? CompletedDate = null,
    string? BugType = null
);

public record TaskImportPreviewDto(
    string FileName,
    int TotalRows,
    int ValidCount,
    int WarningCount,
    int ErrorCount,
    List<TaskImportRowDto> Rows,
    int? DetectedCompanyId = null,
    string? DetectedCompanyName = null,
    int UpdatedCount = 0,
    int UnchangedCount = 0,
    int NewCount = 0,
    int DuplicateInFileCount = 0,
    int SkippedEmptyRowsCount = 0,
    List<string>? ProcessedSheets = null,
    List<string>? IgnoredSheets = null
);

public record TaskImportCommitRequest(
    int? DefaultProjectId,
    string? BulkAssignUserId,
    List<int>? SelectedRowIndexes,
    List<TaskImportRowDto> Rows,
    bool AutoCreateMissingUsers = true,
    string? DefaultJobTitle = null,
    string? DefaultPassword = null,
    string? EmailDomain = null,
    bool AutoApproveNewUsers = true,
    string? CompanyName = null,
    int? CompanyId = null
);

public record TaskImportResultDto(
    int TotalProcessed,
    int TotalImported,
    int TotalProjectsCreated,
    List<string> Messages,
    int TotalUsersCreated = 0,
    int TotalUpdated = 0,
    int TotalCreated = 0,
    int TotalDuplicatesInFile = 0,
    int TotalSkipped = 0,
    List<ImportDiscrepancyItemDto>? Discrepancies = null
);
