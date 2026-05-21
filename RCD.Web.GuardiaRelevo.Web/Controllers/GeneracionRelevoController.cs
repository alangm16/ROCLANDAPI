using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RCD.Web.GuardiaRelevo.Web.Responses;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Application.DTOs;

namespace RCD.Web.GuardiaRelevo.Web.Controllers;

[ApiController]
[Route("api/guardia-relevo/[controller]")]
[ApiExplorerSettings(GroupName = "web-guardiarelevo")]
[Authorize(Roles = "Gerente")]
public class GeneracionRelevoController : ControllerBase
{
    private readonly IGeneracionRelevoService _service;
    private readonly ILogger<GeneracionRelevoController> _logger;

    public GeneracionRelevoController(
        IGeneracionRelevoService service,
        ILogger<GeneracionRelevoController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpPost("generar-dia")]
    public async Task<ActionResult<ApiResponse<GeneracionDtos>>> GenerarRelevosDia([FromQuery] DateOnly? fecha, CancellationToken ct)
    {
        try
        {
            var result = await _service.GenerarRelevosDiaAsync(fecha, ct);
            return Ok(ApiResponse<GeneracionDtos>.Ok(result));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generando relevos para fecha {Fecha}", fecha);
            return StatusCode(500, ApiResponse<GeneracionDtos>.Error("Error interno."));
        }
    }
}