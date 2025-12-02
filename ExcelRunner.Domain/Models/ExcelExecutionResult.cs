namespace ExcelRunner.Domain.Models;

public sealed class ExcelExecutionResult
{
    public bool Success { get; init; }

    public Dictionary<string, object?> Outputs { get; init; } = new();

    public List<ExcelFieldError> Errors { get; init; } = new();

    public string? ErrorMessage { get; init; }

    public Dictionary<string, object?>? Detail { get; init; }
}
