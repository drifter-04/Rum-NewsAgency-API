namespace Rum.DAL.Entities;

public class Article
{
    public int ArticleId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string Body { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft";
    public int AuthorId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public bool IsDeleted { get; set; }
    public int ViewCount { get; set; }
    public string? CoverImageUrl { get; set; }

    public List<ArticleTag> Tags { get; set; } = new();
    public List<ArticleAuditLog> AuditLogs { get; set; } = new();
}