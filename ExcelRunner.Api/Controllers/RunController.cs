using ExcelRunner.Application.Contracts;
using ExcelRunner.Application.Dtos;
using ExcelRunner.Domain.Models;
using Microsoft.AspNetCore.Mvc;

namespace ExcelRunner.Api.Controllers;

[ApiController]
[Route("")]
public sealed class RunController : ControllerBase
{
    private readonly ITemplateRunner _runner;
    private readonly ILogger<RunController> _logger;

    public RunController(ITemplateRunner runner, ILogger<RunController> logger)
    {
        _runner = runner;
        _logger = logger;
    }

    [HttpPost("run")]
    public async Task<ActionResult<ApiResponse<RunResponseDto>>> RunAsync(
        [FromBody] RunRequestDto request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Procesando plantilla con {InputCount} inputs", request.Inputs.Count);
        var result = await _runner.RunAsync(request, cancellationToken);

        var response = new RunResponseDto
        {
            Outputs = result.Outputs,
            Errors = result.Errors.Select(MapError).ToList(),
            Detail = request.IncludeDetail ? result.Detail : null
        };

        if (!result.Success)
        {
            var message = result.ErrorMessage ?? "Error al ejecutar plantilla";
            return BadRequest(ApiResponse<RunResponseDto>.Fail(response.Errors, message));
        }

        return Ok(ApiResponse<RunResponseDto>.Ok(response, "Plantilla recalculada"));
    }

    private static FieldErrorDto MapError(ExcelFieldError error) =>
        new()
        {
            Field = error.Field,
            Message = error.Message,
            Detail = error.Detail
        };
}
