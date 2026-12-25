using System.ComponentModel.DataAnnotations;

namespace Rum.API.DTOs.Tag;

public class UpdateTagRequestDto
{
    [Required(ErrorMessage = "Tag name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Tag name must be between 2 and 100 characters.")]
    public string Name { get; set; } = string.Empty;
}