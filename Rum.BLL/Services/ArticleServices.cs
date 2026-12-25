using Microsoft.Data.SqlClient;
using Rum.BLL.Common;
using Rum.BLL.Models;
using Rum.DAL.Entities;
using Rum.DAL.Repositories;

namespace Rum.BLL.Services;

public class ArticleServices : IArticleService
{
    private readonly IArticleRepository _articleRepo;

    private static readonly Dictionary<string, HashSet<string>> AllowedTransitions = new(StringComparer.OrdinalIgnoreCase)
    {
        [ArticleStatuses.Draft] = new(StringComparer.OrdinalIgnoreCase) { ArticleStatuses.PendingReview },
        [ArticleStatuses.PendingReview] = new(StringComparer.OrdinalIgnoreCase) { ArticleStatuses.Published, ArticleStatuses.Rejected },
        [ArticleStatuses.Rejected] = new(StringComparer.OrdinalIgnoreCase) { ArticleStatuses.Draft, ArticleStatuses.PendingReview },
        [ArticleStatuses.Published] = new(StringComparer.OrdinalIgnoreCase) { ArticleStatuses.Archived },
        [ArticleStatuses.Archived] = new(StringComparer.OrdinalIgnoreCase) { ArticleStatuses.Draft }
    };

    public ArticleServices(IArticleRepository articleRepo)
    {
        _articleRepo = articleRepo;
    }

    public async Task<PagedResult<ArticleModel>> GetAllAsync(ArticleFilter filter)
    {
        if (filter.PageNumber < 1)
            throw new ValidationException("PageNumber must be greater than or equal to 1.");

        if (filter.PageSize is < 1 or > 100)
            throw new ValidationException("PageSize must be between 1 and 100.");

        var (entities, totalCount) = await _articleRepo.GetAllAsync(filter);

        return new PagedResult<ArticleModel>
        {
            Items = entities.Select(MapToModel).ToList(),
            TotalCount = totalCount,
            PageNumber = filter.PageNumber,
            PageSize = filter.PageSize
        };
    }

    public async Task<PagedResult<ArticleModel>> GetAllPublicAsync(ArticleFilter filter)
    {
        if (filter.PageNumber < 1)
            throw new ValidationException("PageNumber must be greater than or equal to 1.");

        if (filter.PageSize is < 1 or > 100)
            throw new ValidationException("PageSize must be between 1 and 100.");

        var publicFilter = new ArticleFilter
        {
            PageNumber = filter.PageNumber,
            PageSize = filter.PageSize,
            CategoryId = filter.CategoryId,
            TagId = filter.TagId,
            SearchTerm = filter.SearchTerm,
            AuthorId = null,                     
            Status = ArticleStatuses.Published,  
            PublishedBeforeUtc = DateTime.UtcNow
        };

        var (entities, totalCount) = await _articleRepo.GetAllAsync(publicFilter);
        return new PagedResult<ArticleModel>
        {
            Items = entities.Select(MapToModel).ToList(),
            TotalCount = totalCount,
            PageNumber = filter.PageNumber,
            PageSize = filter.PageSize
        };
    }

    public async Task<ArticleModel> GetByIdAsync(int id)
    {
        if (id <= 0)
            throw new ValidationException("Article ID must be a positive integer.");

        var entity = await _articleRepo.GetByIdAsync(id);
        if (entity is null)
            throw new NotFoundException($"Article with ID {id} was not found.");

        return MapToModel(entity);
    }

    public async Task<ArticleModel> GetPublicByIdAsync(int id)
    {
        if (id <= 0)
            throw new ValidationException("Article ID must be a positive integer.");
        var entity = await _articleRepo.GetByIdAsync(id);
        if (entity is null)
            throw new NotFoundException($"Article with ID {id} was not found.");

        if (!(entity.PublishedAt <= DateTime.UtcNow && entity.Status==ArticleStatuses.Published))
        {
            throw new NotFoundException($"Article with ID {id} was not found.");
        }
        return MapToModel(entity);
    }

    public async Task<ArticleModel> CreateAsync(string title, string? summary, string body, int authorId, int categoryId, List<int>? tagIds)
    {
        ValidateArticleFields(title, summary, body, categoryId);

        if (authorId <= 0)
            throw new ValidationException("A valid AuthorId is required.");

        try
        {
            int newId = await _articleRepo.CreateAsync(
                title.Trim(),
                summary?.Trim(),
                body.Trim(),
                authorId,
                categoryId,
                tagIds ?? new List<int>());

            return await GetByIdAsync(newId);
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new ValidationException("Invalid AuthorId, CategoryId, or TagId provided.");
        }
    }

    public async Task UpdateContentAsync(int id, string title, string? summary, string body, int categoryId, List<int>? tagIds)
    {
        if (id <= 0)
            throw new ValidationException("Article ID must be a positive integer.");

        ValidateArticleFields(title, summary, body, categoryId);

        var existing = await _articleRepo.GetByIdAsync(id);
        if (existing is null)
            throw new NotFoundException($"Article with ID {id} was not found.");

        if (existing.Status.Equals(ArticleStatuses.Published, StringComparison.OrdinalIgnoreCase) ||
            existing.Status.Equals(ArticleStatuses.PendingReview, StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException($"Cannot edit article content while status is '{existing.Status}'. Revert to Draft or Rejected first.");
        }

        try
        {
            await _articleRepo.UpdateContentAsync(
                id,
                title.Trim(),
                summary?.Trim(),
                body.Trim(),
                categoryId,
                tagIds ?? new List<int>());
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new ValidationException("Invalid CategoryId or TagId provided.");
        }
    }

    public async Task UpdateStatusAsync(int id, string newStatus, int actionUserId, string? editorialNote)
    {
        if (id <= 0)
            throw new ValidationException("Article ID must be a positive integer.");

        if (string.IsNullOrWhiteSpace(newStatus))
            throw new ValidationException("NewStatus is required.");

        if (actionUserId <= 0)
            throw new ValidationException("A valid ActionUserId is required.");

        var existing = await _articleRepo.GetByIdAsync(id);
        if (existing is null)
            throw new NotFoundException($"Article with ID {id} was not found.");

        string normalizedNewStatus = newStatus.Trim();

        if (existing.Status.Equals(normalizedNewStatus, StringComparison.OrdinalIgnoreCase))
            throw new ValidationException($"Article is already in '{existing.Status}' status.");

        if (!AllowedTransitions.TryGetValue(existing.Status, out var validNextStates) ||
            !validNextStates.Contains(normalizedNewStatus))
        {
            throw new ConflictException($"Invalid status transition from '{existing.Status}' to '{normalizedNewStatus}'.");
        }

        if (normalizedNewStatus.Equals(ArticleStatuses.Rejected, StringComparison.OrdinalIgnoreCase) &&
            string.IsNullOrWhiteSpace(editorialNote))
        {
            throw new ValidationException("An EditorialNote is required when rejecting an article.");
        }

        bool setPublishedAt = normalizedNewStatus.Equals(ArticleStatuses.Published, StringComparison.OrdinalIgnoreCase);

        try
        {
            await _articleRepo.UpdateStatusAsync(
                id,
                existing.Status,
                normalizedNewStatus,
                actionUserId,
                editorialNote?.Trim(),
                setPublishedAt);
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new ValidationException("Invalid ActionUserId provided.");
        }
    }

    public async Task IncrementViewCountAsync(int id)
    {
        if (id <= 0)
            throw new ValidationException("Article ID must be a positive integer.");

        bool updated = await _articleRepo.IncrementViewCountAsync(id);
        if (!updated)
            throw new NotFoundException($"Article with ID {id} was not found.");
    }

    public async Task DeleteAsync(int id)
    {
        if (id <= 0)
            throw new ValidationException("Article ID must be a positive integer.");

        bool deleted = await _articleRepo.SoftDeleteAsync(id);
        if (!deleted)
            throw new NotFoundException($"Article with ID {id} was not found.");
    }

    private static void ValidateArticleFields(string title, string? summary, string body, int categoryId)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ValidationException("Article title is required.");

        if (title.Trim().Length > 250)
            throw new ValidationException("Article title cannot exceed 250 characters.");

        if (summary is not null && summary.Trim().Length > 500)
            throw new ValidationException("Article summary cannot exceed 500 characters.");

        if (string.IsNullOrWhiteSpace(body))
            throw new ValidationException("Article body is required.");

        if (categoryId <= 0)
            throw new ValidationException("A valid CategoryId is required.");
    }

    private static ArticleModel MapToModel(Article entity) => new()
    {
        ArticleId = entity.ArticleId,
        Title = entity.Title,
        Summary = entity.Summary,
        Body = entity.Body,
        Status = entity.Status,
        AuthorId = entity.AuthorId,
        AuthorName = entity.AuthorName,
        CategoryId = entity.CategoryId,
        CategoryName = entity.CategoryName,
        CoverImageUrl = entity.CoverImageUrl,
        ViewCount = entity.ViewCount,
        CreatedAt = entity.CreatedAt,
        UpdatedAt = entity.UpdatedAt,
        PublishedAt = entity.PublishedAt,
        Tags = entity.Tags.Select(t => new ArticleTagModel
        {
            TagId = t.TagId,
            Name = t.Name
        }).ToList(),
        AuditLogs = entity.AuditLogs.Select(a => new ArticleAuditLogModel
        {
            AuditLogId = a.AuditLogId,
            OldStatus = a.OldStatus,
            NewStatus = a.NewStatus,
            ActionUserId = a.ActionUserId,
            ActionUserName = a.ActionUserName,
            EditorialNote = a.EditorialNote,
            ChangedAt = a.ChangedAt
        }).ToList()
    };
}