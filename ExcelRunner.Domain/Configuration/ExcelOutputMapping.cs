namespace ExcelRunner.Domain.Configuration;

public sealed class ExcelOutputMapping
{
    public string Key { get; init; } = string.Empty;

    public string Range { get; init; } = string.Empty;

    public ExcelValueType ValueType { get; init; } = ExcelValueType.Text;
}
