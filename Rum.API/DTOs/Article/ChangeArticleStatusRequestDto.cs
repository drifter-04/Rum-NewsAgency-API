namespace Rum.API.DTOs.Article;

public class ChangeArticleStatusRequestDto
{
    public string NewStatus { get; set; } = string.Empty;
    public int ActionUserId { get; set; }
    public string? EditorialNote { get; set; }
}