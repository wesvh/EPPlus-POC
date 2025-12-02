using System.Text.Json;
using ExcelRunner.Application.Contracts;
using ExcelRunner.Application.Dtos;
using ExcelRunner.Application.Services;
using ExcelRunner.Domain.Configuration;
using ExcelRunner.Domain.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ExcelRunner.Tests;

public sealed class TemplateRunnerTests
{
    [Fact]
    public async Task RunAsync_ReturnsValidationError_WhenRequiredMissing()
    {
        var settings = BuildSettings();
        var runner = new TemplateRunner(settings, new FakeEngine(), NullLogger<TemplateRunner>.Instance);

        var request = new RunRequestDto
        {
            Inputs = new Dictionary<string, JsonElement>()
        };

        var result = await runner.RunAsync(request, CancellationToken.None);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Field == "amount");
    }

    [Fact]
    public async Task RunAsync_ReturnsError_WhenTypeIsInvalid()
    {
        var settings = BuildSettings();
        var runner = new TemplateRunner(settings, new FakeEngine(), NullLogger<TemplateRunner>.Instance);

        var request = new RunRequestDto
        {
            Inputs = new Dictionary<string, JsonElement>
            {
                { "amount", JsonSerializer.SerializeToElement("bad-number") }
            }
        };

        var result = await runner.RunAsync(request, CancellationToken.None);

        Assert.False(result.Success);
        Assert.Single(result.Errors);
        Assert.Equal("amount", result.Errors.First().Field);
    }

    [Fact]
    public async Task RunAsync_CallsEngine_WhenValidationPasses()
    {
        var fakeEngine = new FakeEngine();
        var settings = BuildSettings();
        var runner = new TemplateRunner(settings, fakeEngine, NullLogger<TemplateRunner>.Instance);

        var request = new RunRequestDto
        {
            Inputs = new Dictionary<string, JsonElement>
            {
                { "amount", JsonSerializer.SerializeToElement(1200.5m) }
            }
        };

        var result = await runner.RunAsync(request, CancellationToken.None);

        Assert.True(result.Success);
        Assert.True(fakeEngine.WasCalled);
        Assert.Single(result.Outputs);
        Assert.Equal("ok", result.Outputs.Keys.First());
    }

    private static IOptions<ExcelTemplateSettings> BuildSettings() =>
        Options.Create(new ExcelTemplateSettings
        {
            Inputs = new List<ExcelInputMapping>
            {
                new()
                {
                    Key = "amount",
                    Range = "Input_Amount",
                    ValueType = ExcelValueType.Number,
                    Required = true
                }
            },
            Outputs = new List<ExcelOutputMapping>
            {
                new()
                {
                    Key = "ok",
                    Range = "Output_Ok",
                    ValueType = ExcelValueType.Text
                }
            }
        });

    private sealed class FakeEngine : IExcelTemplateEngine
    {
        public bool WasCalled { get; private set; }

        public Task<ExcelExecutionResult> ExecuteAsync(
            IDictionary<string, object?> inputs,
            bool includeDetail,
            CancellationToken cancellationToken)
        {
            WasCalled = true;
            return Task.FromResult(new ExcelExecutionResult
            {
                Success = true,
                Outputs = new Dictionary<string, object?> { { "ok", inputs["amount"] } }
            });
        }
    }
}
