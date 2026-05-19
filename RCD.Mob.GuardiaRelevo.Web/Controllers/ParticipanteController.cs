using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RCD.Web.GuardiaRelevo.Application.DTOs.Participante;
using RCD.Web.GuardiaRelevo.Application.Interfaces;

namespace RCD.Mob.GuardiaRelevo.Web.Controllers;

[ApiController]
[Route("api/mob/guardia-relevo/[controller]")]
[ApiExplorerSettings(GroupName = "mobile-guardiarelevo")]
[Authorize(Policy = "GuardiaRelevoMobilePolicy")]
public class ParticipanteController : ControllerBase
{
    private readonly IParticipanteService _participanteService;
    private readonly ILogger<ParticipanteController> _logger;

    public ParticipanteController(
        IParticipanteService participanteService,
        ILogger<ParticipanteController> logger)
    {
        _participanteService = participanteService;
        _logger = logger;
    }

    // ── GET /participante/{id} ────────────────────────────────────────────────
    /// <summary>
    /// Devuelve el detalle completo de un participante, incluyendo sus respuestas de checklist.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetDetalle(int id, CancellationToken ct)
    {
        try
        {
            var participante = await _participanteService.GetDetalleAsync(id, ct);
            return Ok(participante);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Participante {Id} no encontrado.", id);
            return NotFound(new { mensaje = ex.Message });
        }
    }

    // ── POST /participante/{id}/iniciar ───────────────────────────────────────
    /// <summary>
    /// Inicia el turno del participante.
    /// Valida que la hora actual esté dentro de la ventana configurada.
    /// Cambia estado: Pendiente → EnCurso.
    /// </summary>
    [HttpPost("{id:int}/iniciar")]
    public async Task<IActionResult> Iniciar(
        int id,
        [FromBody] IniciarParticipanteRequest request,
        CancellationToken ct)
    {
        try
        {
            var participante = await _participanteService.IniciarAsync(id, request, ct);
            return Ok(participante);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Participante {Id} no encontrado al iniciar.", id);
            return NotFound(new { mensaje = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "No se pudo iniciar el participante {Id}.", id);
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    // ── POST /participante/{id}/cerrar ────────────────────────────────────────
    /// <summary>
    /// Cierra el turno del participante: guarda respuestas del checklist en batch,
    /// registra la firma y genera incidencias automáticamente.
    /// Cambia estado: EnCurso → Completado.
    /// </summary>
    [HttpPost("{id:int}/cerrar")]
    public async Task<IActionResult> Cerrar(
        int id,
        [FromBody] CerrarParticipanteRequest request,
        CancellationToken ct)
    {
        try
        {
            var participante = await _participanteService.CerrarAsync(id, request, ct);
            return Ok(participante);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Participante {Id} no encontrado al cerrar.", id);
            return NotFound(new { mensaje = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "No se pudo cerrar el participante {Id}.", id);
            return BadRequest(new { mensaje = ex.Message });
        }
    }
}
