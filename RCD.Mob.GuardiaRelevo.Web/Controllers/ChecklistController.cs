using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RCD.Web.GuardiaRelevo.Application.DTOs.ChecklistPunto;
using RCD.Web.GuardiaRelevo.Application.DTOs.ChecklistRespuesta;
using RCD.Web.GuardiaRelevo.Application.Interfaces;

namespace RCD.Mob.GuardiaRelevo.Web.Controllers;

[ApiController]
[Route("api/mob/guardia-relevo/[controller]")]
[ApiExplorerSettings(GroupName = "mobile-guardiarelevo")]
[Authorize(Policy = "GuardiaRelevoMobilePolicy")]
public class ChecklistController : ControllerBase
{
    private readonly IChecklistPuntoService _puntoService;
    private readonly IChecklistRespuestaService _respuestaService;
    private readonly ILogger<ChecklistController> _logger;

    public ChecklistController(
        IChecklistPuntoService puntoService,
        IChecklistRespuestaService respuestaService,
        ILogger<ChecklistController> logger)
    {
        _puntoService = puntoService;
        _respuestaService = respuestaService;
        _logger = logger;
    }

    // ── PUNTOS ────────────────────────────────────────────────────────────────

    // ── GET /checklist/puntos ─────────────────────────────────────────────────
    /// <summary>
    /// Devuelve todos los puntos activos agrupados por categoría.
    /// Alimenta el formulario del checklist en la app.
    /// </summary>
    [HttpGet("puntos")]
    public async Task<IActionResult> GetAgrupadosPorCategoria(CancellationToken ct)
    {
        var puntos = await _puntoService.GetAgrupadosPorCategoriaAsync(ct);
        return Ok(puntos);
    }

    // ── RESPUESTAS ────────────────────────────────────────────────────────────

    // ── GET /checklist/respuestas/{participanteId} ────────────────────────────
    /// <summary>
    /// Devuelve todas las respuestas registradas por un participante.
    /// Útil para recargar el estado del formulario si el guardia cierra y reabre la app.
    /// </summary>
    [HttpGet("respuestas/{participanteId:int}")]
    public async Task<IActionResult> GetPorParticipante(int participanteId, CancellationToken ct)
    {
        var respuestas = await _respuestaService.GetPorParticipanteAsync(participanteId, ct);
        return Ok(respuestas);
    }

    // ── POST /checklist/respuestas/{participanteId} ───────────────────────────
    /// <summary>
    /// Guarda o actualiza la respuesta de un punto individual durante el turno.
    /// El participante debe estar en estado EnCurso.
    /// </summary>
    [HttpPost("respuestas/{participanteId:int}")]
    public async Task<IActionResult> GuardarRespuesta(
        int participanteId,
        [FromBody] GuardarRespuestaRequest request,
        CancellationToken ct)
    {
        try
        {
            var respuesta = await _respuestaService.GuardarAsync(participanteId, request, ct);
            return Ok(respuesta);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Participante {Id} no encontrado al guardar respuesta.", participanteId);
            return NotFound(new { mensaje = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "No se pudo guardar respuesta para participante {Id}.", participanteId);
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    // ── GET /checklist/discrepancias/{relevoId} ───────────────────────────────
    /// <summary>
    /// Devuelve la comparativa de respuestas entre saliente y entrante.
    /// Marca los puntos donde hubo discrepancia (uno OK y el otro No OK).
    /// </summary>
    [HttpGet("discrepancias/{relevoId:int}")]
    public async Task<IActionResult> GetDiscrepancias(int relevoId, CancellationToken ct)
    {
        var discrepancias = await _respuestaService.GetDiscrepanciasAsync(relevoId, ct);
        return Ok(discrepancias);
    }
}
