using ExcelRunner.Domain.Configuration;
using ExcelRunner.Infrastructure.Services;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ExcelRunner.Tests;

public sealed class ExcelTemplateServiceTests : IDisposable
{
    private readonly string _tempDirectory;

    public ExcelTemplateServiceTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDirectory);
    }

    [Fact]
    public async Task ExecuteAsync_CreatesTemplateAndCalculates()
    {
        var settings = new ExcelTemplateSettings
        {
            TemplatePath = Path.Combine(_tempDirectory, "sample.xlsx"),
            CreateSampleIfMissing = true,
            Inputs = new List<ExcelInputMapping>
            {
                new()
                {
                    Key = "InitialValue",
                    Range = "InitialValue",
                    ValueType = ExcelValueType.Number,
                    Required = true
                },
                new()
                {
                    Key = "GrowthRate",
                    Range = "GrowthRate",
                    ValueType = ExcelValueType.Number,
                    Required = true
                },
                new()
                {
                    Key = "Volatility",
                    Range = "Volatility",
                    ValueType = ExcelValueType.Number,
                    Required = true
                },
                new()
                {
                    Key = "SeasonalityAmplitude",
                    Range = "SeasonalityAmplitude",
                    ValueType = ExcelValueType.Number,
                    Required = true
                },
                new()
                {
                    Key = "SeasonalityPeriod",
                    Range = "SeasonalityPeriod",
                    ValueType = ExcelValueType.Number,
                    Required = true
                },
                new()
                {
                    Key = "DiscountRateAnnual",
                    Range = "DiscountRateAnnual",
                    ValueType = ExcelValueType.Number,
                    Required = true
                },
                new()
                {
                    Key = "TaxRate",
                    Range = "TaxRate",
                    ValueType = ExcelValueType.Number,
                    Required = true
                },
                new()
                {
                    Key = "MaxPeriods",
                    Range = "MaxPeriods",
                    ValueType = ExcelValueType.Number,
                    Required = true
                }
            },
            Outputs = new List<ExcelOutputMapping>
            {
                new()
                {
                    Key = "TotalPresentValue",
                    Range = "TotalPresentValue",
                    ValueType = ExcelValueType.Number
                },
                new()
                {
                    Key = "FinalStateValue",
                    Range = "FinalStateValue",
                    ValueType = ExcelValueType.Number
                },
                new()
                {
                    Key = "AvgRollingPV_Last1000",
                    Range = "AvgRollingPV_Last1000",
                    ValueType = ExcelValueType.Number
                }
            }
        };

        var environment = new FakeEnvironment(_tempDirectory);
        var service = new ExcelTemplateService(
            Options.Create(settings),
            environment,
            NullLogger<ExcelTemplateService>.Instance);

        var inputs = new Dictionary<string, object?>
        {
            { "InitialValue", 10000m },
            { "GrowthRate", 0.1m },
            { "Volatility", 0.05m },
            { "SeasonalityAmplitude", 0.1m },
            { "SeasonalityPeriod", 12m },
            { "DiscountRateAnnual", 0.12m },
            { "TaxRate", 0.3m },
            { "MaxPeriods", 24m }
        };

        var result = await service.ExecuteAsync(inputs, includeDetail: true, CancellationToken.None);

        Assert.True(result.Success, result.Errors.FirstOrDefault()?.Message ?? result.ErrorMessage);
        Assert.True(File.Exists(settings.TemplatePath));
        Assert.True(result.Outputs.TryGetValue("TotalPresentValue", out var tpv));
        var tpvDecimal = Convert.ToDecimal(tpv);
        Assert.True(tpvDecimal > 8900m && tpvDecimal < 9000m);
        Assert.True(result.Outputs.TryGetValue("FinalStateValue", out var finalState));
        Assert.True(Convert.ToDecimal(finalState) > 0);
        Assert.True(result.Outputs.TryGetValue("AvgRollingPV_Last1000", out var avgRolling));
        Assert.True(Convert.ToDecimal(avgRolling) > 0);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDirectory))
            {
                Directory.Delete(_tempDirectory, recursive: true);
            }
        }
        catch
        {
            // ignored
        }
    }

    private sealed class FakeEnvironment : IHostEnvironment
    {
        public FakeEnvironment(string contentRootPath)
        {
            ContentRootPath = contentRootPath;
            ContentRootFileProvider = new PhysicalFileProvider(contentRootPath);
        }

        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "ExcelRunner.Tests";

        public string ContentRootPath { get; set; }

        public IFileProvider ContentRootFileProvider { get; set; }
    }
}
