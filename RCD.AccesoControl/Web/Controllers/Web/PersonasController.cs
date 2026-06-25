using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RCD.AccesoControl.Application.Interfaces;

namespace RCD.AccesoControl.Web.Controllers.Web;

[ApiController]
[Route("api/web/accesocontrol/[controller]")]
[ApiExplorerSettings(GroupName = "web-accesocontrol")]
public class PersonasController : ControllerBase
{
    private readonly IAccesoService _acceso;
    public PersonasController(IAccesoService acceso) => _acceso = acceso;

    [HttpGet("buscar")]
    public async Task<IActionResult> Buscar([FromQuery] string numId)
    {
        if (string.IsNullOrWhiteSpace(numId) || numId.Length < 3)
            return BadRequest("Ingresa al menos 3 caracteres.");

        var result = await _acceso.BuscarPersonaAsync(numId);
        return result is null ? NotFound() : Ok(result);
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