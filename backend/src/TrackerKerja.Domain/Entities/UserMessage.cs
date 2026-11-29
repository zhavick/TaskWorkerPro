using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TrackerKerja.Domain.Entities;

public class UserMessage
{
    public int Id { get; set; }

    [Required]
    [MaxLength(450)]
    public string SenderId { get; set; } = string.Empty;

    [Required]
    [MaxLength(450)]
    public string ReceiverId { get; set; } = string.Empty;

    public int? SenderCompanyId { get; set; }

    public int? ReceiverCompanyId { get; set; }

    [Required]
    [MaxLength(250)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? AttachmentUrl { get; set; }

    [MaxLength(250)]
    public string? AttachmentFileName { get; set; }

    public long? AttachmentFileSize { get; set; }

    [MaxLength(100)]
    public string? AttachmentContentType { get; set; }

    public bool IsRead { get; set; } = false;

    public DateTimeOffset? ReadAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(SenderId))]
    public AppUser? Sender { get; set; }

    [ForeignKey(nameof(ReceiverId))]
    public AppUser? Receiver { get; set; }

    [ForeignKey(nameof(SenderCompanyId))]
    public Company? SenderCompany { get; set; }

    [ForeignKey(nameof(ReceiverCompanyId))]
    public Company? ReceiverCompany { get; set; }
}
