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
public class RelevoController : ControllerBase
{
    private readonly IRelevoService _service;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<RelevoController> _logger;

    public RelevoController(
        IRelevoService service,
        ICurrentUserService currentUser,
        ILogger<RelevoController> logger)
    {
        _service = service;
        _currentUser = currentUser;
        _logger = logger;
    }

    // ── Relevos ──────────────────────────────────────────────

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<RelevoDetalleResponse>>> GetRelevoDetalle(int id, CancellationToken ct)
    {
        try
        {
            var result = await _service.GetRelevoDetalleAsync(id, ct);
            return Ok(ApiResponse<RelevoDetalleResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<RelevoDetalleResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error obteniendo Relevo {Id}", id);
            return StatusCode(500, ApiResponse<RelevoDetalleResponse>.Error("Error interno."));
        }
    }

    [HttpGet("hoy")]
    public async Task<ActionResult<ApiResponse<RelevoHoyResponse>>> GetRelevoHoy([FromQuery] int configTurnoId, CancellationToken ct)
    {
        var result = await _service.GetRelevoHoyAsync(configTurnoId, ct);
        return Ok(ApiResponse<RelevoHoyResponse>.Ok(result,
            result == null ? "No hay relevo para el turno seleccionado hoy." : "Operación exitosa"));
    }

    [HttpGet("paged")]
    public async Task<ActionResult<ApiResponse<PagedResult<RelevoListResponse>>>> GetRelevosPaged([FromQuery] FiltrarRelevosRequest filtro, CancellationToken ct)
    {
        var result = await _service.GetRelevosPagedAsync(filtro, ct);
        return Ok(ApiResponse<PagedResult<RelevoListResponse>>.Ok(result));
    }

    [HttpPost]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<RelevoDetalleResponse>>> CrearRelevo(
        [FromBody] CrearRelevoRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<RelevoDetalleResponse>.Error("Datos inválidos", ModelStateErrors()));

        try
        {
            var result = await _service.CrearRelevoAsync(request, ct);
            return CreatedAtAction(nameof(GetRelevoDetalle), new { id = result.Id }, ApiResponse<RelevoDetalleResponse>.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse<RelevoDetalleResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creando Relevo");
            return StatusCode(500, ApiResponse<RelevoDetalleResponse>.Error("Error interno."));
        }
    }

    [HttpPatch("{id}/estado")]
    [Authorize(Roles = "Gerente, Supervisor")]
    public async Task<ActionResult<ApiResponse<RelevoDetalleResponse>>> ActualizarEstadoRelevo(
        int id,
        [FromBody] ActualizarEstadoRelevoRequest request,
        CancellationToken ct)
    {
        try
        {
            var result = await _service.ActualizarEstadoRelevoAsync(id, request, ct);
            return Ok(ApiResponse<RelevoDetalleResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<RelevoDetalleResponse>.Error(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<RelevoDetalleResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error actualizando estado del Relevo {Id}", id);
            return StatusCode(500, ApiResponse<RelevoDetalleResponse>.Error("Error interno."));
        }
    }

    // ── Participantes (anidados en Relevo) ───────────────────

    [HttpGet("{relevoId}/participantes")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ParticipanteResponse>>>> GetParticipantesPorRelevo(int relevoId, CancellationToken ct)
    {
        var result = await _service.GetParticipantesPorRelevoAsync(relevoId, ct);
        return Ok(ApiResponse<IReadOnlyList<ParticipanteResponse>>.Ok(result));
    }

    [HttpPost("{relevoId}/participantes")]
    [Authorize(Roles = "Gerente, Supervisor")]
    public async Task<ActionResult<ApiResponse<ParticipanteResponse>>> AsignarParticipante(
        int relevoId,
        [FromBody] AsignarParticipanteRequest request,
        CancellationToken ct)
    {
        if (relevoId != request.RelevoId)
            return BadRequest(ApiResponse<ParticipanteResponse>.Error("El ID del relevo en la URL no coincide con el del cuerpo."));

        try
        {
            var result = await _service.AsignarParticipanteAsync(request, ct);
            return Ok(ApiResponse<ParticipanteResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<ParticipanteResponse>.Error(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse<ParticipanteResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error asignando participante a relevo {RelevoId}", relevoId);
            return StatusCode(500, ApiResponse<ParticipanteResponse>.Error("Error interno."));
        }
    }

    [HttpPut("participantes/{participanteId}/iniciar")]
    [Authorize(Roles = "Gerente, Supervisor")]
    public async Task<ActionResult<ApiResponse<ParticipanteResponse>>> IniciarParticipante(
        int participanteId,
        [FromBody] IniciarParticipanteRequest request,
        CancellationToken ct)
    {
        try
        {
            var result = await _service.IniciarParticipanteAsync(participanteId, request, ct);
            return Ok(ApiResponse<ParticipanteResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<ParticipanteResponse>.Error(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<ParticipanteResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error iniciando participante {Id}", participanteId);
            return StatusCode(500, ApiResponse<ParticipanteResponse>.Error("Error interno."));
        }
    }

    [HttpPut("participantes/{participanteId}/cerrar")]
    [Authorize(Roles = "Gerente, Supervisor")]
    public async Task<ActionResult<ApiResponse<ParticipanteResponse>>> CerrarParticipante(
        int participanteId,
        [FromBody] CerrarParticipanteRequest request,
        CancellationToken ct)
    {
        try
        {
            var result = await _service.CerrarParticipanteAsync(participanteId, request, ct);
            return Ok(ApiResponse<ParticipanteResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<ParticipanteResponse>.Error(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<ParticipanteResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cerrando participante {Id}", participanteId);
            return StatusCode(500, ApiResponse<ParticipanteResponse>.Error("Error interno."));
        }
    }

    private List<string> ModelStateErrors() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
}