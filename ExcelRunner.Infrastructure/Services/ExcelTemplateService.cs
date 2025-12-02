using ExcelRunner.Application.Contracts;
using ExcelRunner.Domain.Configuration;
using ExcelRunner.Domain.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OfficeOpenXml;
using System.Text.RegularExpressions;

namespace ExcelRunner.Infrastructure.Services;

public sealed class ExcelTemplateService : IExcelTemplateEngine
{
    private readonly ExcelTemplateSettings _settings;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<ExcelTemplateService> _logger;

    public ExcelTemplateService(
        IOptions<ExcelTemplateSettings> settings,
        IHostEnvironment environment,
        ILogger<ExcelTemplateService> logger)
    {
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        _settings = settings.Value;
        _environment = environment;
        _logger = logger;
    }

    public async Task<ExcelExecutionResult> ExecuteAsync(
        IDictionary<string, object?> inputs,
        bool includeDetail,
        CancellationToken cancellationToken)
    {
        try
        {
            var templatePath = ResolveTemplatePath();
            await EnsureTemplateExistsAsync(templatePath, cancellationToken);

            using var package = new ExcelPackage(new FileInfo(templatePath));
            WriteInputs(package, inputs);

            var start = DateTime.UtcNow;
            package.Workbook.Calculate();
            var outputs = ReadOutputs(package);
            var duration = DateTime.UtcNow - start;

            var detail = includeDetail
                ? new Dictionary<string, object?>
                {
                    { "template", Path.GetFileName(templatePath) },
                    { "calculatedAtUtc", DateTime.UtcNow },
                    { "durationMs", duration.TotalMilliseconds }
                }
                : null;

            return new ExcelExecutionResult
            {
                Success = true,
                Outputs = outputs,
                Detail = detail
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error ejecutando la plantilla Excel");
            return new ExcelExecutionResult
            {
                Success = false,
                ErrorMessage = "Error ejecutando la plantilla Excel",
                Errors = new List<ExcelFieldError>
                {
                    new()
                    {
                        Field = string.Empty,
                        Message = ex.Message
                    }
                }
            };
        }
    }

    private string ResolveTemplatePath()
    {
        if (string.IsNullOrWhiteSpace(_settings.TemplatePath))
        {
            throw new InvalidOperationException("TemplatePath no esta configurado");
        }

        return Path.IsPathRooted(_settings.TemplatePath)
            ? _settings.TemplatePath
            : Path.Combine(_environment.ContentRootPath, _settings.TemplatePath);
    }

    private async Task EnsureTemplateExistsAsync(string templatePath, CancellationToken cancellationToken)
    {
        if (File.Exists(templatePath))
        {
            return;
        }

        if (!_settings.CreateSampleIfMissing)
        {
            throw new FileNotFoundException($"No se encontro la plantilla en {templatePath}");
        }

        var directory = Path.GetDirectoryName(templatePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var package = new ExcelPackage();
        var sheet = package.Workbook.Worksheets.Add("Inputs");

        // Inputs
        var currentInputRow = 2;
        foreach (var input in _settings.Inputs)
        {
            var isName = IsRangeName(input.Range);
            var (ws, address) = isName ? (sheet, (string?)null) : ResolveWorksheetAndAddress(package, input.Range);
            ws ??= sheet;
            var cell = isName ? ws.Cells[currentInputRow, 2] : ws.Cells[address ?? input.Range];
            if (isName)
            {
                ws.Cells[currentInputRow, 1].Value = input.Key;
            }
            cell.Value = GetDefaultValue(input.ValueType);
            if (isName)
            {
                package.Workbook.Names.Add(input.Range, cell);
                currentInputRow++;
            }
        }

        // Outputs
        var inputsByKey = _settings.Inputs.ToDictionary(x => x.Key, x => x.Range, StringComparer.OrdinalIgnoreCase);
        var outputsByKey = _settings.Outputs.ToDictionary(x => x.Key, x => x.Range, StringComparer.OrdinalIgnoreCase);

        var initialName = inputsByKey.GetValueOrDefault("InitialValue") ?? "InitialValue";
        var growthName = inputsByKey.GetValueOrDefault("GrowthRate") ?? "GrowthRate";
        var discountName = inputsByKey.GetValueOrDefault("DiscountRateAnnual") ?? "DiscountRateAnnual";
        var maxPeriodsName = inputsByKey.GetValueOrDefault("MaxPeriods") ?? "MaxPeriods";
        var totalPvName = outputsByKey.GetValueOrDefault("TotalPresentValue") ?? "TotalPresentValue";

        var currentOutputRow = currentInputRow + 1;
        foreach (var output in _settings.Outputs)
        {
            var isName = IsRangeName(output.Range);
            var (ws, address) = isName ? (sheet, (string?)null) : ResolveWorksheetAndAddress(package, output.Range);
            ws ??= sheet;
            var cell = isName ? ws.Cells[currentOutputRow, 2] : ws.Cells[address ?? output.Range];
            if (isName)
            {
                ws.Cells[currentOutputRow, 1].Value = output.Key;
            }
            cell.Formula = output.Key switch
            {
                var k when k.Equals("TotalPresentValue", StringComparison.OrdinalIgnoreCase)
                    => $"IF({discountName}=0,{initialName},{initialName}/(1+{discountName}))",
                var k when k.Equals("FinalStateValue", StringComparison.OrdinalIgnoreCase)
                    => $"{initialName}*POWER(1+{growthName},MIN({maxPeriodsName},120)/12)",
                var k when k.Equals("AvgRollingPV_Last1000", StringComparison.OrdinalIgnoreCase)
                    => $"IF({maxPeriodsName}=0,0,{totalPvName}/{maxPeriodsName}*MIN({maxPeriodsName},1000))",
                _ => null
            };
            if (cell.Formula == null)
            {
                cell.Value = 0;
            }

            if (isName)
            {
                package.Workbook.Names.Add(output.Range, cell);
                currentOutputRow++;
            }
        }

        await package.SaveAsAsync(new FileInfo(templatePath), cancellationToken);
        _logger.LogInformation("Se creo plantilla de ejemplo en {Path}", templatePath);
    }

    private static object? GetDefaultValue(ExcelValueType valueType) =>
        valueType switch
        {
            ExcelValueType.Number => 0m,
            ExcelValueType.Boolean => false,
            ExcelValueType.Date => DateTime.Today,
            _ => string.Empty
        };

    private void WriteInputs(ExcelPackage package, IDictionary<string, object?> inputs)
    {
        foreach (var mapping in _settings.Inputs)
        {
            if (!inputs.TryGetValue(mapping.Key, out var value))
            {
                continue;
            }

            var range = ResolveRange(package, mapping.Range);
            range.Value = value;
        }
    }

    private Dictionary<string, object?> ReadOutputs(ExcelPackage package)
    {
        var outputs = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        foreach (var mapping in _settings.Outputs)
        {
            var range = ResolveRange(package, mapping.Range);
            outputs[mapping.Key] = ConvertOutput(range.Value, mapping.ValueType);
        }

        return outputs;
    }

    private static OfficeOpenXml.ExcelRangeBase ResolveRange(ExcelPackage package, string rangeName)
    {
        var workbookNames = package.Workbook.Names;
        var range = workbookNames.ContainsKey(rangeName) ? workbookNames[rangeName] : null;
        if (range != null)
        {
            return range;
        }

        foreach (var sheet in package.Workbook.Worksheets)
        {
            var localNames = sheet.Names;
            var localRange = localNames.ContainsKey(rangeName) ? localNames[rangeName] : null;
            if (localRange != null)
            {
                return localRange;
            }
        }

        // Fallback: permitir direccion de celda (A1) o Sheet!A1
        var (worksheet, address) = ResolveWorksheetAndAddress(package, rangeName);
        if (worksheet != null && !string.IsNullOrWhiteSpace(address))
        {
            return worksheet.Cells[address];
        }

        throw new InvalidOperationException($"No se encontro el rango nombrado o direccion valida {rangeName}");
    }

    private static object? ConvertOutput(object? value, ExcelValueType type)
    {
        if (value == null)
        {
            return null;
        }

        try
        {
            return type switch
            {
                ExcelValueType.Number => Convert.ToDecimal(value),
                ExcelValueType.Boolean => Convert.ToBoolean(value),
                ExcelValueType.Date => value is DateTime dt ? dt : Convert.ToDateTime(value),
                _ => value.ToString()
            };
        }
        catch
        {
            return value;
        }
    }

    private static (ExcelWorksheet? Worksheet, string? Address) ResolveWorksheetAndAddress(ExcelPackage package, string rangeName)
    {
        if (string.IsNullOrWhiteSpace(rangeName))
        {
            return (null, null);
        }

        if (rangeName.Contains('!'))
        {
            var parts = rangeName.Split('!', 2, StringSplitOptions.TrimEntries);
            var sheetName = parts[0];
            var address = parts[1];
            var worksheet = package.Workbook.Worksheets[sheetName];
            return (worksheet, address);
        }

        var firstSheet = package.Workbook.Worksheets.FirstOrDefault();
        return (firstSheet, rangeName);
    }

    private static bool IsRangeName(string range)
    {
        if (string.IsNullOrWhiteSpace(range))
        {
            return false;
        }

        if (range.Contains('!'))
        {
            return false;
        }

        var looksLikeAddress = Regex.IsMatch(range, @"^[A-Za-z]+[0-9]+(:[A-Za-z]+[0-9]+)?$");
        return !looksLikeAddress;
    }
}
