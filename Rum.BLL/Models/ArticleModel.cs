namespace Rum.BLL.Models;

public class ArticleModel
{
    public int ArticleId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string Body { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int AuthorId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? CoverImageUrl { get; set; }
    public int ViewCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }

    public List<ArticleTagModel> Tags { get; set; } = new();
    public List<ArticleAuditLogModel> AuditLogs { get; set; } = new();
}

public class ArticleTagModel
{
    public int TagId { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class ArticleAuditLogModel
{
    public int AuditLogId { get; set; }
    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public int ActionUserId { get; set; }
    public string ActionUserName { get; set; } = string.Empty;
    public string? EditorialNote { get; set; }
    public DateTime ChangedAt { get; set; }
}