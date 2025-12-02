using System.Text.Json;
using ExcelRunner.Application.Contracts;
using ExcelRunner.Application.Dtos;
using ExcelRunner.Domain.Configuration;
using ExcelRunner.Domain.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ExcelRunner.Application.Services;

public sealed class TemplateRunner : ITemplateRunner
{
    private readonly ExcelTemplateSettings _settings;
    private readonly IExcelTemplateEngine _engine;
    private readonly ILogger<TemplateRunner> _logger;

    public TemplateRunner(
        IOptions<ExcelTemplateSettings> settings,
        IExcelTemplateEngine engine,
        ILogger<TemplateRunner> logger)
    {
        _settings = settings.Value;
        _engine = engine;
        _logger = logger;
    }

    public Task<ExcelExecutionResult> RunAsync(RunRequestDto request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedInputs = new Dictionary<string, JsonElement>(request.Inputs, StringComparer.OrdinalIgnoreCase);
        var validationErrors = Validate(normalizedInputs);
        if (validationErrors.Count > 0)
        {
            _logger.LogWarning("Validation failed with {Count} errors", validationErrors.Count);
            return Task.FromResult(new ExcelExecutionResult
            {
                Success = false,
                Errors = validationErrors,
                ErrorMessage = "Validation failed"
            });
        }

        var typedInputs = ConvertInputs(normalizedInputs);
        return _engine.ExecuteAsync(typedInputs, request.IncludeDetail, cancellationToken);
    }

    private List<ExcelFieldError> Validate(Dictionary<string, JsonElement> inputs)
    {
        var errors = new List<ExcelFieldError>();
        var configuredKeys = _settings.Inputs.Select(x => x.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var mapping in _settings.Inputs)
        {
            if (!inputs.TryGetValue(mapping.Key, out var value))
            {
                if (mapping.Required)
                {
                    errors.Add(new ExcelFieldError
                    {
                        Field = mapping.Key,
                        Message = "Campo requerido no fue enviado"
                    });
                }

                continue;
            }

            if (!TryConvert(value, mapping.ValueType, out _, out var errorMessage))
            {
                errors.Add(new ExcelFieldError
                {
                    Field = mapping.Key,
                    Message = errorMessage ?? "Valor invalido para el tipo esperado"
                });
            }
        }

        foreach (var key in inputs.Keys)
        {
            if (!configuredKeys.Contains(key))
            {
                errors.Add(new ExcelFieldError
                {
                    Field = key,
                    Message = "Campo no configurado en la plantilla"
                });
            }
        }

        return errors;
    }

    private Dictionary<string, object?> ConvertInputs(Dictionary<string, JsonElement> inputs)
    {
        var typedInputs = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        foreach (var mapping in _settings.Inputs)
        {
            if (!inputs.TryGetValue(mapping.Key, out var element))
            {
                continue;
            }

            TryConvert(element, mapping.ValueType, out var value, out _);
            typedInputs[mapping.Key] = value;
        }

        return typedInputs;
    }

    private static bool TryConvert(JsonElement element, ExcelValueType type, out object? value, out string? error)
    {
        value = null;
        error = null;

        try
        {
            switch (type)
            {
                case ExcelValueType.Number:
                    if (element.ValueKind == JsonValueKind.Number && element.TryGetDecimal(out var number))
                    {
                        value = number;
                        return true;
                    }

                    if (element.ValueKind == JsonValueKind.String &&
                        decimal.TryParse(element.GetString(), out var parsedNumber))
                    {
                        value = parsedNumber;
                        return true;
                    }

                    error = "Se esperaba un numero";
                    return false;

                case ExcelValueType.Date:
                    if (element.ValueKind == JsonValueKind.String &&
                        DateTime.TryParse(element.GetString(), out var date))
                    {
                        value = date;
                        return true;
                    }

                    error = "Se esperaba una fecha";
                    return false;

                case ExcelValueType.Boolean:
                    if (element.ValueKind == JsonValueKind.True || element.ValueKind == JsonValueKind.False)
                    {
                        value = element.GetBoolean();
                        return true;
                    }

                    if (element.ValueKind == JsonValueKind.String &&
                        bool.TryParse(element.GetString(), out var flag))
                    {
                        value = flag;
                        return true;
                    }

                    error = "Se esperaba un valor booleano";
                    return false;

                case ExcelValueType.Text:
                default:
                    value = element.ValueKind == JsonValueKind.Null
                        ? null
                        : element.ToString();
                    return true;
            }
        }
        catch (Exception ex)
        {
            error = $"No se pudo convertir: {ex.Message}";
            return false;
        }
    }
}
