using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RCD.Web.TruckCheck.Application.DTOs;
using System.Security.Claims;

namespace RCD.Web.TruckCheck.Web.Controllers
{
    [ApiController]
    [Route("api/web/truckcheck/[controller]")]
    [ApiExplorerSettings(GroupName = "web-truckcheck")]
    public class AuthController : ControllerBase
    {
        [HttpGet("mi-perfil")]
        [Authorize] // Si llega aquí, el token ya fue validado por el middleware de .NET
        public IActionResult ObtenerMiPerfil()
        {
            // 1. Validar que NO sea un token maestro (el token maestro es solo para administrar el SuperAdmin)
            var esMaestro = User.FindFirst("esMaestro")?.Value == "true";
            if (esMaestro)
                return Forbid("Token maestro no válido para operar un proyecto específico.");

            // 2. Extraer el ID de usuario
            var subClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(subClaim) || !int.TryParse(subClaim, out int superAdminId))
                return Unauthorized(new { mensaje = "Token inválido o sin identificador de usuario." });

            // 3. Extraer el resto de la información del Token de SuperAdmin
            // Asegúrate de que los nombres de los claims coincidan con lo que genera tu AuthService en SuperAdmin
            var username = User.FindFirst("username")?.Value ?? string.Empty;
            var nombreRol = User.FindFirst("nombreRol")?.Value ?? string.Empty;
            var plataforma = User.FindFirst("plataforma")?.Value ?? string.Empty;
            var nivelRolStr = User.FindFirst("nivelRol")?.Value ?? "0";
            int.TryParse(nivelRolStr, out int nivelRol);

            // 4. (Opcional) Filtrar por plataforma si este endpoint es exclusivo de Web
            if (plataforma != "Web")
                return Forbid($"Plataforma '{plataforma}' no permitida en este endpoint.");

            // 5. Retornar los datos directamente al frontend para que arme su UI
            return Ok(new PerfilContextoDto
            {
                SuperAdminUsuarioId = superAdminId,
                Username = username,
                NombreRol = nombreRol,
                NivelRol = nivelRol,
                Plataforma = plataforma
            });
        }
    }
}