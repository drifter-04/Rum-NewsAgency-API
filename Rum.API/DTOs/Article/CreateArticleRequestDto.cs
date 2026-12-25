namespace Rum.API.DTOs.Article;

public class CreateArticleRequestDto
{
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string Body { get; set; } = string.Empty;
    public int AuthorId { get; set; }
    public int CategoryId { get; set; }
    public List<int> TagIds { get; set; } = new();
}