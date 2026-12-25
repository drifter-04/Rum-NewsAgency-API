using Rum.BLL.Common;
//using Rum.BLL.Common.Exceptions;
using Rum.BLL.Models;
using Rum.DAL.Entities;
using Rum.DAL.Repositories;

namespace Rum.BLL.Services;

public class TagServices : ITagServices
{
    private readonly ITagRepository _tagRepository;

    public TagServices(ITagRepository tagRepository)
    {
        _tagRepository = tagRepository;
    }

    public async Task<IEnumerable<TagModel>> GetAllAsync()
    {
        var entities = await _tagRepository.GetAllAsync();
        return entities.Select(t => new TagModel
        {
            TagId = t.TagId,
            Name = t.Name
        });
    }

    public async Task<TagModel> GetByIdAsync(int id)
    {
        if (id <= 0)
        {
            throw new ValidationException("Tag ID must be a positive integer.");
        }

        var entity = await _tagRepository.GetByIdAsync(id);
        if (entity == null)
        {
            throw new NotFoundException($"Tag with ID {id} was not found.");
        }

        return new TagModel
        {
            TagId = entity.TagId,
            Name = entity.Name
        };
    }

    public async Task<TagModel> CreateAsync(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ValidationException("Tag name cannot be empty.");
        }

        var trimmedName = name.Trim();

        if (await _tagRepository.ExistsByNameAsync(trimmedName))
        {
            throw new ConflictException($"A tag named '{trimmedName}' already exists.");
        }

        var entity = new Tag { Name = trimmedName };
        var createdId = await _tagRepository.CreateAsync(entity);

        return new TagModel
        {
            TagId = createdId,
            Name = trimmedName
        };
    }

    public async Task UpdateAsync(int id, string name)
    {
        if (id <= 0)
        {
            throw new ValidationException("Tag ID must be a positive integer.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ValidationException("Tag name cannot be empty.");
        }

        var existing = await _tagRepository.GetByIdAsync(id);
        if (existing == null)
        {
            throw new NotFoundException($"Tag with ID {id} was not found.");
        }

        var trimmedName = name.Trim();

        if (await _tagRepository.ExistsByNameAsync(trimmedName, excludeId: id))
        {
            throw new ConflictException($"A tag named '{trimmedName}' already exists.");
        }

        existing.Name = trimmedName;
        await _tagRepository.UpdateAsync(existing);
    }

    public async Task DeleteAsync(int id)
    {
        if (id <= 0)
        {
            throw new ValidationException("Tag ID must be a positive integer.");
        }

        var existing = await _tagRepository.GetByIdAsync(id);
        if (existing == null)
        {
            throw new NotFoundException($"Tag with ID {id} was not found.");
        }

        await _tagRepository.DeleteAsync(id);
    }
}