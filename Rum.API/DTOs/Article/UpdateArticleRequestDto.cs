namespace Rum.API.DTOs.Article;

public class UpdateArticleRequestDto
{
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string Body { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public List<int> TagIds { get; set; } = new();
}