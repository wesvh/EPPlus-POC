namespace ExcelRunner.Domain.Models;

public sealed class ExcelFieldError
{
    public string Field { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public string? Detail { get; init; }
}
