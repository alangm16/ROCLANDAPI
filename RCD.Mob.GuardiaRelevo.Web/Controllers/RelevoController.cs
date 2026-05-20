using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RCD.Web.GuardiaRelevo.Application.DTOs.Relevo;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Domain.Models.Entities;
using RCD.Web.GuardiaRelevo.Infrastructure.Services;
using System.Security.Claims;

namespace RCD.Mob.GuardiaRelevo.Web.Controllers;

[ApiController]
[Route("api/mob/guardiarelevo/[controller]")]
[ApiExplorerSettings(GroupName = "mobile-guardiarelevo")]
[Authorize(Policy = "GuardiaRelevoMobilePolicy")]
public class RelevoController : ControllerBase
{
    private readonly IRelevoService _relevoService;
    private readonly IPerfilService _perfilService;
    private readonly IConfigTurnoService _configTurnoService;
    private readonly IParticipanteService _participanteService;
    private readonly ILogger<RelevoController> _logger;

    public RelevoController(IRelevoService relevoService, IPerfilService perfilService, IConfigTurnoService configTurnoService, IParticipanteService participanteService, ILogger<RelevoController> logger)
    {
        _relevoService = relevoService;
        _perfilService = perfilService;
        _configTurnoService = configTurnoService;
        _participanteService = participanteService;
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

    /// <summary>
    /// Obtiene o crea el relevo activo del guardia autenticado.
    /// Calcula automáticamente su rol (Saliente/Entrante) según la hora actual.
    /// Devuelve toda la información necesaria para que la app móvil inicie el checklist.
    /// </summary>
    [HttpGet("mi-activo")]
    public async Task<IActionResult> GetMiActivo(CancellationToken ct)
    {
        // Obtener el perfil del guardia autenticado
        var superAdminIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("id")?.Value;
        if (!int.TryParse(superAdminIdClaim, out int superAdminId))
            return Unauthorized();

        var perfil = await _perfilService.GetBySuperAdminUsuarioIdAsync(superAdminId, ct);
        if (perfil == null)
            return Forbid("No tienes un perfil activo en Guardia Relevo.");

        try
        {
            var resultado = await _relevoService.ObtenerRelevoActivoParaGuardiaAsync(perfil.Id, ct);
            return Ok(resultado);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { mensaje = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }
}
