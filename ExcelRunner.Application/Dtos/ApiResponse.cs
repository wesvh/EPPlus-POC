namespace ExcelRunner.Application.Dtos;

public sealed class ApiResponse<T>
{
    public bool Success { get; init; }

    public string? Message { get; init; }

    public T? Data { get; init; }

    public List<FieldErrorDto> Errors { get; init; } = new();

    public static ApiResponse<T> Ok(T data, string? message = null) =>
        new()
        {
            Success = true,
            Message = message,
            Data = data
        };

    public static ApiResponse<T> Fail(IEnumerable<FieldErrorDto> errors, string? message = null) =>
        new()
        {
            Success = false,
            Message = message,
            Errors = errors.ToList()
        };

    public static ApiResponse<T> Fail(string message) =>
        new()
        {
            Success = false,
            Message = message
        };
}
