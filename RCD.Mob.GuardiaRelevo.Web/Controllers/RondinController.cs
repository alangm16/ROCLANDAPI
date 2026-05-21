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
public class RondinController : ControllerBase
{
    private readonly IRondinService _rondinService;
    private readonly IPerfilService _perfilService;
    private readonly ILogger<RondinController> _logger;

    public RondinController(IRondinService rondinService, IPerfilService perfilService, ILogger<RondinController> logger)
    {
        _rondinService = rondinService;
        _perfilService = perfilService;
        _logger = logger;
    }

    // ── POST /rondin/iniciar ─────────────────────────────────────────────────
    [HttpPost("iniciar")]
    public async Task<IActionResult> IniciarRondin(CancellationToken ct)
    {
        var superAdminIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("id")?.Value;
        if (!int.TryParse(superAdminIdClaim, out int superAdminId))
            return Unauthorized();

        var perfil = await _perfilService.GetBySuperAdminUsuarioIdAsync(superAdminId, ct);
        if (perfil == null)
            return Forbid("Perfil no encontrado.");

        var resultado = await _rondinService.IniciarRondinAutomaticoAsync(perfil.Id, ct);
        if (!resultado.Exito)
            return BadRequest(new { mensaje = resultado.Mensaje, codigo = resultado.CodigoRetorno });

        return Ok(resultado);
    }

    // ── POST /rondin/{participanteId}/respuesta ──────────────────────────────
    [HttpPost("{participanteId:int}/respuesta")]
    public async Task<IActionResult> GuardarRespuesta(int participanteId, [FromBody] GuardarRespuestaRequest request, CancellationToken ct)
    {
        try
        {
            // Ajuste: pasar null para creadoPor (5º parámetro) y luego ct (6º)
            var resultado = await _rondinService.GuardarRespuestaAsync(
                participanteId,
                request.PuntoId,
                request.Respuesta,
                request.Comentario,
                null,      // creadoPor
                ct);       // cancellationToken

            if (!resultado.Exito)
                return BadRequest(new { mensaje = resultado.Mensaje });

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

    // ── POST /rondin/{participanteId}/completar ──────────────────────────────
    [HttpPost("{participanteId:int}/completar")]
    public async Task<IActionResult> CompletarRondin(int participanteId, [FromBody] CompletarRondinRequest request, CancellationToken ct)
    {
        try
        {
            // Ajuste: pasar null para modificadoPor (4º parámetro) y luego ct (5º)
            var resultado = await _rondinService.CompletarRondinAsync(
                participanteId,
                request.FirmaBase64,
                request.Observaciones,
                null,      // modificadoPor
                ct);       // cancellationToken

            if (!resultado.Exito)
                return BadRequest(new { mensaje = resultado.Mensaje });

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

// DTO auxiliar para la solicitud de completar rondín (no estaba en los DTOs originales)
public class CompletarRondinRequest
{
    public string? FirmaBase64 { get; set; }
    public string? Observaciones { get; set; }
}