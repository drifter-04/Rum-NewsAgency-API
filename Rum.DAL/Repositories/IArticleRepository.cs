using Rum.DAL.Entities;

namespace Rum.DAL.Repositories;

public interface IArticleRepository
{
    Task<(List<Article> Items, int TotalCount)> GetAllAsync(ArticleFilter filter);
    Task<Article?> GetByIdAsync(int id);
    Task<int> CreateAsync(string title, string? summary, string body, int authorId, int categoryId, List<int> tagIds);
    Task UpdateContentAsync(int id, string title, string? summary, string body, int categoryId, List<int> tagIds);
    Task UpdateStatusAsync(int id, string? oldStatus, string newStatus, int actionUserId, string? editorialNote, bool setPublishedAt);
    Task<bool> IncrementViewCountAsync(int id);
    Task<bool> SoftDeleteAsync(int id);
}