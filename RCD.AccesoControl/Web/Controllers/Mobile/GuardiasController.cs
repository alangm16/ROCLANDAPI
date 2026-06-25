using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RCD.AccesoControl.Application.DTOs;
using RCD.AccesoControl.Application.Interfaces;
using System.Security.Claims;

namespace RCD.AccesoControl.Web.Controllers.Mob;

[ApiController]
[Route("api/mob/accesocontrol/[controller]")]
[ApiExplorerSettings(GroupName = "mobile-accesocontrol")]
[Authorize(Policy = "AccesoControlMobilePolicy")]
public class GuardiasController : ControllerBase
{
    private readonly IAccesoService _acceso;
    private readonly IAuthService _authService;

    public GuardiasController(IAccesoService acceso, IAuthService authService)
    {
        _acceso = acceso;
        _authService = authService;
    }

    private async Task<int?> ObtenerPerfilIdAsync()
    {
        var superAdminIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(superAdminIdStr, out int superAdminId))
            return null;

        var perfil = await _authService.ObtenerPerfilContextoAsync(superAdminId);
        return perfil?.PerfilId;
    }

    // ── Lectura ──────────────────────────────────────────────

    [HttpGet("solicitudes")]
    public async Task<IActionResult> ObtenerSolicitudes()
        => Ok(await _acceso.ObtenerSolicitudesPendientesAsync());

    [HttpGet("solicitudes/{id}")]
    public async Task<IActionResult> ObtenerSolicitudPorId(int id)
    {
        var result = await _acceso.ObtenerSolicitudPorIdAsync(id);
        return result is null
            ? NotFound("La solicitud no existe o ya fue procesada.")
            : Ok(result);
    }

    [HttpGet("activos")]
    public async Task<IActionResult> ObtenerActivos()
        => Ok(await _acceso.ObtenerAccesosActivosAsync());

    [HttpGet("gafetes/disponibles")]
    public async Task<IActionResult> ObtenerGafetesDisponibles()
        => Ok(await _acceso.ObtenerGafetesDisponiblesAsync());

    // ── Acciones ─────────────────────────────────────────────

    [HttpPost("aprobar")]
    public async Task<IActionResult> Aprobar(AprobarSolicitudRequest request)
    {
        var perfilId = await ObtenerPerfilIdAsync();
        if (perfilId == null) return Unauthorized("No tienes un perfil activo.");

        // Opcional: validar que la persona tenga foto antes de aprobar
        // Obtener la solicitud para conocer la personaId
        var solicitud = await _acceso.ObtenerSolicitudPorIdAsync(request.SolicitudId);
        if (solicitud == null)
            return BadRequest("Solicitud no encontrada.");

        // Si la persona no tiene foto, rechazar la aprobación (la app debe pedirla antes)
        if (!solicitud.TieneFoto)
            return BadRequest("La persona no tiene foto de identificación. Capture la foto antes de aprobar.");

        var ok = await _acceso.AprobarSolicitudAsync(request, perfilId.Value);
        return ok ? Ok() : BadRequest("No se pudo aprobar la solicitud.");
    }

    [HttpPost("rechazar")]
    public async Task<IActionResult> Rechazar(RechazarSolicitudRequest request)
    {
        var perfilId = await ObtenerPerfilIdAsync();
        if (perfilId == null) return Unauthorized("No tienes un perfil activo.");

        var ok = await _acceso.RechazarSolicitudAsync(request, perfilId.Value);
        return ok ? Ok() : BadRequest("No se pudo rechazar la solicitud.");
    }

    [HttpPost("salida")]
    public async Task<IActionResult> MarcarSalida(MarcarSalidaRequest request)
    {
        var perfilId = await ObtenerPerfilIdAsync();
        if (perfilId == null) return Unauthorized("No tienes un perfil activo.");

        var ok = await _acceso.MarcarSalidaAsync(request, perfilId.Value);
        return ok ? Ok() : BadRequest("No se pudo registrar la salida.");
    }

    // ── Nuevos endpoints para gestión de fotos de identificación ──

    /// <summary>
    /// Sube o actualiza la foto de identificación de una persona.
    /// La app móvil debe llamar a este endpoint antes de aprobar si TieneFoto = false.
    /// </summary>
    [HttpPut("personas/{id:int}/foto")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> SubirFotoPersona(int id, IFormFile file)
    {
        try
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { error = "No se recibió ningún archivo." });

            var allowed = new[] { "image/jpeg", "image/png", "image/jpg" };
            if (!allowed.Contains(file.ContentType.ToLower()))
                return BadRequest(new { error = $"Tipo de archivo no permitido: {file.ContentType}. Solo JPEG/PNG." });

            if (file.Length > 5 * 1024 * 1024)
                return BadRequest(new { error = $"El archivo excede 5 MB. Tamaño: {file.Length} bytes." });

            using var ms = new MemoryStream();
            await file.CopyToAsync(ms);
            byte[] fotoData = ms.ToArray();

            var actualizado = await _acceso.ActualizarFotoPersonaAsync(id, fotoData, file.ContentType);
            if (!actualizado)
                return NotFound(new { error = "Persona no encontrada." });

            return Ok(new { message = "Foto guardada correctamente." });
        }
        catch (Exception ex)
        {
            //Logger.LogError(ex, "Error al subir foto para persona {Id}", id);
            return StatusCode(500, new { error = "Error interno al guardar la foto." });
        }
    }

    /// <summary>
    /// Obtiene la foto de identificación de una persona (para mostrar en la app).
    /// </summary>
    [HttpGet("personas/{id:int}/foto")]
    public async Task<IActionResult> ObtenerFotoPersona(int id)
    {
        var foto = await _acceso.ObtenerFotoPersonaAsync(id);
        if (foto == null || foto.Length == 0)
            return NotFound(new { error = "La persona no tiene foto registrada." });

        // Obtener el content type almacenado
        var persona = await _acceso.ObtenerPersonaConContentTypeAsync(id); // Necesitaríamos un método adicional
        // Por simplicidad, asumimos image/jpeg si no podemos recuperarlo.
        // Alternativa: modificar IAccesoService para devolver (byte[], string)
        var contentType = persona?.FotoINEContentType ?? "image/jpeg";
        return File(foto, contentType);
    }
}