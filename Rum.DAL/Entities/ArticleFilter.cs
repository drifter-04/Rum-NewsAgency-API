namespace Rum.DAL.Entities;

public class ArticleFilter
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int? CategoryId { get; set; }
    public int? TagId { get; set; }
    public int? AuthorId { get; set; }
    public string? Status { get; set; }
    public string? SearchTerm { get; set; }

    public DateTime? PublishedBeforeUtc { get; set; }
}