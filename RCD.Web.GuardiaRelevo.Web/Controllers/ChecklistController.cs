using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RCD.Web.GuardiaRelevo.Web.Responses;
using RCD.Shared.Kernel.Interfaces;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Application.DTOs;

namespace RCD.Web.GuardiaRelevo.Web.Controllers;

[ApiController]
[Route("api/guardia-relevo/[controller]")]
[ApiExplorerSettings(GroupName = "web-guardiarelevo")]
[Authorize(Roles = "Gerente, Supervisor")]
public class ChecklistController : ControllerBase
{
    private readonly IChecklistService _service;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<ChecklistController> _logger;

    public ChecklistController(
        IChecklistService service,
        ICurrentUserService currentUser,
        ILogger<ChecklistController> logger)
    {
        _service = service;
        _currentUser = currentUser;
        _logger = logger;
    }

    // ──────────────────────────────────────────────────────────
    //  PUNTOS
    // ──────────────────────────────────────────────────────────

    [HttpGet("puntos/{id}")]
    public async Task<ActionResult<ApiResponse<ChecklistPuntoResponse>>> GetPuntoById(int id, CancellationToken ct)
    {
        try
        {
            var result = await _service.GetPuntoByIdAsync(id, ct);
            return Ok(ApiResponse<ChecklistPuntoResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<ChecklistPuntoResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error obteniendo ChecklistPunto {Id}", id);
            return StatusCode(500, ApiResponse<ChecklistPuntoResponse>.Error("Error interno."));
        }
    }

    [HttpGet("puntos/activos")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ChecklistPuntoResponse>>>> GetPuntosActivos(CancellationToken ct)
    {
        var result = await _service.GetPuntosActivosAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<ChecklistPuntoResponse>>.Ok(result));
    }

    [HttpGet("puntos/agrupados")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ChecklistPuntosPorCategoriaResponse>>>> GetPuntosAgrupados(CancellationToken ct)
    {
        var result = await _service.GetPuntosAgrupadosPorCategoriaAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<ChecklistPuntosPorCategoriaResponse>>.Ok(result));
    }

    [HttpPost("puntos")]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<ChecklistPuntoResponse>>> CrearPunto(
        [FromBody] CrearChecklistPuntoRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<ChecklistPuntoResponse>.Error("Datos inválidos", ModelStateErrors()));

        try
        {
            var result = await _service.CrearPuntoAsync(request, ct);
            return CreatedAtAction(nameof(GetPuntoById), new { id = result.Id }, ApiResponse<ChecklistPuntoResponse>.Ok(result));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creando ChecklistPunto");
            return StatusCode(500, ApiResponse<ChecklistPuntoResponse>.Error("Error interno."));
        }
    }

    [HttpPut("puntos/{id}")]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<ChecklistPuntoResponse>>> ActualizarPunto(
        int id,
        [FromBody] ActualizarChecklistPuntoRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<ChecklistPuntoResponse>.Error("Datos inválidos", ModelStateErrors()));

        try
        {
            var result = await _service.ActualizarPuntoAsync(id, request, ct);
            return Ok(ApiResponse<ChecklistPuntoResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<ChecklistPuntoResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error actualizando ChecklistPunto {Id}", id);
            return StatusCode(500, ApiResponse<ChecklistPuntoResponse>.Error("Error interno."));
        }
    }

    [HttpPatch("puntos/reordenar")]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<object>>> ReordenarPuntos(
        [FromBody] ReordenarChecklistPuntosRequest request,
        CancellationToken ct)
    {
        try
        {
            await _service.ReordenarPuntosAsync(request, ct);
            return Ok(ApiResponse<object>.Ok(null, "Orden actualizado correctamente"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reordenando ChecklistPuntos");
            return StatusCode(500, ApiResponse<object>.Error("Error interno."));
        }
    }

    [HttpDelete("puntos/{id}")]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<object>>> DesactivarPunto(int id, CancellationToken ct)
    {
        try
        {
            await _service.DesactivarPuntoAsync(id, ct);
            return Ok(ApiResponse<object>.Ok(null, "Punto desactivado correctamente"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error desactivando ChecklistPunto {Id}", id);
            return StatusCode(500, ApiResponse<object>.Error("Error interno."));
        }
    }

    // ──────────────────────────────────────────────────────────
    //  RESPUESTAS Y DISCREPANCIAS (solo consulta)
    // ──────────────────────────────────────────────────────────

    [HttpGet("respuestas/participante/{participanteId}")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ChecklistRespuestaResponse>>>> GetRespuestasPorParticipante(
        int participanteId, CancellationToken ct)
    {
        var result = await _service.GetRespuestasPorParticipanteAsync(participanteId, ct);
        return Ok(ApiResponse<IReadOnlyList<ChecklistRespuestaResponse>>.Ok(result));
    }

    [HttpGet("discrepancias/relevo/{relevoId}")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<DiscrepanciaRespuestaResponse>>>> GetDiscrepanciasPorRelevo(
        int relevoId, CancellationToken ct)
    {
        var result = await _service.GetDiscrepanciasPorRelevoAsync(relevoId, ct);
        return Ok(ApiResponse<IReadOnlyList<DiscrepanciaRespuestaResponse>>.Ok(result));
    }

    private List<string> ModelStateErrors() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
}