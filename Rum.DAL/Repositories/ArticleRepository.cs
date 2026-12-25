using Microsoft.Data.SqlClient;
//using Microsoft.Extensions.Configuration;
using Rum.DAL.Common;
using Rum.DAL.Entities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace Rum.DAL.Repositories;

public class ArticleRepository : IArticleRepository
{
    private readonly IDbConnectionFactory _connectionString;
    public ArticleRepository(IDbConnectionFactory connctionstring)
    {
        _connectionString = connctionstring;
    }

    public async Task<(List<Article> Items, int TotalCount)> GetAllAsync(ArticleFilter filter)
    {
        var items = new List<Article>();
        int totalCount = 0;

        var whereBuilder = new StringBuilder("WHERE a.IsDeleted = 0");
        var parameters = new List<SqlParameter>();

        if (filter.CategoryId.HasValue)
        {
            whereBuilder.Append(" AND a.CategoryId = @CategoryId");
            parameters.Add(new SqlParameter("@CategoryId", SqlDbType.Int) { Value = filter.CategoryId.Value });
        }

        if (filter.AuthorId.HasValue)
        {
            whereBuilder.Append(" AND a.AuthorId = @AuthorId");
            parameters.Add(new SqlParameter("@AuthorId", SqlDbType.Int) { Value = filter.AuthorId.Value });
        }

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            whereBuilder.Append(" AND a.Status = @Status");
            parameters.Add(new SqlParameter("@Status", SqlDbType.NVarChar, 30) { Value = filter.Status.Trim() });
        }

        if (filter.TagId.HasValue)
        {
            whereBuilder.Append(" AND EXISTS (SELECT 1 FROM ArticleTags atg WHERE atg.ArticleId = a.ArticleId AND atg.TagId = @TagId)");
            parameters.Add(new SqlParameter("@TagId", SqlDbType.Int) { Value = filter.TagId.Value });
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            whereBuilder.Append(" AND (a.Title LIKE @SearchTerm OR a.Summary LIKE @SearchTerm)");
            parameters.Add(new SqlParameter("@SearchTerm", SqlDbType.NVarChar, 250) { Value = $"%{filter.SearchTerm.Trim()}%" });
        }

        if (filter.PublishedBeforeUtc.HasValue)
        {
            whereBuilder.Append(" AND a.PublishedAt IS NOT NULL AND a.PublishedAt <= @PublishedBeforeUtc");
            parameters.Add(new SqlParameter("@PublishedBeforeUtc", SqlDbType.DateTime2) { Value = filter.PublishedBeforeUtc.Value });
        }

        string orderBy = filter.PublishedBeforeUtc.HasValue
            ? "ORDER BY a.PublishedAt DESC, a.ArticleId DESC"
            : "ORDER BY a.CreatedAt DESC, a.ArticleId DESC";

        string sql = $@"
        SELECT COUNT(1)
        FROM Articles a
        {whereBuilder};

        SELECT 
            a.ArticleId, a.Title, a.Summary, a.Status,
            a.AuthorId, u.FullName AS AuthorName,
            a.CategoryId, c.Name AS CategoryName,
            a.CreatedAt, a.UpdatedAt, a.PublishedAt,
            ISNULL(m.ViewCount, 0) AS ViewCount,
            (SELECT TOP 1 FilePath FROM Media med WHERE med.ArticleId = a.ArticleId AND med.IsCover = 1) AS CoverImageUrl
        FROM Articles a
        INNER JOIN Users u ON a.AuthorId = u.UserId
        INNER JOIN Categories c ON a.CategoryId = c.CategoryId
        LEFT JOIN ArticleMetrics m ON a.ArticleId = m.ArticleId
        {whereBuilder}
        {orderBy}
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

        using var conn = (SqlConnection)_connectionString.CreateConnection();
        using var cmd = new SqlCommand(sql, conn);

        foreach (var param in parameters)
        {
            var copy = param.Size > 0
                ? new SqlParameter(param.ParameterName, param.SqlDbType, param.Size) { Value = param.Value }
                : new SqlParameter(param.ParameterName, param.SqlDbType) { Value = param.Value };

            cmd.Parameters.Add(copy);
        }

        int offset = (filter.PageNumber - 1) * filter.PageSize;
        cmd.Parameters.Add(new SqlParameter("@Offset", SqlDbType.Int) { Value = offset });
        cmd.Parameters.Add(new SqlParameter("@PageSize", SqlDbType.Int) { Value = filter.PageSize });

        await conn.OpenAsync();
        using var reader = await cmd.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            totalCount = reader.GetInt32(0);
        }

        if (await reader.NextResultAsync())
        {
            while (await reader.ReadAsync())
            {
                items.Add(new Article
                {
                    ArticleId = reader.GetInt32(reader.GetOrdinal("ArticleId")),
                    Title = reader.GetString(reader.GetOrdinal("Title")),
                    Summary = reader.IsDBNull(reader.GetOrdinal("Summary")) ? null : reader.GetString(reader.GetOrdinal("Summary")),
                    Status = reader.GetString(reader.GetOrdinal("Status")),
                    AuthorId = reader.GetInt32(reader.GetOrdinal("AuthorId")),
                    AuthorName = reader.GetString(reader.GetOrdinal("AuthorName")),
                    CategoryId = reader.GetInt32(reader.GetOrdinal("CategoryId")),
                    CategoryName = reader.GetString(reader.GetOrdinal("CategoryName")),
                    CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
                    UpdatedAt = reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")),
                    PublishedAt = reader.IsDBNull(reader.GetOrdinal("PublishedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("PublishedAt")),
                    ViewCount = reader.GetInt32(reader.GetOrdinal("ViewCount")),
                    CoverImageUrl = reader.IsDBNull(reader.GetOrdinal("CoverImageUrl")) ? null : reader.GetString(reader.GetOrdinal("CoverImageUrl"))
                });
            }
        }

        return (items, totalCount);
    }

    public async Task<Article?> GetByIdAsync(int id)
    {
        const string sql = @"
            SELECT 
                a.ArticleId, a.Title, a.Summary, a.Body, a.Status,
                a.AuthorId, u.FullName AS AuthorName,
                a.CategoryId, c.Name AS CategoryName,
                a.CreatedAt, a.UpdatedAt, a.PublishedAt,
                ISNULL(m.ViewCount, 0) AS ViewCount,
                (SELECT TOP 1 FilePath FROM Media med WHERE med.ArticleId = a.ArticleId AND med.IsCover = 1) AS CoverImageUrl
            FROM Articles a
            INNER JOIN Users u ON a.AuthorId = u.UserId
            INNER JOIN Categories c ON a.CategoryId = c.CategoryId
            LEFT JOIN ArticleMetrics m ON a.ArticleId = m.ArticleId
            WHERE a.ArticleId = @ArticleId AND a.IsDeleted = 0;

            SELECT t.TagId, t.Name
            FROM ArticleTags atg
            INNER JOIN Tags t ON atg.TagId = t.TagId
            WHERE atg.ArticleId = @ArticleId;

            SELECT 
            al.LogId AS AuditLogId, 
             al.ArticleId, 
            al.OldStatus, 
            al.NewStatus,
            al.ActionUserId, 
            u.FullName AS ActionUserName,
            al.EditorialNote, 
            al.ChangedAt
            FROM ArticleAuditLogs al
            INNER JOIN Users u ON al.ActionUserId = u.UserId
            WHERE al.ArticleId = @ArticleId
            ORDER BY al.ChangedAt DESC;";

        using var conn = (SqlConnection)_connectionString.CreateConnection();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add(new SqlParameter("@ArticleId", SqlDbType.Int) { Value = id });

        await conn.OpenAsync();
        using var reader = await cmd.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
            return null;

        var article = new Article
        {
            ArticleId = reader.GetInt32(reader.GetOrdinal("ArticleId")),
            Title = reader.GetString(reader.GetOrdinal("Title")),
            Summary = reader.IsDBNull(reader.GetOrdinal("Summary")) ? null : reader.GetString(reader.GetOrdinal("Summary")),
            Body = reader.GetString(reader.GetOrdinal("Body")),
            Status = reader.GetString(reader.GetOrdinal("Status")),
            AuthorId = reader.GetInt32(reader.GetOrdinal("AuthorId")),
            AuthorName = reader.GetString(reader.GetOrdinal("AuthorName")),
            CategoryId = reader.GetInt32(reader.GetOrdinal("CategoryId")),
            CategoryName = reader.GetString(reader.GetOrdinal("CategoryName")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            UpdatedAt = reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")),
            PublishedAt = reader.IsDBNull(reader.GetOrdinal("PublishedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("PublishedAt")),
            ViewCount = reader.GetInt32(reader.GetOrdinal("ViewCount")),
            CoverImageUrl = reader.IsDBNull(reader.GetOrdinal("CoverImageUrl")) ? null : reader.GetString(reader.GetOrdinal("CoverImageUrl"))
        };

        if (await reader.NextResultAsync())
        {
            while (await reader.ReadAsync())
            {
                article.Tags.Add(new ArticleTag
                {
                    TagId = reader.GetInt32(0),
                    Name = reader.GetString(1)
                });
            }
        }

        if (await reader.NextResultAsync())
        {
            while (await reader.ReadAsync())
            {
                article.AuditLogs.Add(new ArticleAuditLog
                {
                    AuditLogId = reader.GetInt32(0),
                    ArticleId = reader.GetInt32(1),
                    OldStatus = reader.IsDBNull(2) ? null : reader.GetString(2),
                    NewStatus = reader.GetString(3),
                    ActionUserId = reader.GetInt32(4),
                    ActionUserName = reader.GetString(5),
                    EditorialNote = reader.IsDBNull(6) ? null : reader.GetString(6),
                    ChangedAt = reader.GetDateTime(7)
                });
            }
        }

        return article;
    }

    public async Task<int> CreateAsync(string title, string? summary, string body, int authorId, int categoryId, List<int> tagIds)
    {
        using var conn = (SqlConnection)_connectionString.CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();

        try
        {
            const string insertArticleSql = @"
                INSERT INTO Articles (Title, Summary, Body, Status, AuthorId, CategoryId, CreatedAt, IsDeleted)
                OUTPUT INSERTED.ArticleId
                VALUES (@Title, @Summary, @Body, 'Draft', @AuthorId, @CategoryId, GETUTCDATE(), 0);";

            int newArticleId;
            using (var cmd = new SqlCommand(insertArticleSql, conn, tx))
            {
                cmd.Parameters.Add(new SqlParameter("@Title", SqlDbType.NVarChar, 250) { Value = title });
                cmd.Parameters.Add(new SqlParameter("@Summary", SqlDbType.NVarChar, 500) { Value = (object?)summary ?? DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@Body", SqlDbType.NVarChar, -1) { Value = body });
                cmd.Parameters.Add(new SqlParameter("@AuthorId", SqlDbType.Int) { Value = authorId });
                cmd.Parameters.Add(new SqlParameter("@CategoryId", SqlDbType.Int) { Value = categoryId });

                newArticleId = (int)(await cmd.ExecuteScalarAsync())!;
            }

            const string insertMetricsSql = @"
                INSERT INTO ArticleMetrics (ArticleId, ViewCount)
                VALUES (@ArticleId, 0);";

            using (var cmd = new SqlCommand(insertMetricsSql, conn, tx))
            {
                cmd.Parameters.Add(new SqlParameter("@ArticleId", SqlDbType.Int) { Value = newArticleId });
                await cmd.ExecuteNonQueryAsync();
            }

            if (tagIds.Count > 0)
            {
                const string insertTagSql = @"
                    INSERT INTO ArticleTags (ArticleId, TagId)
                    VALUES (@ArticleId, @TagId);";

                foreach (var tagId in tagIds.Distinct())
                {
                    using var cmd = new SqlCommand(insertTagSql, conn, tx);
                    cmd.Parameters.Add(new SqlParameter("@ArticleId", SqlDbType.Int) { Value = newArticleId });
                    cmd.Parameters.Add(new SqlParameter("@TagId", SqlDbType.Int) { Value = tagId });
                    await cmd.ExecuteNonQueryAsync();
                }
            }

            const string insertAuditSql = @"
                INSERT INTO ArticleAuditLogs (ArticleId, OldStatus, NewStatus, ActionUserId, EditorialNote, ChangedAt)
                VALUES (@ArticleId, NULL, 'Draft', @ActionUserId, 'Initial draft created.', GETUTCDATE());";

            using (var cmd = new SqlCommand(insertAuditSql, conn, tx))
            {
                cmd.Parameters.Add(new SqlParameter("@ArticleId", SqlDbType.Int) { Value = newArticleId });
                cmd.Parameters.Add(new SqlParameter("@ActionUserId", SqlDbType.Int) { Value = authorId });
                await cmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
            return newArticleId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task UpdateContentAsync(int id, string title, string? summary, string body, int categoryId, List<int> tagIds)
    {
        using var conn = (SqlConnection)_connectionString.CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();

        try
        {
            const string updateSql = @"
                UPDATE Articles
                SET Title = @Title,
                    Summary = @Summary,
                    Body = @Body,
                    CategoryId = @CategoryId,
                    UpdatedAt = GETUTCDATE()
                WHERE ArticleId = @ArticleId AND IsDeleted = 0;";

            using (var cmd = new SqlCommand(updateSql, conn, tx))
            {
                cmd.Parameters.Add(new SqlParameter("@ArticleId", SqlDbType.Int) { Value = id });
                cmd.Parameters.Add(new SqlParameter("@Title", SqlDbType.NVarChar, 250) { Value = title });
                cmd.Parameters.Add(new SqlParameter("@Summary", SqlDbType.NVarChar, 500) { Value = (object?)summary ?? DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@Body", SqlDbType.NVarChar, -1) { Value = body });
                cmd.Parameters.Add(new SqlParameter("@CategoryId", SqlDbType.Int) { Value = categoryId });
                await cmd.ExecuteNonQueryAsync();
            }

            const string deleteTagsSql = "DELETE FROM ArticleTags WHERE ArticleId = @ArticleId;";
            using (var cmd = new SqlCommand(deleteTagsSql, conn, tx))
            {
                cmd.Parameters.Add(new SqlParameter("@ArticleId", SqlDbType.Int) { Value = id });
                await cmd.ExecuteNonQueryAsync();
            }

            if (tagIds.Count > 0)
            {
                const string insertTagSql = "INSERT INTO ArticleTags (ArticleId, TagId) VALUES (@ArticleId, @TagId);";
                foreach (var tagId in tagIds.Distinct())
                {
                    using var cmd = new SqlCommand(insertTagSql, conn, tx);
                    cmd.Parameters.Add(new SqlParameter("@ArticleId", SqlDbType.Int) { Value = id });
                    cmd.Parameters.Add(new SqlParameter("@TagId", SqlDbType.Int) { Value = tagId });
                    await cmd.ExecuteNonQueryAsync();
                }
            }

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task UpdateStatusAsync(int id, string? oldStatus, string newStatus, int actionUserId, string? editorialNote, bool setPublishedAt)
    {
        using var conn = (SqlConnection)_connectionString.CreateConnection();
        await conn.OpenAsync();
        using var tx = conn.BeginTransaction();

        try
        {
            string updateStatusSql = setPublishedAt
                ? @"UPDATE Articles 
                    SET Status = @NewStatus, UpdatedAt = GETUTCDATE(), PublishedAt = ISNULL(PublishedAt, GETUTCDATE())
                    WHERE ArticleId = @ArticleId AND IsDeleted = 0;"
                : @"UPDATE Articles 
                    SET Status = @NewStatus, UpdatedAt = GETUTCDATE()
                    WHERE ArticleId = @ArticleId AND IsDeleted = 0;";

            using (var cmd = new SqlCommand(updateStatusSql, conn, tx))
            {
                cmd.Parameters.Add(new SqlParameter("@ArticleId", SqlDbType.Int) { Value = id });
                cmd.Parameters.Add(new SqlParameter("@NewStatus", SqlDbType.NVarChar, 30) { Value = newStatus });
                await cmd.ExecuteNonQueryAsync();
            }

            const string insertAuditSql = @"
                INSERT INTO ArticleAuditLogs (ArticleId, OldStatus, NewStatus, ActionUserId, EditorialNote, ChangedAt)
                VALUES (@ArticleId, @OldStatus, @NewStatus, @ActionUserId, @EditorialNote, GETUTCDATE());";

            using (var cmd = new SqlCommand(insertAuditSql, conn, tx))
            {
                cmd.Parameters.Add(new SqlParameter("@ArticleId", SqlDbType.Int) { Value = id });
                cmd.Parameters.Add(new SqlParameter("@OldStatus", SqlDbType.NVarChar, 30) { Value = (object?)oldStatus ?? DBNull.Value });
                cmd.Parameters.Add(new SqlParameter("@NewStatus", SqlDbType.NVarChar, 30) { Value = newStatus });
                cmd.Parameters.Add(new SqlParameter("@ActionUserId", SqlDbType.Int) { Value = actionUserId });
                cmd.Parameters.Add(new SqlParameter("@EditorialNote", SqlDbType.NVarChar, 500) { Value = (object?)editorialNote ?? DBNull.Value });
                await cmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<bool> IncrementViewCountAsync(int id)
    {
        const string sql = @"
            UPDATE m
            SET m.ViewCount = m.ViewCount + 1
            FROM ArticleMetrics m
            INNER JOIN Articles a ON m.ArticleId = a.ArticleId
            WHERE m.ArticleId = @ArticleId AND a.IsDeleted = 0;";

        using var conn = (SqlConnection)_connectionString.CreateConnection();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add(new SqlParameter("@ArticleId", SqlDbType.Int) { Value = id });

        await conn.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> SoftDeleteAsync(int id)
    {
        const string sql = "UPDATE Articles SET IsDeleted = 1, UpdatedAt = GETUTCDATE() WHERE ArticleId = @ArticleId AND IsDeleted = 0;";

        using var conn = (SqlConnection)_connectionString.CreateConnection();
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add(new SqlParameter("@ArticleId", SqlDbType.Int) { Value = id });

        await conn.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() > 0;
    }
}