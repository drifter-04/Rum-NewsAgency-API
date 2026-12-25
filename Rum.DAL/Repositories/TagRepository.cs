using System.Data;
using Microsoft.Data.SqlClient;
using Rum.DAL.Common;
using Rum.DAL.Entities;

namespace Rum.DAL.Repositories;

public class TagRepository : ITagRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public TagRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IEnumerable<Tag>> GetAllAsync()
    {
        const string sql = "SELECT TagId, Name FROM Tags ORDER BY Name ASC;";
        var tags = new List<Tag>();

        using var connection = (SqlConnection)_connectionFactory.CreateConnection();
        using var command = new SqlCommand(sql, connection);

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            tags.Add(new Tag
            {
                TagId = reader.GetInt32(reader.GetOrdinal("TagId")),
                Name = reader.GetString(reader.GetOrdinal("Name"))
            });
        }

        return tags;
    }

    public async Task<Tag?> GetByIdAsync(int id)
    {
        const string sql = "SELECT TagId, Name FROM Tags WHERE TagId = @TagId;";

        using var connection = (SqlConnection)_connectionFactory.CreateConnection();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@TagId", SqlDbType.Int).Value = id;

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new Tag
            {
                TagId = reader.GetInt32(reader.GetOrdinal("TagId")),
                Name = reader.GetString(reader.GetOrdinal("Name"))
            };
        }

        return null;
    }

    public async Task<Tag?> GetByNameAsync(string name)
    {
        const string sql = "SELECT TagId, Name FROM Tags WHERE Name = @Name;";

        using var connection = (SqlConnection)_connectionFactory.CreateConnection();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = name;

        await connection.OpenAsync();
        using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new Tag
            {
                TagId = reader.GetInt32(reader.GetOrdinal("TagId")),
                Name = reader.GetString(reader.GetOrdinal("Name"))
            };
        }

        return null;
    }

    public async Task<int> CreateAsync(Tag tag)
    {
        const string sql = @"
            INSERT INTO Tags (Name)
            VALUES (@Name);
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        using var connection = (SqlConnection)_connectionFactory.CreateConnection();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = tag.Name;

        await connection.OpenAsync();
        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    public async Task<bool> UpdateAsync(Tag tag)
    {
        const string sql = @"
            UPDATE Tags 
            SET Name = @Name 
            WHERE TagId = @TagId;";

        using var connection = (SqlConnection)_connectionFactory.CreateConnection();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = tag.Name;
        command.Parameters.Add("@TagId", SqlDbType.Int).Value = tag.TagId;

        await connection.OpenAsync();
        var rowsAffected = await command.ExecuteNonQueryAsync();
        return rowsAffected > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        const string sql = "DELETE FROM Tags WHERE TagId = @TagId;";

        using var connection = (SqlConnection)_connectionFactory.CreateConnection();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@TagId", SqlDbType.Int).Value = id;

        await connection.OpenAsync();
        var rowsAffected = await command.ExecuteNonQueryAsync();
        return rowsAffected > 0;
    }

    public async Task<bool> ExistsByNameAsync(string name, int? excludeId = null)
    {
        var sql = "SELECT COUNT(1) FROM Tags WHERE Name = @Name";
        if (excludeId.HasValue)
        {
            sql += " AND TagId != @ExcludeId";
        }
        sql += ";";

        using var connection = (SqlConnection)_connectionFactory.CreateConnection();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = name;
        if (excludeId.HasValue)
        {
            command.Parameters.Add("@ExcludeId", SqlDbType.Int).Value = excludeId.Value;
        }

        await connection.OpenAsync();
        var count = Convert.ToInt32(await command.ExecuteScalarAsync());
        return count > 0;
    }
}