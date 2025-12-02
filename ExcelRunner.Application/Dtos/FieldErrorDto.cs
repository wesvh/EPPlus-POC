namespace ExcelRunner.Application.Dtos;

public sealed class FieldErrorDto
{
    public string Field { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public string? Detail { get; init; }
}
