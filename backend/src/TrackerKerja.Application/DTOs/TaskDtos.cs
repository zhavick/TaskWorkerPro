using TrackerKerja.Domain.Enums;

namespace TrackerKerja.Application.DTOs;

public record TaskItemDto(
    int Id,
    string Title,
    string? Description,
    TaskPriority Priority,
    Domain.Enums.TaskStatus Status,
    int Progress,
    string? Milestone,
    string? Obstacle,
    string? Solution,
    int? ProjectId,
    string? ProjectName,
    string? ProjectColor,
    int? CategoryId,
    string? CategoryName,
    string? AssignedToUserId,
    string? AssignedToUserName,
    string? AssignedToAvatar,
    int? ParentTaskId,
    int SubtasksCount,
    int CompletedSubtasksCount,
    long TotalDurationSeconds,
    DateTimeOffset? StartDate,
    DateTimeOffset? DueDate,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string? CreatedByUserId = null,
    string? CreatedByUserName = null
);

public record SubtaskDto(
    int Id,
    string Title,
    Domain.Enums.TaskStatus Status,
    TaskPriority Priority,
    int Progress,
    string? AssignedToUserId,
    string? AssignedToUserName,
    DateTimeOffset? DueDate,
    DateTimeOffset CreatedAt
);

public record TaskSessionDto(
    int Id,
    string UserId,
    string UserName,
    DateTimeOffset StartTime,
    DateTimeOffset? EndTime,
    long Duration,
    string? Notes,
    DateTimeOffset CreatedAt
);

public record TaskDetailDto(
    TaskItemDto Task,
    List<SubtaskDto> Subtasks,
    List<TaskSessionDto> RecentSessions
);

public record CreateTaskRequest(
    string Title,
    string? Description = null,
    TaskPriority Priority = TaskPriority.Medium,
    Domain.Enums.TaskStatus Status = Domain.Enums.TaskStatus.Todo,
    int Progress = 0,
    string? Milestone = null,
    string? Obstacle = null,
    string? Solution = null,
    int? ProjectId = null,
    int? CategoryId = null,
    string? AssignedToUserId = null,
    int? ParentTaskId = null,
    DateTimeOffset? StartDate = null,
    DateTimeOffset? DueDate = null,
    // Optional Initial Work Duration
    int? DurationMinutes = null,
    DateTimeOffset? WorkSessionStartTime = null,
    DateTimeOffset? WorkSessionEndTime = null,
    string? WorkSessionNotes = null,
    DateOnly? WorkSessionDate = null
);

public record UpdateTaskRequest(
    string Title,
    string? Description,
    TaskPriority? Priority = TaskPriority.Medium,
    Domain.Enums.TaskStatus? Status = Domain.Enums.TaskStatus.Todo,
    int Progress = 0,
    string? Milestone = null,
    string? Obstacle = null,
    string? Solution = null,
    int? ProjectId = null,
    int? CategoryId = null,
    string? AssignedToUserId = null,
    DateTimeOffset? StartDate = null,
    DateTimeOffset? DueDate = null
);

public record UnifiedSaveTaskRequest(
    string Title,
    string? Description,
    TaskPriority? Priority = TaskPriority.Medium,
    Domain.Enums.TaskStatus? Status = Domain.Enums.TaskStatus.Todo,
    int Progress = 0,
    string? Milestone = null,
    string? Obstacle = null,
    string? Solution = null,
    int? ProjectId = null,
    int? CategoryId = null,
    string? AssignedToUserId = null,
    DateTimeOffset? StartDate = null,
    DateTimeOffset? DueDate = null,
    // Optional Manual Work Session Parameter
    bool LogManualSession = false,
    DateTimeOffset? ManualSessionStartTime = null,
    DateTimeOffset? ManualSessionEndTime = null,
    string? ManualSessionNotes = null,
    int? ManualSessionDurationMinutes = null,
    DateOnly? ManualSessionDate = null
);

public record AddTaskDurationRequest(
    int DurationMinutes,
    DateOnly? WorkDate = null,
    DateTimeOffset? StartTime = null,
    DateTimeOffset? EndTime = null,
    string? Notes = null
);

public record UpdateTaskStatusRequest(
    Domain.Enums.TaskStatus Status
);

public record UpdateTaskProgressRequest(
    int Progress
);

public record CreateSubtaskRequest(
    string Title,
    TaskPriority Priority,
    string? AssignedToUserId,
    DateTimeOffset? DueDate
);

public record TaskExportFilterDto
{
    public string Format { get; init; } = "standard"; // "standard" | "arms"
    public DateTimeOffset? StartDate { get; init; }
    public DateTimeOffset? EndDate { get; init; }
    public int? ProjectId { get; init; }
    public int? Status { get; init; }
    public string Scope { get; init; } = "all"; // "mine" | "all"
    public int? CompanyId { get; init; }
}

public record BulkUpdateTaskStatusRequest(
    List<int> TaskIds,
    Domain.Enums.TaskStatus Status
);

public record BulkUpdateTaskPriorityRequest(
    List<int> TaskIds,
    TaskPriority Priority
);

public record BulkDeleteTasksRequest(
    List<int> TaskIds
);

public record DuplicateTaskItemDto(
    int Id,
    string Title,
    string? Description,
    int? ProjectId,
    string? ProjectName,
    string? AssignedToUserId,
    string? AssignedToUserName,
    int? CompanyId,
    string? Status,
    string? Priority,
    DateTimeOffset CreatedAt
);

public record DuplicateTaskGroupDto(
    string GroupKey,
    string Title,
    int? ProjectId,
    string? ProjectName,
    string? AssignedToUserId,
    string? AssignedToUserName,
    int TotalCopies,
    int RedundantCopiesCount,
    DuplicateTaskItemDto PrimaryTask,
    List<DuplicateTaskItemDto> DuplicateCopies
);

public record DuplicateTasksSummaryDto(
    int TotalDuplicateGroups,
    int TotalRedundantTasks,
    List<DuplicateTaskGroupDto> Groups
);

public record CleanupDuplicateTasksRequest(
    int? CompanyId = null,
    List<int>? DuplicateTaskIds = null
);
