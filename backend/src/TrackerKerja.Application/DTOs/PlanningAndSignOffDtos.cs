namespace TrackerKerja.Application.DTOs;

public record CreateTaskDependencyRequest(
    int PredecessorTaskId,
    int SuccessorTaskId,
    string DependencyType = "FinishToStart",
    int LagDays = 0,
    string? Notes = null
);

public record UpdateTaskDependencyRequest(
    string DependencyType = "FinishToStart",
    int LagDays = 0,
    string? Notes = null
);

public record UpdateGanttTaskScheduleRequest(
    DateTimeOffset? StartDate = null,
    DateTimeOffset? DueDate = null,
    int? Progress = null,
    string? AssignedToUserId = null
);

public record CreateSignOffRequest(
    string Title,
    string SignOffType = "UAT & BAST",
    int? ProjectId = null,
    int? ClientCompanyId = null,
    string ClientName = "",
    string? MilestoneName = null,
    string? Description = null,
    string? DeliverableItemsJson = null,
    string? AttachmentUrl = null,
    string? ClientRepresentativeName = null,
    string? ClientRepresentativeTitle = null,
    bool SubmitImmediately = false
);

public record UpdateSignOffRequest(
    string Title,
    string SignOffType = "UAT & BAST",
    int? ProjectId = null,
    int? ClientCompanyId = null,
    string ClientName = "",
    string? MilestoneName = null,
    string? Description = null,
    string? DeliverableItemsJson = null,
    string? AttachmentUrl = null,
    string? ClientRepresentativeName = null,
    string? ClientRepresentativeTitle = null
);

public record SignOffDecisionRequest(
    string Decision, // "Approve" | "RequestRevision" | "Reject"
    string? Notes = null,
    string? ClientRepresentativeName = null,
    string? ClientRepresentativeTitle = null
);
