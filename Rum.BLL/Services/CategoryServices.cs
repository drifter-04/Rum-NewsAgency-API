using Rum.BLL.Common;
using Rum.BLL.Models;
using Rum.DAL.Entities;
using Rum.DAL.Repositories;

namespace Rum.BLL.Services;

public class CategoryServices : ICategoryServices
{
    private readonly ICategoryRepository _repository;

    public CategoryServices(ICategoryRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public async Task<IEnumerable<CategoryModel>> GetAllCategoriesAsync()
    {
        var categories = await _repository.GetAllAsync();

        return categories.Select(c => new CategoryModel
        {
            CategoryId = c.CategoryId,
            Name = c.Name
        });
    }

    public async Task<CategoryModel> GetByIdAsync(int id)
    {
        if (id <= 0)
        {
            throw new ValidationException("Invalid Category ID. ID must be greater than zero.");
        }

        var category = await _repository.GetByIdAsync(id);
        if (category == null)
        {
            throw new NotFoundException($"Category with ID {id} was not found.");
        }

        return new CategoryModel
        {
            CategoryId = category.CategoryId,
            Name = category.Name
        };
    }

    public async Task<CategoryModel> CreateCategoryAsync(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ValidationException("Category Name cannot be empty.");
        }

        string trimmedName = name.Trim();

        bool exist = await _repository.ExistsByNameAsync(trimmedName);
        if (exist)
        {
            throw new ConflictException($"A category named '{trimmedName}' already exists.");
        }

        var category = new Category
        {
            Name = trimmedName,
            IsDeleted = false
        };

        var newId = await _repository.AddAsync(category);

        return new CategoryModel
        {
            CategoryId = newId,
            Name = trimmedName
        };
    }

    public async Task UpdateCategoryAsync(int id, string name)
    {
        if (id <= 0)
        {
            throw new ValidationException("Invalid Category ID. ID must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ValidationException("Category Name cannot be empty.");
        }

        string trimmedName = name.Trim();

        var existingCategory = await _repository.GetByIdAsync(id);
        if (existingCategory == null)
        {
            throw new NotFoundException($"Category with ID {id} was not found.");
        }

        bool isDuplicateName = await _repository.ExistsByNameAsync(trimmedName, id);
        if (isDuplicateName)
        {
            throw new ConflictException($"A category named '{trimmedName}' already exists.");
        }

        existingCategory.Name = trimmedName;

        await _repository.UpdateAsync(existingCategory);
    }

    public async Task DeleteCategoryAsync(int id)
    {
        if (id <= 0)
        {
            throw new ValidationException("Invalid Category ID. ID must be greater than zero.");
        }

        var category = await _repository.GetByIdAsync(id);
        if (category == null)
        {
            throw new NotFoundException($"Category with ID {id} was not found.");
        }

        await _repository.DeleteAsync(id);
    }
}