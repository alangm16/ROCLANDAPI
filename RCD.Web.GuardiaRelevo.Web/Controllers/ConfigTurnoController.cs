using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RCD.Web.GuardiaRelevo.Application.DTOs.ConfigTurno;
using RCD.Web.GuardiaRelevo.Web.Responses;
using RCD.Shared.Kernel.Interfaces;
using RCD.Web.GuardiaRelevo.Application.Interfaces;

namespace RCD.Web.GuardiaRelevo.Web.Controllers;

[ApiController]
[Route("api/guardia-relevo/[controller]")]
[ApiExplorerSettings(GroupName = "web-guardiarelevo")]
[Authorize(Roles = "Gerente, Supervisor")]
public class ConfigTurnoController : ControllerBase
{
    private readonly IConfigTurnoService _service;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<ConfigTurnoController> _logger;

    public ConfigTurnoController(
        IConfigTurnoService service,
        ICurrentUserService currentUser,
        ILogger<ConfigTurnoController> logger)
    {
        _service = service;
        _currentUser = currentUser;
        _logger = logger;
    }

    // ── Lectura (Gerente, Supervisor, Auditor si existiera) ──
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<ConfigTurnoResponse>>> GetById(int id, CancellationToken ct)
    {
        try
        {
            var result = await _service.GetByIdAsync(id, ct);
            return Ok(ApiResponse<ConfigTurnoResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<ConfigTurnoResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error obteniendo ConfigTurno {Id}", id);
            return StatusCode(500, ApiResponse<ConfigTurnoResponse>.Error("Error interno."));
        }
    }

    [HttpGet("activos")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ConfigTurnoSummaryResponse>>>> GetActivos(CancellationToken ct)
    {
        var result = await _service.GetActivosAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<ConfigTurnoSummaryResponse>>.Ok(result));
    }

    // ── Escritura (solo Gerente) ──
    [HttpPost]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<ConfigTurnoResponse>>> Create(
        [FromBody] CrearConfigTurnoRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<ConfigTurnoResponse>.Error("Datos inválidos", ModelStateErrors()));

        try
        {
            var result = await _service.CrearAsync(request, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, ApiResponse<ConfigTurnoResponse>.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse<ConfigTurnoResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creando ConfigTurno");
            return StatusCode(500, ApiResponse<ConfigTurnoResponse>.Error("Error interno."));
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<ConfigTurnoResponse>>> Update(
        int id,
        [FromBody] ActualizarConfigTurnoRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<ConfigTurnoResponse>.Error("Datos inválidos", ModelStateErrors()));

        try
        {
            var result = await _service.ActualizarAsync(id, request, ct);
            return Ok(ApiResponse<ConfigTurnoResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<ConfigTurnoResponse>.Error(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse<ConfigTurnoResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error actualizando ConfigTurno {Id}", id);
            return StatusCode(500, ApiResponse<ConfigTurnoResponse>.Error("Error interno."));
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<object>>> Desactivar(int id, CancellationToken ct)
    {
        try
        {
            await _service.DesactivarAsync(id, ct);
            return Ok(ApiResponse<object>.Ok(null, "Turno desactivado correctamente"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.Error(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse<object>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error desactivando ConfigTurno {Id}", id);
            return StatusCode(500, ApiResponse<object>.Error("Error interno."));
        }
    }

    private List<string> ModelStateErrors() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
}