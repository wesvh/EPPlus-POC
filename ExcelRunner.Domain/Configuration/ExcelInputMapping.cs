namespace ExcelRunner.Domain.Configuration;

public sealed class ExcelInputMapping
{
    public string Key { get; init; } = string.Empty;

    public string Range { get; init; } = string.Empty;

    public ExcelValueType ValueType { get; init; } = ExcelValueType.Text;

    public bool Required { get; init; }
}
