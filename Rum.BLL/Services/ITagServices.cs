using Rum.BLL.Models;

namespace Rum.BLL.Services;

public interface ITagServices
{
    Task<IEnumerable<TagModel>> GetAllAsync();
    Task<TagModel> GetByIdAsync(int id);
    Task<TagModel> CreateAsync(string name);
    Task UpdateAsync(int id, string name);
    Task DeleteAsync(int id);
}