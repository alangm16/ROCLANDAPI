using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RCD.Web.TruckCheck.Application.DTOs;
using System.Security.Claims;

namespace RCD.Mob.TruckCheck.Web.Controllers
{
    [ApiController]
    [Route("api/mob/truckcheck/[controller]")]
    [ApiExplorerSettings(GroupName = "mob-truckcheck")]
    [Authorize]
    public class AuthController : ControllerBase
    {
        /// <summary>
        /// Devuelve el contexto del guardia autenticado extrayendo los datos directamente del JWT.
        /// Valida que el token sea directo (no maestro), que el rol sea Guardia y la plataforma Mobile.
        /// </summary>
        [HttpGet("mi-perfil")]
        public IActionResult ObtenerMiPerfil()
        {
            // 1. Validar que NO sea token maestro (Debe ser un TokenDirecto generado para truck-check)
            var esMaestro = User.FindFirst("esMaestro")?.Value == "true";
            if (esMaestro)
                return Forbid("Token maestro no válido para acceder a la aplicación móvil operativa.");

            // 2. Extraer el ID de usuario desde el claim
            var superAdminIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                  ?? User.FindFirst("id")?.Value;

            if (string.IsNullOrEmpty(superAdminIdStr) || !int.TryParse(superAdminIdStr, out int superAdminId))
                return Unauthorized(new { mensaje = "Token inválido o sin identificador de usuario." });

            // 3. Extraer los claims inyectados por SuperAdmin
            var username = User.FindFirst(ClaimTypes.Name)?.Value
                           ?? User.FindFirst("unique_name")?.Value
                           ?? string.Empty;
            var nombreRol = User.FindFirst("nombreRol")?.Value ?? string.Empty;
            var plataforma = User.FindFirst("plataforma")?.Value ?? string.Empty;
            var nivelRolStr = User.FindFirst("nivelRol")?.Value ?? "0";
            int.TryParse(nivelRolStr, out int nivelRol);

            // 4. Reglas de Negocio Estrictas para la App Móvil
            if (nombreRol != "Guardia")
                return Forbid($"Rol '{nombreRol}' no autorizado. Solo los guardias pueden operar esta aplicación móvil.");

            if (plataforma != "Mobile")
                return Forbid($"Plataforma '{plataforma}' incorrecta. El inicio de sesión debe originarse desde un dispositivo móvil.");

            // 5. Devolver el contexto al Frontend Móvil (Cero impacto en SQL Server)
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
