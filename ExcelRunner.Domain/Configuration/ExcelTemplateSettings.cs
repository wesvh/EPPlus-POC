namespace ExcelRunner.Domain.Configuration;

public sealed class ExcelTemplateSettings
{
    public const string SectionName = "ExcelTemplate";

    public string TemplatePath { get; set; } = "Templates/FinancialTemplate.xlsx";

    public bool CreateSampleIfMissing { get; set; } = false;

    public List<ExcelInputMapping> Inputs { get; set; } = new()
    {
        new()
        {
            Key = "InitialValue",
            Range = "Inputs!B2",
            ValueType = ExcelValueType.Number,
            Required = true
        },
        new()
        {
            Key = "GrowthRate",
            Range = "Inputs!B3",
            ValueType = ExcelValueType.Number,
            Required = true
        },
        new()
        {
            Key = "Volatility",
            Range = "Inputs!B4",
            ValueType = ExcelValueType.Number,
            Required = true
        },
        new()
        {
            Key = "SeasonalityAmplitude",
            Range = "Inputs!B5",
            ValueType = ExcelValueType.Number,
            Required = true
        },
        new()
        {
            Key = "SeasonalityPeriod",
            Range = "Inputs!B6",
            ValueType = ExcelValueType.Number,
            Required = true
        },
        new()
        {
            Key = "DiscountRateAnnual",
            Range = "Inputs!B7",
            ValueType = ExcelValueType.Number,
            Required = true
        },
        new()
        {
            Key = "TaxRate",
            Range = "Inputs!B8",
            ValueType = ExcelValueType.Number,
            Required = true
        },
        new()
        {
            Key = "MaxPeriods",
            Range = "Inputs!B9",
            ValueType = ExcelValueType.Number,
            Required = true
        }
    };

    public List<ExcelOutputMapping> Outputs { get; set; } = new()
    {
        new()
        {
            Key = "TotalPresentValue",
            Range = "Inputs!B11",
            ValueType = ExcelValueType.Number
        },
        new()
        {
            Key = "FinalStateValue",
            Range = "Inputs!B12",
            ValueType = ExcelValueType.Number
        },
        new()
        {
            Key = "AvgRollingPV_Last1000",
            Range = "Inputs!B13",
            ValueType = ExcelValueType.Number
        }
    };
}
