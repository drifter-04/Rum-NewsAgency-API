using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Rum.BLL.Models;
using Rum.DAL.Entities;

namespace Rum.BLL.Services
{
    public interface ICategoryServices
    {
        Task<IEnumerable<CategoryModel>> GetAllCategoriesAsync();
        Task<CategoryModel> GetByIdAsync(int Id);
        Task<CategoryModel> CreateCategoryAsync(string Name);
        Task UpdateCategoryAsync(int Id ,string Name);
        Task DeleteCategoryAsync(int id);
    }
}
