namespace Rum.BLL.Models
{
    public class ArticleStatusUpdateModel
    {
        public int ArticleId { get; set; }
        public string TargetStatus { get; set; }
        public int ActionUserId { get; set; }
        public string EditorialNote { get; set; }

    }
}