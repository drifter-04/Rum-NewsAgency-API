using Rum.BLL.Models;
using Rum.DAL.Entities;

namespace Rum.BLL.Services;

public interface IArticleService
{
    Task<PagedResult<ArticleModel>> GetAllAsync(ArticleFilter filter);
    Task<PagedResult<ArticleModel>> GetAllPublicAsync(ArticleFilter filter);
    Task<ArticleModel> GetByIdAsync(int id);
    Task<ArticleModel> GetPublicByIdAsync(int id);
    Task<ArticleModel> CreateAsync(string title, string? summary, string body, int authorId, int categoryId, List<int>? tagIds);
    Task UpdateContentAsync(int id, string title, string? summary, string body, int categoryId, List<int>? tagIds);
    Task UpdateStatusAsync(int id, string newStatus, int actionUserId, string? editorialNote);
    Task IncrementViewCountAsync(int id);
    Task DeleteAsync(int id);
}