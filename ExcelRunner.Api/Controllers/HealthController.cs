using ExcelRunner.Application.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace ExcelRunner.Api.Controllers;

[ApiController]
[Route("health")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    public ActionResult<ApiResponse<HealthResponseDto>> Get()
    {
        var payload = new HealthResponseDto();
        return Ok(ApiResponse<HealthResponseDto>.Ok(payload));
    }
}
