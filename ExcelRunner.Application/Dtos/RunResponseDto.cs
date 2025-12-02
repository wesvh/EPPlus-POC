namespace ExcelRunner.Application.Dtos;

public sealed class RunResponseDto
{
    public Dictionary<string, object?> Outputs { get; init; } = new();

    public List<FieldErrorDto> Errors { get; init; } = new();

    public Dictionary<string, object?>? Detail { get; init; }
}
