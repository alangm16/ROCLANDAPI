using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RCD.Web.GuardiaRelevo.Application.DTOs.Common;
using RCD.Web.GuardiaRelevo.Application.DTOs.Participante;
using RCD.Web.GuardiaRelevo.Application.DTOs.Relevo;
using RCD.Web.GuardiaRelevo.Web.Responses;
using RCD.Shared.Kernel.Interfaces;
using RCD.Web.GuardiaRelevo.Application.Interfaces;

namespace RCD.Web.GuardiaRelevo.Web.Controllers;

[ApiController]
[Route("api/guardia-relevo/[controller]")]
[ApiExplorerSettings(GroupName = "web-guardiarelevo")]
[Authorize(Roles = "Gerente, Supervisor")]
public class RelevoController : ControllerBase
{
    private readonly IRelevoService _relevoService;
    private readonly IParticipanteService _participanteService;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<RelevoController> _logger;

    public RelevoController(
        IRelevoService relevoService,
        IParticipanteService participanteService,
        ICurrentUserService currentUser,
        ILogger<RelevoController> logger)
    {
        _relevoService = relevoService;
        _participanteService = participanteService;
        _currentUser = currentUser;
        _logger = logger;
    }

    // ── Relevos ──────────────────────────────────────────────────────────────

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<RelevoDetalleResponse>>> GetDetalle(int id, CancellationToken ct)
    {
        try
        {
            var result = await _relevoService.GetDetalleAsync(id, ct);
            return Ok(ApiResponse<RelevoDetalleResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<RelevoDetalleResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error obteniendo Relevo {Id}", id);
            return StatusCode(500, ApiResponse<RelevoDetalleResponse>.Error("Error interno del servidor."));
        }
    }

    [HttpGet("hoy")]
    public async Task<ActionResult<ApiResponse<RelevoHoyResponse>>> GetHoy([FromQuery] int configTurnoId, CancellationToken ct)
    {
        var result = await _relevoService.GetHoyAsync(configTurnoId, ct);
        if (result == null)
            return NotFound(ApiResponse<RelevoHoyResponse>.Error("No hay relevo para el turno seleccionado hoy."));
        return Ok(ApiResponse<RelevoHoyResponse>.Ok(result));
    }

    [HttpGet("paged")]
    public async Task<ActionResult<ApiResponse<PagedResult<RelevoListResponse>>>> GetPaged([FromQuery] FiltrarRelevosRequest filtro, CancellationToken ct)
    {
        var result = await _relevoService.GetPagedAsync(filtro, ct);
        return Ok(ApiResponse<PagedResult<RelevoListResponse>>.Ok(result));
    }

    [HttpPost]
    [Authorize(Roles = "Gerente")] // Solo Gerente puede crear relevos manualmente
    public async Task<ActionResult<ApiResponse<RelevoDetalleResponse>>> Create(
        [FromBody] CrearRelevoRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<RelevoDetalleResponse>.Error("Datos inválidos", ModelStateErrors()));

        try
        {
            var result = await _relevoService.CrearAsync(request, ct);
            return CreatedAtAction(nameof(GetDetalle), new { id = result.Id }, ApiResponse<RelevoDetalleResponse>.Ok(result));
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
    [Authorize(Roles = "Gerente, Supervisor")] // Cambio de estado permitido a supervisores
    public async Task<ActionResult<ApiResponse<RelevoDetalleResponse>>> UpdateEstado(
        int id,
        [FromBody] ActualizarEstadoRelevoRequest request,
        CancellationToken ct)
    {
        try
        {
            var result = await _relevoService.ActualizarEstadoAsync(id, request, ct);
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

    // ── Participantes anidados en Relevo ──────────────────────────────────────

    [HttpGet("{relevoId}/participantes")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ParticipanteResponse>>>> GetParticipantesPorRelevo(int relevoId, CancellationToken ct)
    {
        var result = await _participanteService.GetPorRelevoAsync(relevoId, ct);
        return Ok(ApiResponse<IReadOnlyList<ParticipanteResponse>>.Ok(result));
    }

    [HttpPost("{relevoId}/participantes")]
    [Authorize(Roles = "Gerente, Supervisor")] // Asignación permitida a supervisores
    public async Task<ActionResult<ApiResponse<ParticipanteResponse>>> AsignarParticipante(
        int relevoId,
        [FromBody] AsignarParticipanteRequest request,
        CancellationToken ct)
    {
        if (relevoId != request.RelevoId)
            return BadRequest(ApiResponse<ParticipanteResponse>.Error("El ID del relevo en la URL no coincide con el del cuerpo."));

        try
        {
            var result = await _participanteService.AsignarAsync(request, ct);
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

    // ── Nota: Iniciar/Cerrar participante normalmente lo hará el propio guardia desde el controlador móvil.
    // Aquí los dejamos por si se requiere desde el panel web, pero se restringen a Gerente/Supervisor.
    [HttpPut("participantes/{participanteId}/iniciar")]
    [Authorize(Roles = "Gerente, Supervisor")]
    public async Task<ActionResult<ApiResponse<ParticipanteResponse>>> IniciarParticipante(
        int participanteId,
        [FromBody] IniciarParticipanteRequest request,
        CancellationToken ct)
    {
        try
        {
            var result = await _participanteService.IniciarAsync(participanteId, request, ct);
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
            var result = await _participanteService.CerrarAsync(participanteId, request, ct);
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