using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RCD.AccesoControl.Application.DTOs;
using RCD.AccesoControl.Application.Interfaces;

namespace RCD.AccesoControl.Web.Controllers.Web;

[ApiController]
[Route("api/web/accesocontrol/[controller]")]
[ApiExplorerSettings(GroupName = "web-accesocontrol")]
public class ColaboradoresController : ControllerBase
{
    private readonly IAccesoService _acceso;
    public ColaboradoresController(IAccesoService acceso) => _acceso = acceso;

    [HttpPost]
    [EnableRateLimiting("FormSubmissionLimit")]
    public async Task<IActionResult> Registrar([FromBody] CrearColaboradorRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (!request.ConsentimientoFirmado)
            return BadRequest("El consentimiento es obligatorio.");

        int perfilKioskoId = 1; // Perfil fijo para el kiosco
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        var result = await _acceso.RegistrarColaboradorAsync(request, perfilKioskoId, ip);
        return Ok(result);
    }
}