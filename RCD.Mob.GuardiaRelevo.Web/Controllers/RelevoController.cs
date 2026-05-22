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

    public RelevoController(
        IRelevoService relevoService,
        IPerfilService perfilService,
        ILogger<RelevoController> logger)
    {
        _relevoService = relevoService;
        _perfilService = perfilService;
        _logger = logger;
    }

    // ── GET api/mob/guardiarelevo/relevo/mi-activo ───────────────────────────
    [HttpGet("mi-activo")]
    public async Task<IActionResult> GetMiActivo(CancellationToken ct)
    {
        _logger.LogInformation("GetMiActivo solicitado");

        var superAdminIdClaim =
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
            User.FindFirst("id")?.Value;

        if (!int.TryParse(superAdminIdClaim, out int superAdminId))
        {
            //_logger.LogWarning("GetMiActivo: claim de usuario inválido");
            return Unauthorized();
        }

        //_logger.LogInformation(
        //    "GetMiActivo: usuario autenticado. SuperAdminId={SuperAdminId}",
        //    superAdminId);

        var perfil = await _perfilService.GetBySuperAdminUsuarioIdAsync(superAdminId, ct);
        if (perfil == null)
        {
            //_logger.LogWarning(
            //    "GetMiActivo: perfil no encontrado. SuperAdminId={SuperAdminId}",
            //    superAdminId);

            return Forbid("No tienes un perfil activo en Guardia Relevo.");
        }

        try
        {
            var resultado =
                await _relevoService.ObtenerRelevoActivoParaGuardiaAsync(perfil.Id, ct);

            //_logger.LogInformation(
            //    "GetMiActivo exitoso. PerfilId={PerfilId}",
            //    perfil.Id);

            return Ok(resultado);
        }
        catch (KeyNotFoundException ex)
        {
            //_logger.LogWarning(
            //    ex,
            //    "GetMiActivo: relevo activo no encontrado. PerfilId={PerfilId}",
            //    perfil.Id);

            return NotFound(new { mensaje = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            //_logger.LogError(
            //    ex,
            //    "GetMiActivo: error de negocio. PerfilId={PerfilId}",
            //    perfil.Id);

            return BadRequest(new { mensaje = ex.Message });
        }
        catch (Exception ex)
        {
            //_logger.LogError(
            //    ex,
            //    "GetMiActivo: error inesperado. PerfilId={PerfilId}",
            //    perfil.Id);

            return StatusCode(500, new { mensaje = "Error interno" });
        }
    }

    // ── GET api/mob/guardiarelevo/relevo/{id} ────────────────────────────────
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetDetalle(int id, CancellationToken ct)
    {
        //_logger.LogInformation(
        //    "GetDetalle solicitado. RelevoId={RelevoId}",
        //    id);

        try
        {
            var relevo = await _relevoService.GetRelevoDetalleAsync(id, ct);

            //_logger.LogInformation(
            //    "GetDetalle exitoso. RelevoId={RelevoId}",
            //    id);

            return Ok(relevo);
        }
        catch (KeyNotFoundException ex)
        {
            //_logger.LogWarning(
            //    ex,
            //    "GetDetalle: relevo no encontrado. RelevoId={RelevoId}",
            //    id);

            return NotFound(new { mensaje = ex.Message });
        }
        catch (Exception ex)
        {
            //_logger.LogError(
            //    ex,
            //    "GetDetalle: error inesperado. RelevoId={RelevoId}",
            //    id);

            return StatusCode(500, new { mensaje = "Error interno" });
        }
    }
}