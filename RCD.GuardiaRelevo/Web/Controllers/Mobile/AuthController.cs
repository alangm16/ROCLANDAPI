using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace RCD.GuardiaRelevo.Web.Controllers.Mobile
{
    [ApiController]
    [Route("api/mob/guardiarelevo/[controller]")]
    [ApiExplorerSettings(GroupName = "mob-guardiarelevo")]
    [Authorize(Roles = "Guardia")]
    public class AuthController : ControllerBase
    {
        /// <summary>
        /// Devuelve el contexto del guardia autenticado extrayendo los datos del JWT.
        /// Valida que el token sea directo (no maestro), rol Guardia y plataforma Mobile.
        /// </summary>
        [HttpGet("mi-perfil")]
        public IActionResult ObtenerMiPerfil()
        {
            // 1. Validar que NO sea token maestro
            var esMaestro = User.FindFirst("esMaestro")?.Value == "true";
            if (esMaestro)
                return Forbid("Token maestro no válido para la app móvil de guardia-relevo.");

            // 2. Extraer el ID de usuario desde el claim
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                            ?? User.FindFirst("id")?.Value;
            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
                return Unauthorized(new { mensaje = "Token inválido o sin identificador de usuario." });

            // 3. Extraer claims
            var username = User.FindFirst(ClaimTypes.Name)?.Value
                            ?? User.FindFirst("unique_name")?.Value
                            ?? string.Empty;
            var nombreRol = User.FindFirst("nombreRol")?.Value ?? string.Empty;
            var plataforma = User.FindFirst("plataforma")?.Value ?? string.Empty;
            var nivelRolStr = User.FindFirst("nivelRol")?.Value ?? "0";
            int.TryParse(nivelRolStr, out int nivelRol);

            // 4. Reglas de negocio
            if (nombreRol != "Guardia")
                return Forbid($"Rol '{nombreRol}' no autorizado. Solo los guardias pueden usar esta app.");

            if (plataforma != "Mobile")
                return Forbid($"Plataforma '{plataforma}' incorrecta. El inicio de sesión debe ser desde un móvil.");

            // 5. Respuesta
            return Ok(new PerfilContextoDto
            {
                SuperAdminUsuarioId = userId,
                Username = username,
                NombreRol = nombreRol,
                NivelRol = nivelRol,
                Plataforma = plataforma
            });
        }
    }

    public class PerfilContextoDto
    {
        public int SuperAdminUsuarioId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string NombreRol { get; set; } = string.Empty;
        public int NivelRol { get; set; }
        public string Plataforma { get; set; } = string.Empty;
    }
    
}
