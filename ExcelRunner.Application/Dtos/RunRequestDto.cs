using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace ExcelRunner.Application.Dtos;

public sealed class RunRequestDto
{
    [Required]
    [MinLength(1)]
    public Dictionary<string, JsonElement> Inputs { get; init; } = new();

    public bool IncludeDetail { get; init; }
}
