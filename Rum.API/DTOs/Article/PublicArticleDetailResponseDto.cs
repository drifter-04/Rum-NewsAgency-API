namespace Rum.API.DTOs.Article
{
    public class PublicArticleDetailResponseDto : PublicArticleSummaryResponseDto
    {
        public string Body { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }
        public List<PublicArticleTagResponseDto> Tags { get; set; } = new();
    }
    //i think that the folowing code is redundunt i will check later 12/2026
    public class PublicArticleTagResponseDto
    {
        public int TagId { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
