using Microsoft.Data.SqlClient;
using Rum.DAL.Common ;
using Rum.DAL.Entities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Rum.DAL.Repositories
{
    public class CategoryRepository : ICategoryRepository
    {
        private readonly IDbConnectionFactory _connctionstring;
        public CategoryRepository(IDbConnectionFactory connctionstring)
        {
            _connctionstring = connctionstring;
        }
        public async Task<IEnumerable<Category>> GetAllAsync()
        {
            var category = new List<Category>();
            using (var conn = (SqlConnection)_connctionstring.CreateConnection())
            {
                string query = "SELECT CategoryId, Name, IsDeleted FROM Categories WHERE IsDeleted = 0";
                using (var cmd = new SqlCommand(query, conn))
                {
                    await conn.OpenAsync();
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            category.Add(new Category
                            {
                                CategoryId = reader.GetInt32(reader.GetOrdinal("CategoryId")),
                                Name = reader.GetString(reader.GetOrdinal("Name")),
                                IsDeleted = reader.GetBoolean(reader.GetOrdinal("IsDeleted"))
                            }
                            );
                        }
                    }
                }
            }
            return category;
        }

        public async Task<Category?> GetByIdAsync(int Id) {
            //why ?,?
            Category? category = null;
            string query = "SELECT CategoryId, Name, IsDeleted FROM Categories WHERE CategoryId = @CategoryId AND IsDeleted = 0";
          
            using (var conn = (SqlConnection)_connctionstring.CreateConnection())
            {
                await conn.OpenAsync();
                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@CategoryId", Id);
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            category= new Category {
                                CategoryId = reader.GetInt32(reader.GetOrdinal("CategoryId")),
                                Name = reader.GetString(reader.GetOrdinal("Name")),
                                IsDeleted = reader.GetBoolean(reader.GetOrdinal("IsDeleted"))
                            };
                        }
                    }
                }
            }
            return category;
        }

        public async Task<int> AddAsync(Category category)
        {
            const string query = @"
              INSERT INTO Categories (Name, IsDeleted)
               OUTPUT INSERTED.CategoryId
                 VALUES (@Name, 0);";
            using (SqlConnection conn = (SqlConnection)_connctionstring.CreateConnection())
            {
                await conn.OpenAsync();
                using(SqlCommand cmd= new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Name", category.Name);

                    var result = await cmd.ExecuteScalarAsync();
                    return Convert.ToInt32(result);
                }
            }
        }
        public async Task<bool> UpdateAsync(Category category)
        {
            const string qurey = @"UPDATE Categories    
                SET Name = @Name
                WHERE categoryID = @categoryId AND IsDeleted = 0;";
            using (SqlConnection conn = (SqlConnection)_connctionstring.CreateConnection())
            {
                await conn.OpenAsync();
                using(SqlCommand cmd= new SqlCommand(qurey, conn))
                {
                    cmd.Parameters.AddWithValue("@Name", category.Name);
                    cmd.Parameters.AddWithValue("@categoryId", category.CategoryId);
                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    return rowsAffected > 0;
                }
            }
        }
        public async Task<bool> DeleteAsync(int id)
        {
            const string query = @"
                 UPDATE Categories 
                 SET IsDeleted = 1 
                 WHERE CategoryId = @CategoryId AND IsDeleted = 0;";

            using (var conn = (SqlConnection)_connctionstring.CreateConnection())
            {
                await conn.OpenAsync();

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@CategoryId", id);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();

                    return rowsAffected > 0;
                }
            }
        }

        public async Task<bool> ExistsByNameAsync(string name, int? excludeId = null)
        {
            string query = @"
        SELECT COUNT(1) 
        FROM Categories 
        WHERE Name = @Name 
          AND (@ExcludeId IS NULL OR CategoryId != @ExcludeId);";

            using (var conn = (SqlConnection)_connctionstring.CreateConnection())
            {
                await conn.OpenAsync();
                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Name", name.Trim());
                    cmd.Parameters.AddWithValue("@ExcludeId", (object?)excludeId ?? DBNull.Value);

                    int count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                    return count > 0;
                }
            }
        }
    }
}
