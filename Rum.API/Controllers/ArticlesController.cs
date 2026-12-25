using Microsoft.AspNetCore.Mvc;
using Rum.API.DTOs.Article;
using Rum.BLL.Models;
using Rum.BLL.Services;
using Rum.DAL.Entities;

namespace Rum.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ArticlesController : ControllerBase
{
    private readonly IArticleService _articleService;

    public ArticlesController(IArticleService articleService)
    {
        _articleService = articleService;
    }

    [HttpGet("editorial")]
    [ProducesResponseType(typeof(PagedResult<ArticleSummaryResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll([FromQuery] ArticleQueryParameters query)
    {
        var filter = new ArticleFilter
        {
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            CategoryId = query.CategoryId,
            TagId = query.TagId,
            AuthorId = query.AuthorId,
            Status = query.Status,
            SearchTerm = query.SearchTerm
        };

        var pagedModels = await _articleService.GetAllAsync(filter);

        var response = new PagedResult<ArticleSummaryResponseDto>
        {
            TotalCount = pagedModels.TotalCount,
            PageNumber = pagedModels.PageNumber,
            PageSize = pagedModels.PageSize,
            Items = pagedModels.Items.Select(MapToSummaryDto).ToList()
        };

        return Ok(response);
    }

    [HttpGet("Public")]
    [ProducesResponseType(typeof(PagedResult<PublicArticleSummaryResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetPublicAll([FromQuery] ArticleQueryParameters query)
    {
        var filter = new ArticleFilter
        {
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,                                
            CategoryId = query.CategoryId,
            TagId = query.TagId,
            AuthorId = query.AuthorId,
            Status = query.Status,
            SearchTerm = query.SearchTerm
        };

        var pagedModels = await _articleService.GetAllPublicAsync(filter);

        var response = new PagedResult<PublicArticleSummaryResponseDto>
        {
            TotalCount = pagedModels.TotalCount,
            PageNumber = pagedModels.PageNumber,
            PageSize = pagedModels.PageSize,
            Items = pagedModels.Items.Select(MapToPublicSummaryDto).ToList()
        };

        return Ok(response);
    }

    [HttpGet("{id:int}/editorial")]
    [ProducesResponseType(typeof(ArticleDetailResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var model = await _articleService.GetByIdAsync(id);
        return Ok(MapToDetailDto(model));
    }

    [HttpGet("{id:int}/public")]
    [ProducesResponseType(typeof(PublicArticleDetailResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPublicById(int id)
    {
        var model = await _articleService.GetPublicByIdAsync(id);
        return Ok(MapToPublicDetailDto(model));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ArticleDetailResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateArticleRequestDto request)
    {
        var created = await _articleService.CreateAsync(
            request.Title,
            request.Summary,
            request.Body,
            request.AuthorId,
            request.CategoryId,
            request.TagIds);

        var dto = MapToDetailDto(created);
        return CreatedAtAction(nameof(GetById), new { id = dto.ArticleId }, dto);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateArticleRequestDto request)
    {
        await _articleService.UpdateContentAsync(
            id,
            request.Title,
            request.Summary,
            request.Body,
            request.CategoryId,
            request.TagIds);

        return NoContent();
    }

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] ChangeArticleStatusRequestDto request)
    {
        await _articleService.UpdateStatusAsync(
            id,
            request.NewStatus,
            request.ActionUserId,
            request.EditorialNote);

        return NoContent();
    }

    [HttpPost("{id:int}/views")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> IncrementViews(int id)
    {
        await _articleService.IncrementViewCountAsync(id);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        await _articleService.DeleteAsync(id);
        return NoContent();
    }

    private static PublicArticleSummaryResponseDto MapToPublicSummaryDto(ArticleModel model) => new()
    {
       
        Title = model.Title,
        Summary = model.Summary,

        AuthorName = model.AuthorName,
        CategoryName = model.CategoryName,
        CoverImageUrl = model.CoverImageUrl,
        ViewCount = model.ViewCount,
      
        PublishedAt = model.PublishedAt
    };

    private static ArticleDetailResponseDto MapToDetailDto(ArticleModel model) => new()
    {
        ArticleId = model.ArticleId,
        Title = model.Title,
        Summary = model.Summary,
        Body = model.Body,
        Status = model.Status,
        AuthorId = model.AuthorId,
        AuthorName = model.AuthorName,
        CategoryId = model.CategoryId,
        CategoryName = model.CategoryName,
        CoverImageUrl = model.CoverImageUrl,
        ViewCount = model.ViewCount,
        CreatedAt = model.CreatedAt,
        UpdatedAt = model.UpdatedAt,
        PublishedAt = model.PublishedAt,
        Tags = model.Tags.Select(t => new ArticleTagResponseDto
        {
            TagId = t.TagId,
            Name = t.Name
        }).ToList(),
        AuditLogs = model.AuditLogs.Select(a => new ArticleAuditLogResponseDto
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

    private static ArticleSummaryResponseDto MapToSummaryDto(ArticleModel model) => new()
    {
        ArticleId = model.ArticleId,
        Title = model.Title,
        Summary = model.Summary,
        Status = model.Status,
        AuthorId = model.AuthorId,
        AuthorName = model.AuthorName,
        CategoryId = model.CategoryId,
        CategoryName = model.CategoryName,
        CoverImageUrl = model.CoverImageUrl,
        ViewCount = model.ViewCount,
        CreatedAt = model.CreatedAt,
        PublishedAt = model.PublishedAt
    };

    private static PublicArticleDetailResponseDto MapToPublicDetailDto(ArticleModel model) => new()
    {
      
        Title = model.Title,
        Summary = model.Summary,
        Body = model.Body,

      
        AuthorName = model.AuthorName,
       
        CategoryName = model.CategoryName,
        CoverImageUrl = model.CoverImageUrl,
        ViewCount = model.ViewCount,
       
        UpdatedAt = model.UpdatedAt,
        PublishedAt = model.PublishedAt,
        Tags = model.Tags.Select(t => new PublicArticleTagResponseDto
        {
            TagId = t.TagId,
            Name = t.Name
        }).ToList()
    };
}