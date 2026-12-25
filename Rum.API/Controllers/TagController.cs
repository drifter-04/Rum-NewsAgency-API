using Microsoft.AspNetCore.Mvc;
using Rum.API.DTOs.Tag;
using Rum.BLL.Common;
//using Rum.BLL.Common.Exceptions;
using Rum.BLL.Services;

namespace Rum.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TagsController : ControllerBase
{
    private readonly ITagServices _tagServices;

    public TagsController(ITagServices tagServices)
    {
        _tagServices = tagServices;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var tagModels = await _tagServices.GetAllAsync();
        var response = tagModels.Select(t => new TagResponseDto
        {
            TagId = t.TagId,
            Name = t.Name
        });

        return Ok(response);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        try
        {
            var tagModel = await _tagServices.GetByIdAsync(id);
            var response = new TagResponseDto
            {
                TagId = tagModel.TagId,
                Name = tagModel.Name
            };
            return Ok(response);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTagRequestDto request)
    {
        try
        {
            var createdModel = await _tagServices.CreateAsync(request.Name);
            var response = new TagResponseDto
            {
                TagId = createdModel.TagId,
                Name = createdModel.Name
            };

            return CreatedAtAction(nameof(GetById), new { id = response.TagId }, response);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (ConflictException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateTagRequestDto request)
    {
        try
        {
            await _tagServices.UpdateAsync(id, request.Name);
            return NoContent();
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ConflictException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _tagServices.DeleteAsync(id);
            return NoContent();
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}