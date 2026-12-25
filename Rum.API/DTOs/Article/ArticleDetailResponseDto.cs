namespace Rum.API.DTOs.Article;

public class ArticleDetailResponseDto : ArticleSummaryResponseDto
{
    public string Body { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public List<ArticleTagResponseDto> Tags { get; set; } = new();
    public List<ArticleAuditLogResponseDto> AuditLogs { get; set; } = new();
}

//i think that the folowing code is redundunt i will check later 12/2026
public class ArticleTagResponseDto
{
    public int TagId { get; set; }
    public string Name { get; set; } = string.Empty;
}
//i think that the folowing code is not for now but when we do dto  for the ArticleAuditLogResponse it will be redundunt i will check later 12/2026
public class ArticleAuditLogResponseDto
{
    public int AuditLogId { get; set; }
    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public int ActionUserId { get; set; }
    public string ActionUserName { get; set; } = string.Empty;
    public string? EditorialNote { get; set; }
    public DateTime ChangedAt { get; set; }
}