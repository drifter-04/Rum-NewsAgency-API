namespace Rum.API.DTOs.Article
{
    public class PublicArticleSummaryResponseDto
    {
     
        public string Title { get; set; } = string.Empty;
        public string? Summary { get; set; }
    
   
        public string AuthorName { get; set; } = string.Empty;
       
        public string CategoryName { get; set; } = string.Empty;
        public string? CoverImageUrl { get; set; }
        public int ViewCount { get; set; }
  
        public DateTime? PublishedAt { get; set; }
    }
}
