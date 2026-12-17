namespace TrackerKerja.Application.DTOs;

public record CompanyPurgeOptionDto(
    int CompanyId,
    string CompanyName,
    string CompanyCode,
    string CompanyAlias,
    string ConfirmationKeyword,
    int TasksCount,
    int SubtasksCount,
    int ProjectsCount,
    int SessionsCount,
    int NotesCount,
    int AttendancesCount,
    int NonAdminUsersCount
);

public record DataMaintenanceStatsDto(
    int TotalTasks,
    int TotalSubtasks,
    int TotalProjects,
    int TotalWorkSessions,
    int TotalAttendances,
    int TotalNotes,
    int TotalNoteAttachments,
    int TotalNonAdminUsers,
    int TotalGamificationRecords,
    int TotalToolHistories,
    int TotalAuditLogs,
    int ProtectedAdminUsers,
    int ProtectedMasterDataItems,
    int ProtectedAnnouncements,
    List<CompanyPurgeOptionDto>? CompaniesWithTasks = null
)
{
    // Backwards-compatible aliases for existing tests and API callers
    public int TasksCount => TotalTasks;
    public int ProjectsCount => TotalProjects;
    public int SessionsCount => TotalWorkSessions;
    public int AttendancesCount => TotalAttendances;
    public int NotesCount => TotalNotes;
    public int NoteAttachmentsCount => TotalNoteAttachments;
    public int NonAdminUsersCount => TotalNonAdminUsers;
    public int ToolHistoriesCount => TotalToolHistories;
    public int AuditLogsCount => TotalAuditLogs;
    public int AdminUsersCount => ProtectedAdminUsers;
    public int MasterDataItemsCount => ProtectedMasterDataItems;
    public int AnnouncementsCount => ProtectedAnnouncements;
}

public record DataPurgeRequest(
    bool PurgeAll,
    bool PurgeTasks,
    bool PurgeProjects,
    bool PurgeAttendances,
    bool PurgeNotes,
    bool PurgeNonAdminUsers,
    bool PurgeAuditAndHistories,
    string ConfirmationKeyword,
    bool PurgeAllOperational = false,
    int? TargetCompanyId = null,
    bool PurgeCompanyAll = false
)
{
    public bool IsFullPurge => PurgeAll || PurgeAllOperational;
    public bool IsCompanyPartialPurge =>
        (TargetCompanyId.HasValue && TargetCompanyId.Value > 0) ||
        (!string.IsNullOrWhiteSpace(ConfirmationKeyword) &&
         ConfirmationKeyword.Trim().StartsWith("RESET-PARTIAL-", StringComparison.OrdinalIgnoreCase));
}

public record DataPurgeResultDto(
    bool Success,
    int TotalRecordsDeleted,
    int DeletedTasksCount,
    int DeletedProjectsCount,
    int DeletedSessionsCount,
    int DeletedAttendancesCount,
    int DeletedNotesCount,
    int DeletedUsersCount,
    int DeletedHistoriesCount,
    List<string> Messages
);
