using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RCD.Web.GuardiaRelevo.Application.DTOs;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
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
    private readonly ILogger<RelevoController> _logger;

    public RelevoController(IRelevoService relevoService, IPerfilService perfilService, ILogger<RelevoController> logger)
    {
        _relevoService = relevoService;
        _perfilService = perfilService;
        _logger = logger;
    }

    // ── GET /relevo/mi-activo ───────────────────────────────────────────────
    /// <summary>
    /// Obtiene el relevo activo para el guardia autenticado, calculando su rol (saliente/entrante)
    /// según la hora local y la asignación base vigente.
    /// </summary>
    [HttpGet("mi-activo")]
    public async Task<IActionResult> GetMiActivo(CancellationToken ct)
    {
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

    // ── GET /relevo/{id} ────────────────────────────────────────────────────
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetDetalle(int id, CancellationToken ct)
    {
        try
        {
            var relevo = await _relevoService.GetRelevoDetalleAsync(id, ct);
            return Ok(relevo);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Relevo {Id} no encontrado.", id);
            return NotFound(new { mensaje = ex.Message });
        }
    }
}