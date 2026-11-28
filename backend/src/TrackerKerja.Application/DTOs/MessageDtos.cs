namespace TrackerKerja.Application.DTOs;

public record UserMessageDto(
    int Id,
    string SenderId,
    string SenderName,
    string? SenderAvatarColor,
    string? SenderProfilePictureUrl,
    string? SenderJobTitle,
    int? SenderCompanyId,
    string? SenderCompanyName,
    string ReceiverId,
    string ReceiverName,
    string? ReceiverAvatarColor,
    string? ReceiverProfilePictureUrl,
    string? ReceiverJobTitle,
    int? ReceiverCompanyId,
    string? ReceiverCompanyName,
    string Subject,
    string Content,
    string? AttachmentUrl,
    string? AttachmentFileName,
    long? AttachmentFileSize,
    string? AttachmentContentType,
    bool IsRead,
    DateTimeOffset? ReadAt,
    DateTimeOffset CreatedAt,
    bool IsMine
);

public class SendUserMessageRequest
{
    public string ReceiverId { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

public record MessageContactDto(
    string Id,
    string FullName,
    string Email,
    string? JobTitle,
    string? AvatarColor,
    string? ProfilePictureUrl,
    int? CompanyId,
    string? CompanyName,
    bool IsSameCompany,
    int UnreadCount,
    DateTimeOffset? LastMessageAt,
    string? RelationshipLabel = null
);

public record MessageConversationSummaryDto(
    string ContactId,
    string ContactName,
    string? ContactAvatarColor,
    string? ContactProfilePictureUrl,
    string? ContactJobTitle,
    int? ContactCompanyId,
    string? ContactCompanyName,
    bool IsSameCompany,
    int UnreadCount,
    string LastSubject,
    string LastMessageSnippet,
    DateTimeOffset LastMessageAt,
    bool LastMessageIsMine,
    string? RelationshipLabel = null
);
