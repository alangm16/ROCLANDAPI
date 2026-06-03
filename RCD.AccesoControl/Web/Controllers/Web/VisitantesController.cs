using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RCD.AccesoControl.Application.Interfaces;
using RCD.AccesoControl.Application.DTOs; 

namespace RCD.AccesoControl.Web.Controllers.Web;

[ApiController]
[Route("api/web/accesocontrol/[controller]")]
[ApiExplorerSettings(GroupName = "web-accesocontrol")]
public class VisitantesController : ControllerBase
{
    private readonly IAccesoService _acceso;

    public VisitantesController(IAccesoService acceso) => _acceso = acceso;

    [HttpPost]
    [EnableRateLimiting("FormSubmissionLimit")]
    public async Task<IActionResult> Registrar(
        [FromBody] CrearVisitanteRequest request) 
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (!request.ConsentimientoFirmado)
            return BadRequest("El consentimiento es obligatorio.");

        int perfilKioskoId = 1;

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        var result = await _acceso.RegistrarVisitanteAsync(request, perfilKioskoId, ip);

        return Ok(result);
    }
}