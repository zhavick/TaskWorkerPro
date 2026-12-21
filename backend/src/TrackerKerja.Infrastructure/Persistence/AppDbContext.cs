using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Domain.Entities;

namespace TrackerKerja.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    private readonly ICurrentTenantService? _tenantService;

    public AppDbContext(DbContextOptions<AppDbContext> options, ICurrentTenantService? tenantService = null)
        : base(options)
    {
        _tenantService = tenantService;
    }

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<UserCareer> UserCareers => Set<UserCareer>();
    public DbSet<UserSkill> UserSkills => Set<UserSkill>();
    public DbSet<AppRole> Roles => Set<AppRole>();
    public DbSet<AppUserRole> UserRoles => Set<AppUserRole>();
    public DbSet<UserRefreshToken> UserRefreshTokens => Set<UserRefreshToken>();
    public DbSet<MasterPriority> MasterPriorities => Set<MasterPriority>();
    public DbSet<MasterStatus> MasterStatuses => Set<MasterStatus>();
    public DbSet<MasterMilestone> MasterMilestones => Set<MasterMilestone>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<WorkTask> Tasks => Set<WorkTask>();
    public DbSet<WorkSession> Sessions => Set<WorkSession>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<WorkNote> Notes => Set<WorkNote>();
    public DbSet<NoteAttachment> NoteAttachments => Set<NoteAttachment>();
    public DbSet<MasterBadge> MasterBadges => Set<MasterBadge>();
    public DbSet<UserBadge> UserBadges => Set<UserBadge>();
    public DbSet<DailyCheckIn> DailyCheckIns => Set<DailyCheckIn>();
    public DbSet<RewardItem> RewardItems => Set<RewardItem>();
    public DbSet<RewardClaim> RewardClaims => Set<RewardClaim>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<UserAnnouncementRead> UserAnnouncementReads => Set<UserAnnouncementRead>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<JsonHistory> JsonHistories => Set<JsonHistory>();
    public DbSet<SqlHistory> SqlHistories => Set<SqlHistory>();
    public DbSet<SyncHistory> SyncHistories => Set<SyncHistory>();
    public DbSet<UserBadgeSnapshot> UserBadgeSnapshots => Set<UserBadgeSnapshot>();
    public DbSet<ImportLog> ImportLogs => Set<ImportLog>();
    public DbSet<UserNotification> UserNotifications => Set<UserNotification>();
    public DbSet<UserNotificationPreference> UserNotificationPreferences => Set<UserNotificationPreference>();
    public DbSet<TimesheetPeriod> TimesheetPeriods => Set<TimesheetPeriod>();
    public DbSet<CompanyTimesheetConfig> CompanyTimesheetConfigs => Set<CompanyTimesheetConfig>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<ProjectSharedCompany> ProjectSharedCompanies => Set<ProjectSharedCompany>();
    public DbSet<IssueTicket> IssueTickets => Set<IssueTicket>();
    public DbSet<IssueTicketComment> IssueTicketComments => Set<IssueTicketComment>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
    public DbSet<InvoicePayment> InvoicePayments => Set<InvoicePayment>();
    public DbSet<CompanyDocument> Documents => Set<CompanyDocument>();
    public DbSet<MasterInvoiceItem> MasterInvoiceItems => Set<MasterInvoiceItem>();
    public DbSet<MasterItemCategory> MasterItemCategories => Set<MasterItemCategory>();
    public DbSet<UserMessage> Messages => Set<UserMessage>();
    public DbSet<TaskDependency> TaskDependencies => Set<TaskDependency>();
    public DbSet<DeliverableSignOff> DeliverableSignOffs => Set<DeliverableSignOff>();
    public DbSet<DeliverableSignOffHistory> DeliverableSignOffHistories => Set<DeliverableSignOffHistory>();

    public int? CurrentCompanyId => _tenantService?.CompanyId;
    public bool IsCurrentUserAdmin => _tenantService?.IsAdmin ?? false;
    public bool IsCurrentUserSuperAdmin => _tenantService?.IsSuperAdmin ?? false;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. Table Names Mapping
        modelBuilder.Entity<Company>().ToTable("companies");
        modelBuilder.Entity<AppUser>().ToTable("asp_net_users");
        modelBuilder.Entity<UserCareer>().ToTable("user_careers");
        modelBuilder.Entity<UserCareer>()
            .HasOne(c => c.User)
            .WithMany(u => u.Careers)
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<UserSkill>().ToTable("user_skills");
        modelBuilder.Entity<UserSkill>()
            .HasOne(s => s.User)
            .WithMany(u => u.Skills)
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<AppRole>().ToTable("asp_net_roles");
        modelBuilder.Entity<AppUserRole>(entity =>
        {
            entity.ToTable("asp_net_user_roles");
            entity.HasKey(ur => new { ur.UserId, ur.RoleId });
        });
        modelBuilder.Entity<UserRefreshToken>().ToTable("user_refresh_tokens");
        modelBuilder.Entity<MasterPriority>().ToTable("master_priorities");
        modelBuilder.Entity<MasterStatus>().ToTable("master_statuses");
        modelBuilder.Entity<MasterMilestone>().ToTable("master_milestones");
        modelBuilder.Entity<Category>().ToTable("categories");
        modelBuilder.Entity<SystemSetting>().ToTable("system_settings");
        modelBuilder.Entity<EmailTemplate>().ToTable("email_templates");
        modelBuilder.Entity<Project>().ToTable("projects");
        modelBuilder.Entity<ProjectSharedCompany>().ToTable("project_shared_companies");
        modelBuilder.Entity<WorkTask>().ToTable("tasks");
        modelBuilder.Entity<WorkSession>().ToTable("sessions");
        modelBuilder.Entity<Attendance>().ToTable("attendances");
        modelBuilder.Entity<WorkNote>().ToTable("notes");
        modelBuilder.Entity<NoteAttachment>().ToTable("note_attachments");
        modelBuilder.Entity<MasterBadge>().ToTable("master_badges");
        modelBuilder.Entity<UserBadge>().ToTable("user_badges");
        modelBuilder.Entity<UserBadgeSnapshot>().ToTable("user_badge_snapshots");
        modelBuilder.Entity<DailyCheckIn>().ToTable("daily_check_ins");
        modelBuilder.Entity<RewardItem>().ToTable("reward_items");
        modelBuilder.Entity<RewardClaim>().ToTable("reward_claims");
        modelBuilder.Entity<Announcement>().ToTable("announcements");
        modelBuilder.Entity<UserAnnouncementRead>().ToTable("user_announcement_reads");
        modelBuilder.Entity<AuditLog>().ToTable("audit_logs");
        modelBuilder.Entity<JsonHistory>().ToTable("json_histories");
        modelBuilder.Entity<SqlHistory>().ToTable("sql_histories");
        modelBuilder.Entity<SyncHistory>().ToTable("sync_histories");
        modelBuilder.Entity<ImportLog>().ToTable("import_logs");
        modelBuilder.Entity<IssueTicket>().ToTable("issue_tickets");
        modelBuilder.Entity<IssueTicketComment>().ToTable("issue_ticket_comments");
        modelBuilder.Entity<Invoice>().ToTable("invoices");
        modelBuilder.Entity<InvoiceItem>().ToTable("invoice_items");
        modelBuilder.Entity<InvoicePayment>().ToTable("invoice_payments");
        modelBuilder.Entity<CompanyDocument>().ToTable("documents");

        // 2. Primary Keys & Unique Constraints
        modelBuilder.Entity<SystemSetting>().HasKey(s => s.Key);

        modelBuilder.Entity<Attendance>()
            .HasIndex(a => new { a.UserId, a.Date })
            .IsUnique();

        modelBuilder.Entity<DailyCheckIn>()
            .HasIndex(d => new { d.UserId, d.CheckInDate })
            .IsUnique();

        modelBuilder.Entity<UserBadge>()
            .HasIndex(ub => new { ub.UserId, ub.BadgeId })
            .IsUnique();

        modelBuilder.Entity<UserAnnouncementRead>()
            .HasIndex(uar => new { uar.AnnouncementId, uar.UserId })
            .IsUnique();

        // 3. Foreign Key Relationships
        modelBuilder.Entity<WorkTask>()
            .HasOne(t => t.ParentTask)
            .WithMany(t => t.Subtasks)
            .HasForeignKey(t => t.ParentTaskId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<WorkTask>()
            .HasOne(t => t.AssignedToUser)
            .WithMany(u => u.AssignedTasks)
            .HasForeignKey(t => t.AssignedToUserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<WorkTask>()
            .HasOne(t => t.CreatedByUser)
            .WithMany()
            .HasForeignKey(t => t.CreatedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Project>()
            .HasOne(p => p.ProjectManager)
            .WithMany()
            .HasForeignKey(p => p.ProjectManagerId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Company>()
            .HasOne(c => c.CreatedByCompany)
            .WithMany(c => c.ClientCompanies)
            .HasForeignKey(c => c.CreatedByCompanyId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Project>()
            .HasOne(p => p.Company)
            .WithMany(c => c.Projects)
            .HasForeignKey(p => p.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Project>()
            .HasOne(p => p.ClientCompany)
            .WithMany(c => c.ClientProjects)
            .HasForeignKey(p => p.ClientCompanyId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<ProjectSharedCompany>()
            .HasIndex(psc => new { psc.ProjectId, psc.CompanyId })
            .IsUnique();

        modelBuilder.Entity<ProjectSharedCompany>()
            .HasOne(psc => psc.Project)
            .WithMany(p => p.SharedCompanies)
            .HasForeignKey(psc => psc.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ProjectSharedCompany>()
            .HasOne(psc => psc.Company)
            .WithMany(c => c.SharedProjects)
            .HasForeignKey(psc => psc.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<WorkSession>()
            .HasOne(s => s.Task)
            .WithMany(t => t.Sessions)
            .HasForeignKey(s => s.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<WorkNote>()
            .HasOne(n => n.AuthorUser)
            .WithMany(u => u.Notes)
            .HasForeignKey(n => n.AuthorUserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<WorkNote>()
            .HasMany(n => n.Attachments)
            .WithOne(a => a.Note)
            .HasForeignKey(a => a.NoteId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RewardClaim>()
            .HasOne(rc => rc.User)
            .WithMany(u => u.RewardClaims)
            .HasForeignKey(rc => rc.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RewardClaim>()
            .HasOne(rc => rc.ProcessedByUser)
            .WithMany()
            .HasForeignKey(rc => rc.ProcessedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Attendance>()
            .HasOne(a => a.User)
            .WithMany(u => u.Attendances)
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Attendance>()
            .HasOne(a => a.ApprovedByUser)
            .WithMany()
            .HasForeignKey(a => a.ApprovedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        // Enterprise Modules Relationships
        modelBuilder.Entity<Invoice>()
            .HasOne(i => i.Company)
            .WithMany()
            .HasForeignKey(i => i.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Invoice>()
            .HasOne(i => i.Project)
            .WithMany()
            .HasForeignKey(i => i.ProjectId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Invoice>()
            .HasOne(i => i.Client)
            .WithMany()
            .HasForeignKey(i => i.ClientId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Invoice>()
            .HasOne(i => i.CreatedByUser)
            .WithMany()
            .HasForeignKey(i => i.CreatedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Invoice>()
            .HasMany(i => i.Items)
            .WithOne(it => it.Invoice)
            .HasForeignKey(it => it.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<InvoicePayment>()
            .HasOne(p => p.Invoice)
            .WithMany(i => i.Payments)
            .HasForeignKey(p => p.InvoiceId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<InvoicePayment>()
            .HasOne(p => p.Company)
            .WithMany()
            .HasForeignKey(p => p.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<InvoicePayment>()
            .HasOne(p => p.Client)
            .WithMany()
            .HasForeignKey(p => p.ClientId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<InvoicePayment>()
            .HasOne(p => p.CreatedByUser)
            .WithMany()
            .HasForeignKey(p => p.CreatedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<IssueTicket>()
            .HasOne(t => t.Company)
            .WithMany()
            .HasForeignKey(t => t.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<IssueTicket>()
            .HasOne(t => t.Project)
            .WithMany()
            .HasForeignKey(t => t.ProjectId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<IssueTicket>()
            .HasOne(t => t.ReportedByUser)
            .WithMany()
            .HasForeignKey(t => t.ReportedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<IssueTicket>()
            .HasOne(t => t.AssignedToUser)
            .WithMany()
            .HasForeignKey(t => t.AssignedToUserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<IssueTicket>()
            .HasMany(t => t.Comments)
            .WithOne(c => c.Ticket)
            .HasForeignKey(c => c.TicketId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<IssueTicketComment>()
            .HasOne(c => c.User)
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CompanyDocument>()
            .HasOne(d => d.Company)
            .WithMany()
            .HasForeignKey(d => d.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CompanyDocument>()
            .HasOne(d => d.Project)
            .WithMany()
            .HasForeignKey(d => d.ProjectId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<CompanyDocument>()
            .HasOne(d => d.UploadedByUser)
            .WithMany()
            .HasForeignKey(d => d.UploadedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        // 4. Multi-Tenancy Global Query Filter
        // SuperAdmin can see across companies when CurrentCompanyId == null,
        // but any user with an assigned corporation (including Corporate Admin) is strictly restricted to their own corporation!
        modelBuilder.Entity<WorkTask>().HasQueryFilter(t =>
            IsCurrentUserSuperAdmin || CurrentCompanyId == null || t.CompanyId == CurrentCompanyId ||
            (t.Project != null && ((t.Project.IsSharedWithClient && t.Project.ClientCompanyId == CurrentCompanyId) || t.Project.SharedCompanies.Any(sc => sc.CompanyId == CurrentCompanyId))));

        modelBuilder.Entity<Project>().HasQueryFilter(p =>
            IsCurrentUserSuperAdmin || CurrentCompanyId == null || p.CompanyId == CurrentCompanyId ||
            (p.IsSharedWithClient && p.ClientCompanyId == CurrentCompanyId) ||
            p.SharedCompanies.Any(sc => sc.CompanyId == CurrentCompanyId));

        modelBuilder.Entity<WorkNote>().HasQueryFilter(n =>
            IsCurrentUserSuperAdmin || IsCurrentUserAdmin || n.CompanyId == null || CurrentCompanyId == null || n.CompanyId == CurrentCompanyId || n.Category == "SOP");

        modelBuilder.Entity<Announcement>().HasQueryFilter(a =>
            IsCurrentUserSuperAdmin || a.CompanyId == null || CurrentCompanyId == null || a.CompanyId == CurrentCompanyId);

        modelBuilder.Entity<UserNotificationPreference>().ToTable("user_notification_preferences");
        modelBuilder.Entity<UserNotificationPreference>()
            .HasIndex(p => new { p.UserId, p.Key })
            .IsUnique();

        modelBuilder.Entity<UserNotification>().ToTable("user_notifications");
        modelBuilder.Entity<UserNotification>()
            .HasOne(n => n.User)
            .WithMany()
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserNotification>()
            .HasOne(n => n.Company)
            .WithMany()
            .HasForeignKey(n => n.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserNotification>().HasQueryFilter(n =>
            IsCurrentUserSuperAdmin || CurrentCompanyId == null || n.CompanyId == CurrentCompanyId);

        modelBuilder.Entity<TimesheetPeriod>().ToTable("timesheet_periods");
        modelBuilder.Entity<TimesheetPeriod>()
            .HasOne(p => p.Company)
            .WithMany(c => c.TimesheetPeriods)
            .HasForeignKey(p => p.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<TimesheetPeriod>().HasQueryFilter(p =>
            IsCurrentUserSuperAdmin || CurrentCompanyId == null || p.CompanyId == CurrentCompanyId);

        modelBuilder.Entity<CompanyTimesheetConfig>().ToTable("company_timesheet_configs");
        modelBuilder.Entity<CompanyTimesheetConfig>()
            .HasOne(c => c.Company)
            .WithOne(comp => comp.TimesheetConfig)
            .HasForeignKey<CompanyTimesheetConfig>(c => c.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<CompanyTimesheetConfig>().HasQueryFilter(c =>
            IsCurrentUserSuperAdmin || CurrentCompanyId == null || c.CompanyId == CurrentCompanyId);

        modelBuilder.Entity<Holiday>().ToTable("holidays");
        modelBuilder.Entity<Holiday>()
            .HasOne(h => h.Company)
            .WithMany()
            .HasForeignKey(h => h.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Holiday>().HasQueryFilter(h =>
            IsCurrentUserSuperAdmin || h.CompanyId == null || CurrentCompanyId == null || h.CompanyId == CurrentCompanyId);

        modelBuilder.Entity<Client>().ToTable("clients");
        modelBuilder.Entity<Client>()
            .HasOne(c => c.Company)
            .WithMany()
            .HasForeignKey(c => c.CompanyId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Client>()
            .HasOne(c => c.SourceCompany)
            .WithMany()
            .HasForeignKey(c => c.SourceCompanyId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Client>().HasQueryFilter(c =>
            IsCurrentUserSuperAdmin || c.CompanyId == null || CurrentCompanyId == null || c.CompanyId == CurrentCompanyId);

        modelBuilder.Entity<IssueTicket>().HasQueryFilter(i =>
            IsCurrentUserSuperAdmin || CurrentCompanyId == null || i.CompanyId == CurrentCompanyId);

        modelBuilder.Entity<Invoice>().HasQueryFilter(inv =>
            IsCurrentUserSuperAdmin || CurrentCompanyId == null || inv.CompanyId == CurrentCompanyId);

        modelBuilder.Entity<InvoicePayment>().HasQueryFilter(p =>
            IsCurrentUserSuperAdmin || CurrentCompanyId == null || p.CompanyId == CurrentCompanyId);

        modelBuilder.Entity<CompanyDocument>().HasQueryFilter(d =>
            IsCurrentUserSuperAdmin || IsCurrentUserAdmin || CurrentCompanyId == null || d.CompanyId == CurrentCompanyId || d.Category == "SOP");

        modelBuilder.Entity<MasterInvoiceItem>().ToTable("master_invoice_items");
        modelBuilder.Entity<MasterInvoiceItem>().HasQueryFilter(it =>
            IsCurrentUserSuperAdmin || CurrentCompanyId == null || it.CompanyId == CurrentCompanyId);

        modelBuilder.Entity<MasterItemCategory>().ToTable("master_item_categories");
        modelBuilder.Entity<MasterItemCategory>().HasQueryFilter(c =>
            IsCurrentUserSuperAdmin || CurrentCompanyId == null || c.CompanyId == null || c.CompanyId == CurrentCompanyId);

        modelBuilder.Entity<UserMessage>().ToTable("user_messages");
        modelBuilder.Entity<UserMessage>()
            .HasOne(m => m.Sender)
            .WithMany()
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<UserMessage>()
            .HasOne(m => m.Receiver)
            .WithMany()
            .HasForeignKey(m => m.ReceiverId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<UserMessage>()
            .HasOne(m => m.SenderCompany)
            .WithMany()
            .HasForeignKey(m => m.SenderCompanyId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<UserMessage>()
            .HasOne(m => m.ReceiverCompany)
            .WithMany()
            .HasForeignKey(m => m.ReceiverCompanyId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<TaskDependency>().ToTable("task_dependencies");
        modelBuilder.Entity<TaskDependency>()
            .HasIndex(td => new { td.PredecessorTaskId, td.SuccessorTaskId })
            .IsUnique();
        modelBuilder.Entity<TaskDependency>()
            .HasOne(td => td.Company)
            .WithMany()
            .HasForeignKey(td => td.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<TaskDependency>()
            .HasOne(td => td.Project)
            .WithMany()
            .HasForeignKey(td => td.ProjectId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<TaskDependency>()
            .HasOne(td => td.PredecessorTask)
            .WithMany()
            .HasForeignKey(td => td.PredecessorTaskId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<TaskDependency>()
            .HasOne(td => td.SuccessorTask)
            .WithMany()
            .HasForeignKey(td => td.SuccessorTaskId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<TaskDependency>()
            .HasOne(td => td.CreatedByUser)
            .WithMany()
            .HasForeignKey(td => td.CreatedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<TaskDependency>().HasQueryFilter(td =>
            IsCurrentUserSuperAdmin || CurrentCompanyId == null || td.CompanyId == CurrentCompanyId ||
            (td.Project != null && ((td.Project.IsSharedWithClient && td.Project.ClientCompanyId == CurrentCompanyId) || td.Project.SharedCompanies.Any(sc => sc.CompanyId == CurrentCompanyId))));

        modelBuilder.Entity<DeliverableSignOff>().ToTable("deliverable_sign_offs");
        modelBuilder.Entity<DeliverableSignOff>()
            .HasOne(s => s.Company)
            .WithMany()
            .HasForeignKey(s => s.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<DeliverableSignOff>()
            .HasOne(s => s.Project)
            .WithMany()
            .HasForeignKey(s => s.ProjectId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<DeliverableSignOff>()
            .HasOne(s => s.ClientCompany)
            .WithMany()
            .HasForeignKey(s => s.ClientCompanyId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<DeliverableSignOff>()
            .HasOne(s => s.SubmittedByUser)
            .WithMany()
            .HasForeignKey(s => s.SubmittedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<DeliverableSignOff>()
            .HasOne(s => s.ReviewedByUser)
            .WithMany()
            .HasForeignKey(s => s.ReviewedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<DeliverableSignOff>()
            .HasMany(s => s.Histories)
            .WithOne(h => h.SignOff)
            .HasForeignKey(h => h.SignOffId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<DeliverableSignOff>().HasQueryFilter(s =>
            IsCurrentUserSuperAdmin || CurrentCompanyId == null || s.CompanyId == CurrentCompanyId || s.ClientCompanyId == CurrentCompanyId ||
            (s.Project != null && ((s.Project.IsSharedWithClient && s.Project.ClientCompanyId == CurrentCompanyId) || s.Project.SharedCompanies.Any(sc => sc.CompanyId == CurrentCompanyId))));

        modelBuilder.Entity<DeliverableSignOffHistory>().ToTable("deliverable_sign_off_histories");
        modelBuilder.Entity<DeliverableSignOffHistory>()
            .HasOne(h => h.ActorUser)
            .WithMany()
            .HasForeignKey(h => h.ActorUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<DateTimeOffset>()
            .HaveConversion<DateTimeOffsetToUtcConverter>();

        configurationBuilder.Properties<DateTimeOffset?>()
            .HaveConversion<NullableDateTimeOffsetToUtcConverter>();
    }
}

public class DateTimeOffsetToUtcConverter : ValueConverter<DateTimeOffset, DateTimeOffset>
{
    public DateTimeOffsetToUtcConverter()
        : base(
            d => d.ToUniversalTime(),
            d => d.ToUniversalTime())
    {
    }
}

public class NullableDateTimeOffsetToUtcConverter : ValueConverter<DateTimeOffset?, DateTimeOffset?>
{
    public NullableDateTimeOffsetToUtcConverter()
        : base(
            d => d.HasValue ? d.Value.ToUniversalTime() : d,
            d => d.HasValue ? d.Value.ToUniversalTime() : d)
    {
    }
}
