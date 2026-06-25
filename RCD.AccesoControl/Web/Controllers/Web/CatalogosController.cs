using Microsoft.AspNetCore.Mvc;
using RCD.AccesoControl.Application.Interfaces;

namespace RCD.AccesoControl.Web.Controllers.Web;

[ApiController]
[Route("api/web/accesocontrol/[controller]/")]
public class CatalogosController : ControllerBase
{
    private readonly ICatalogoService _catalogoService;

    public CatalogosController(ICatalogoService catalogoService)
    {
        _catalogoService = catalogoService;
    }

    [HttpGet("areas")]
    public async Task<IActionResult> GetAreas()
        => Ok(await _catalogoService.ObtenerAreasAsync());

    [HttpGet("tipos-id")]
    public async Task<IActionResult> GetTiposId()
        => Ok(await _catalogoService.ObtenerTiposIdentificacionAsync());

    [HttpGet("motivos")]
    public async Task<IActionResult> GetMotivos([FromQuery] string? tipoPersona = null)
        => Ok(await _catalogoService.ObtenerMotivosVisitaAsync(tipoPersona));
}