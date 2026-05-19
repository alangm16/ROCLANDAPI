using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RCD.Web.GuardiaRelevo.Application.DTOs.Relevo;
using RCD.Web.GuardiaRelevo.Application.Interfaces;

namespace RCD.Mob.GuardiaRelevo.Web.Controllers;

[ApiController]
[Route("api/mob/guardia-relevo/[controller]")]
[ApiExplorerSettings(GroupName = "mobile-guardiarelevo")]
[Authorize(Policy = "GuardiaRelevoMobilePolicy")]
public class RelevoController : ControllerBase
{
    private readonly IRelevoService _relevoService;
    private readonly ILogger<RelevoController> _logger;

    public RelevoController(IRelevoService relevoService, ILogger<RelevoController> logger)
    {
        _relevoService = relevoService;
        _logger = logger;
    }

    // ── GET /relevo/hoy?configTurnoId=1 ──────────────────────────────────────
    /// <summary>
    /// Devuelve el relevo activo del día para un turno dado.
    /// Alimenta la pantalla principal "Hoy" del guardia.
    /// </summary>
    [HttpGet("hoy")]
    public async Task<IActionResult> GetHoy(
        [FromQuery] int configTurnoId,
        CancellationToken ct)
    {
        var relevo = await _relevoService.GetHoyAsync(configTurnoId, ct);

        if (relevo is null)
            return NoContent();

        return Ok(relevo);
    }

    // ── GET /relevo/{id} ─────────────────────────────────────────────────────
    /// <summary>
    /// Devuelve el detalle completo de un relevo: participantes, checklist e incidencias.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetDetalle(int id, CancellationToken ct)
    {
        try
        {
            var relevo = await _relevoService.GetDetalleAsync(id, ct);
            return Ok(relevo);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Relevo {Id} no encontrado.", id);
            return NotFound(new { mensaje = ex.Message });
        }
    }

    // ── GET /relevo ───────────────────────────────────────────────────────────
    /// <summary>
    /// Historial paginado de relevos con filtros opcionales.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetPaged(
        [FromQuery] FiltrarRelevosRequest filtro,
        CancellationToken ct)
    {
        var resultado = await _relevoService.GetPagedAsync(filtro, ct);
        return Ok(resultado);
    }
}
