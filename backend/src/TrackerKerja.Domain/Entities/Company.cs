namespace TrackerKerja.Domain.Entities;

public class Company
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Address { get; set; }
    public string? ContactEmail { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Feature Modules Matrix
    public bool EnableDms { get; set; } = true;
    public bool EnableTicketing { get; set; } = true;
    public bool EnableInvoicing { get; set; } = true;
    public bool EnableWorkload { get; set; } = true;
    public bool EnableSignOff { get; set; } = true;

    // Storage Quota & File Limits
    public long MaxStorageSizeBytes { get; set; } = 1073741824; // Default 1 GB
    public long MaxUploadFileSizeBytes { get; set; } = 52428800; // Default 50 MB per file

    // Creator -> Client Relationship (Perusahaan Pembuat -> Perusahaan Client)
    public int? CreatedByCompanyId { get; set; }
    public string? CreatedByUserId { get; set; }

    // Navigation properties
    public Company? CreatedByCompany { get; set; }
    public ICollection<Company> ClientCompanies { get; set; } = new List<Company>();
    public ICollection<AppUser> Users { get; set; } = new List<AppUser>();
    public ICollection<Project> Projects { get; set; } = new List<Project>();
    public ICollection<Project> ClientProjects { get; set; } = new List<Project>();
    public ICollection<ProjectSharedCompany> SharedProjects { get; set; } = new List<ProjectSharedCompany>();
    public ICollection<WorkTask> Tasks { get; set; } = new List<WorkTask>();
    public ICollection<WorkNote> Notes { get; set; } = new List<WorkNote>();
    public ICollection<TimesheetPeriod> TimesheetPeriods { get; set; } = new List<TimesheetPeriod>();
    public ICollection<MasterInvoiceItem> InvoiceItems { get; set; } = new List<MasterInvoiceItem>();
    public CompanyTimesheetConfig? TimesheetConfig { get; set; }
}
