using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TrackerKerja.Domain.Entities;

public enum IssueStatus
{
    Open = 0,
    InProgress = 1,
    Resolved = 2,
    Closed = 3
}

public enum IssuePriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}

public class IssueTicket
{
    public int Id { get; set; }
    
    [Required]
    [MaxLength(50)]
    public string TicketCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public IssueStatus Status { get; set; } = IssueStatus.Open;
    public IssuePriority Priority { get; set; } = IssuePriority.Medium;

    [MaxLength(100)]
    public string? Category { get; set; } // Bug, Feature Request, Incident, Technical Debt, etc.

    public int CompanyId { get; set; }
    public int? ProjectId { get; set; }

    [MaxLength(450)]
    public string? ReportedByUserId { get; set; }

    [MaxLength(450)]
    public string? AssignedToUserId { get; set; }

    public DateTimeOffset? ResolvedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    public Company? Company { get; set; }
    public Project? Project { get; set; }
    public AppUser? ReportedByUser { get; set; }
    public AppUser? AssignedToUser { get; set; }
    public ICollection<IssueTicketComment> Comments { get; set; } = new List<IssueTicketComment>();
}

public class IssueTicketComment
{
    public int Id { get; set; }
    public int TicketId { get; set; }

    [Required]
    [MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    [Required]
    public string Message { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    public IssueTicket? Ticket { get; set; }
    public AppUser? User { get; set; }
}

public enum InvoiceStatus
{
    Draft = 0,
    Sent = 1,
    Paid = 2,
    Overdue = 3,
    Cancelled = 4
}

public class Invoice
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string InvoiceNumber { get; set; } = string.Empty;

    public int CompanyId { get; set; }
    public int? ProjectId { get; set; }
    public int? ClientId { get; set; }

    [Required]
    [MaxLength(255)]
    public string ClientName { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? ClientEmail { get; set; }

    public string? ClientAddress { get; set; }

    public DateTimeOffset IssueDate { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset DueDate { get; set; } = DateTimeOffset.UtcNow.AddDays(30);

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;

    [Column(TypeName = "decimal(5,2)")]
    public decimal TaxRatePercent { get; set; } = 11.00m; // Default PPN 11%

    [Column(TypeName = "decimal(18,2)")]
    public decimal DiscountAmount { get; set; } = 0.00m;

    [Column(TypeName = "decimal(18,2)")]
    public decimal SubTotal { get; set; } = 0.00m;

    [Column(TypeName = "decimal(18,2)")]
    public decimal TaxAmount { get; set; } = 0.00m;

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAmount { get; set; } = 0.00m;

    [Column(TypeName = "decimal(18,2)")]
    public decimal PaidAmount { get; set; } = 0.00m;

    [Column(TypeName = "decimal(18,2)")]
    public decimal ShortfallAmount { get; set; } = 0.00m;

    public string? Notes { get; set; }

    [MaxLength(450)]
    public string? CreatedByUserId { get; set; }

    public DateTimeOffset? PaidAt { get; set; }

    [MaxLength(50)]
    public string? PaymentMethod { get; set; }

    [MaxLength(500)]
    public string? PaymentProofUrl { get; set; }

    public string? PaymentNotes { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    public Company? Company { get; set; }
    public Project? Project { get; set; }
    public Client? Client { get; set; }
    public AppUser? CreatedByUser { get; set; }
    public ICollection<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();
    public ICollection<InvoicePayment> Payments { get; set; } = new List<InvoicePayment>();
}

public class InvoicePayment
{
    public int Id { get; set; }
    public int? InvoiceId { get; set; }
    public int? ClientId { get; set; }

    [Required]
    [MaxLength(255)]
    public string ClientName { get; set; } = string.Empty;

    public int CompanyId { get; set; }
    public DateTimeOffset PaymentDate { get; set; } = DateTimeOffset.UtcNow;

    [Required]
    [MaxLength(50)]
    public string PaymentMethod { get; set; } = "CASH"; // CASH, BANK TRANSFER, CREDIT, OTHERS

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; } = 0.00m;

    [MaxLength(1500)]
    public string? Notes { get; set; }

    [MaxLength(500)]
    public string? PaymentProofUrl { get; set; }

    [MaxLength(450)]
    public string? CreatedByUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    public Invoice? Invoice { get; set; }
    public Client? Client { get; set; }
    public Company? Company { get; set; }
    public AppUser? CreatedByUser { get; set; }
}

public class InvoiceItem
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }

    [Required]
    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Quantity { get; set; } = 1.00m;

    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPrice { get; set; } = 0.00m;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; } = 0.00m;

    // Navigation property
    public Invoice? Invoice { get; set; }
}

public class CompanyDocument
{
    public int Id { get; set; }

    [Required]
    [MaxLength(255)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Required]
    [MaxLength(255)]
    public string FileName { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string FileStoragePath { get; set; } = string.Empty;

    public long FileSize { get; set; } = 0;

    [MaxLength(100)]
    public string ContentType { get; set; } = "application/octet-stream";

    [MaxLength(100)]
    public string Category { get; set; } = "Umum"; // SOP, Kontrak, Laporan, Desain, Legal, Umum

    public int CompanyId { get; set; }
    public int? ProjectId { get; set; }

    [MaxLength(450)]
    public string? UploadedByUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    public Company? Company { get; set; }
    public Project? Project { get; set; }
    public AppUser? UploadedByUser { get; set; }
}

public class TaskDependency
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int? ProjectId { get; set; }
    public int PredecessorTaskId { get; set; }
    public int SuccessorTaskId { get; set; }

    [Required]
    [MaxLength(40)]
    public string DependencyType { get; set; } = "FinishToStart"; // FinishToStart, StartToStart, FinishToFinish, Blocker

    public int LagDays { get; set; } = 0;

    [MaxLength(500)]
    public string? Notes { get; set; }

    [MaxLength(450)]
    public string? CreatedByUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    public Company? Company { get; set; }
    public Project? Project { get; set; }
    public WorkTask? PredecessorTask { get; set; }
    public WorkTask? SuccessorTask { get; set; }
    public AppUser? CreatedByUser { get; set; }
}

public enum SignOffStatus
{
    Draft = 0,
    PendingClientApproval = 1,
    RevisionRequested = 2,
    Approved = 3,
    Rejected = 4
}

public class DeliverableSignOff
{
    public int Id { get; set; }

    [Required]
    [MaxLength(60)]
    public string DocumentNumber { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string SignOffType { get; set; } = "UAT & BAST"; // UAT, Milestone, BAST, UAT & BAST

    [MaxLength(150)]
    public string? MilestoneName { get; set; }

    public string? Description { get; set; }

    public string? DeliverableItemsJson { get; set; }

    [MaxLength(500)]
    public string? AttachmentUrl { get; set; }

    public SignOffStatus Status { get; set; } = SignOffStatus.Draft;

    public int CompanyId { get; set; }
    public int? ProjectId { get; set; }
    public int? ClientCompanyId { get; set; }

    [Required]
    [MaxLength(255)]
    public string ClientName { get; set; } = string.Empty;

    [MaxLength(150)]
    public string? ClientRepresentativeName { get; set; }

    [MaxLength(150)]
    public string? ClientRepresentativeTitle { get; set; }

    [MaxLength(450)]
    public string? SubmittedByUserId { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }

    [MaxLength(450)]
    public string? ReviewedByUserId { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }

    public string? DecisionNotes { get; set; }

    [MaxLength(128)]
    public string? DigitalSignatureHash { get; set; }

    public int RevisionCount { get; set; } = 0;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    public Company? Company { get; set; }
    public Project? Project { get; set; }
    public Company? ClientCompany { get; set; }
    public AppUser? SubmittedByUser { get; set; }
    public AppUser? ReviewedByUser { get; set; }
    public ICollection<DeliverableSignOffHistory> Histories { get; set; } = new List<DeliverableSignOffHistory>();
}

public class DeliverableSignOffHistory
{
    public int Id { get; set; }
    public int SignOffId { get; set; }

    [MaxLength(450)]
    public string? ActorUserId { get; set; }

    [Required]
    [MaxLength(150)]
    public string ActorName { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Action { get; set; } = "Created"; // Created, Submitted, Approved, RevisionRequested, Rejected, Resubmitted

    public string? Notes { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    public DeliverableSignOff? SignOff { get; set; }
    public AppUser? ActorUser { get; set; }
}

