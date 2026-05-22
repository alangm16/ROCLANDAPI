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

    public RondinController(
        IRondinService rondinService,
        IPerfilService perfilService,
        ILogger<RondinController> logger)
    {
        _rondinService = rondinService;
        _perfilService = perfilService;
        _logger = logger;
    }

    // ── POST api/mob/guardiarelevo/rondin/iniciar ─────────────────────────────
    [HttpPost("iniciar")]
    public async Task<IActionResult> IniciarRondin(CancellationToken ct)
    {
        //_logger.LogInformation("IniciarRondin solicitado");

        var superAdminIdClaim =
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
            User.FindFirst("id")?.Value;

        if (!int.TryParse(superAdminIdClaim, out int superAdminId))
        {
            //_logger.LogWarning("IniciarRondin: claim de usuario inválido");
            return Unauthorized();
        }

        //_logger.LogInformation("Usuario autenticado: SuperAdminId={SuperAdminId}", superAdminId);

        var perfil = await _perfilService.GetBySuperAdminUsuarioIdAsync(superAdminId, ct);
        if (perfil == null)
        {
            //_logger.LogWarning(
            //    "IniciarRondin: perfil no encontrado para SuperAdminId={SuperAdminId}",
            //    superAdminId);

            return Forbid("Perfil no encontrado.");
        }

        var resultado = await _rondinService.IniciarRondinAutomaticoAsync(perfil.Id, ct);

        if (!resultado.Exito)
        {
            //_logger.LogWarning(
            //    "IniciarRondin falló. PerfilId={PerfilId}, Codigo={Codigo}, Mensaje={Mensaje}",
            //    perfil.Id,
            //    resultado.CodigoRetorno,
            //    resultado.Mensaje);

            return BadRequest(new
            {
                mensaje = resultado.Mensaje,
                codigo = resultado.CodigoRetorno
            });
        }

        //_logger.LogInformation(
        //    "Rondín iniciado correctamente. PerfilId={PerfilId}",
        //    perfil.Id);

        return Ok(resultado);
    }

    // ── POST api/mob/guardiarelevo/rondin/{participanteId}/respuesta ──────────
    [HttpPost("{participanteId:int}/respuesta")]
    public async Task<IActionResult> GuardarRespuesta(
        int participanteId,
        [FromBody] GuardarRespuestaRequest request,
        CancellationToken ct)
    {
        //_logger.LogInformation(
        //    "GuardarRespuesta solicitado. ParticipanteId={ParticipanteId}, PuntoId={PuntoId}",
        //    participanteId,
        //    request.PuntoId);

        try
        {
            var resultado = await _rondinService.GuardarRespuestaAsync(
                participanteId,
                request.PuntoId,
                request.Respuesta,
                request.Comentario,
                null,
                ct);

            if (!resultado.Exito)
            {
                //_logger.LogWarning(
                //    "GuardarRespuesta falló. ParticipanteId={ParticipanteId}, Mensaje={Mensaje}",
                //    participanteId,
                //    resultado.Mensaje);

                return BadRequest(new { mensaje = resultado.Mensaje });
            }

            //_logger.LogInformation(
            //    "Respuesta guardada correctamente. ParticipanteId={ParticipanteId}",
            //    participanteId);

            return Ok(resultado);
        }
        catch (KeyNotFoundException ex)
        {
            //_logger.LogWarning(
            //    ex,
            //    "GuardarRespuesta: recurso no encontrado. ParticipanteId={ParticipanteId}",
            //    participanteId);

            return NotFound(new { mensaje = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            //_logger.LogWarning(
            //    ex,
            //    "GuardarRespuesta: operación inválida. ParticipanteId={ParticipanteId}",
            //    participanteId);

            return BadRequest(new { mensaje = ex.Message });
        }
        catch (Exception ex)
        {
            //_logger.LogError(
            //    ex,
            //    "GuardarRespuesta: error inesperado. ParticipanteId={ParticipanteId}",
            //    participanteId);

            return StatusCode(500, new { mensaje = "Error interno" });
        }
    }

    // ── POST api/mob/guardiarelevo/rondin/{participanteId}/completar ──────────
    [HttpPost("{participanteId:int}/completar")]
    public async Task<IActionResult> CompletarRondin(
        int participanteId,
        [FromBody] CompletarRondinRequest request,
        CancellationToken ct)
    {
        //_logger.LogInformation(
        //    "CompletarRondin solicitado. ParticipanteId={ParticipanteId}",
        //    participanteId);

        try
        {
            var resultado = await _rondinService.CompletarRondinAsync(
                participanteId,
                request.FirmaBase64,
                request.Observaciones,
                null,
                ct);

            if (!resultado.Exito)
            {
                //_logger.LogWarning(
                //    "CompletarRondin falló. ParticipanteId={ParticipanteId}, Codigo={Codigo}, Mensaje={Mensaje}",
                //    participanteId,
                //    resultado.CodigoRetorno,
                //    resultado.Mensaje);

                return BadRequest(new
                {
                    mensaje = resultado.Mensaje,
                    codigo = resultado.CodigoRetorno
                });
            }

            //_logger.LogInformation(
            //    "Rondín completado correctamente. ParticipanteId={ParticipanteId}",
            //    participanteId);

            return Ok(resultado);
        }
        catch (Exception ex)
        {
            //_logger.LogError(
            //    ex,
            //    "Error completando rondín. ParticipanteId={ParticipanteId}",
            //    participanteId);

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