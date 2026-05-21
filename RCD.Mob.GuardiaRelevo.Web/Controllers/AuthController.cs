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
public class AuthController : ControllerBase
{
    private readonly IPerfilService _perfilService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IPerfilService perfilService, ILogger<AuthController> logger)
    {
        _perfilService = perfilService;
        _logger = logger;
    }

    [HttpGet("mi-perfil")]
    public async Task<IActionResult> ObtenerMiPerfil()
    {
        // Validar token maestro
        var esMaestro = User.FindFirst("esMaestro")?.Value == "true";
        if (esMaestro)
            return Forbid("Token maestro no válido para acceder a un proyecto específico.");

        // Obtener SuperAdminUsuarioId
        var superAdminIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                              ?? User.FindFirst("id")?.Value;
        if (!int.TryParse(superAdminIdStr, out int superAdminId))
            return Unauthorized(new { mensaje = "Token inválido o sin identificador de usuario." });

        var nombreRol = User.FindFirst("nombreRol")?.Value ?? string.Empty;
        var plataforma = User.FindFirst("plataforma")?.Value ?? string.Empty;

        if (nombreRol != "Guardia")
            return Forbid($"Rol '{nombreRol}' no autorizado. Solo los guardias pueden usar la app móvil.");

        if (plataforma != "Mobile")
            return Forbid($"Plataforma '{plataforma}' incorrecta. Se esperaba 'Mobile'.");

        var perfilContexto = await _perfilService.ObtenerPerfilContextoAsync(superAdminId);
        if (perfilContexto is null)
            return StatusCode(403, new { mensaje = "No tienes un perfil activo en Guardia Relevo. Contacta al administrador." });

        var nivelRolStr = User.FindFirst("nivelRol")?.Value ?? "0";
        int.TryParse(nivelRolStr, out int nivelRol);

        return Ok(new PerfilContextoDto(
            PerfilId: perfilContexto.PerfilId,
            SuperAdminUsuarioId: perfilContexto.SuperAdminUsuarioId,
            NombreCompleto: perfilContexto.NombreCompleto,
            NombreRol: nombreRol,
            NivelRol: nivelRol,
            Turno: perfilContexto.Turno,
            NumeroEmpleado: perfilContexto.NumeroEmpleado
        ));
    }
}