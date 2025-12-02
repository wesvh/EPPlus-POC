namespace ExcelRunner.Application.Dtos;

public sealed class HealthResponseDto
{
    public string Status { get; init; } = "ok";

    public DateTime ServerTimeUtc { get; init; } = DateTime.UtcNow;
}
