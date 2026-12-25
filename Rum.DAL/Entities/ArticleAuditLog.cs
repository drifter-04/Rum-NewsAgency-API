namespace Rum.DAL.Entities;

public class ArticleAuditLog
{
    public int AuditLogId { get; set; }
    public int ArticleId { get; set; }
    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public int ActionUserId { get; set; }
    public string ActionUserName { get; set; } = string.Empty;
    public string? EditorialNote { get; set; }
    public DateTime ChangedAt { get; set; }
}