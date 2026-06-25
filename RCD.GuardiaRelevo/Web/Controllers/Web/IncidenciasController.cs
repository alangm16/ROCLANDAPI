using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RCD.GuardiaRelevo.Application.DTOs;
using RCD.GuardiaRelevo.Application.Interfaces;

namespace RCD.GuardiaRelevo.Web.Controllers.Web
{
    [ApiController]
    [Route("api/web/guardia-relevo/[controller]")]
    [ApiExplorerSettings(GroupName = "web-guardia-relevo")]
    [Authorize(Roles = "Gerente, Supervisor")]
    public class IncidenciasController : ControllerBase
    {
        private readonly IIncidenciasService _incidenciasService;

        public IncidenciasController(IIncidenciasService incidenciasService)
        {
            _incidenciasService = incidenciasService;
        }

        // ── Listar incidencias (por defecto no resueltas) ──
        [HttpGet]
        public async Task<ActionResult<List<IncidenciaDto>>> Get([FromQuery] bool? resuelta = false)
        {
            var incidencias = await _incidenciasService.GetAsync(resuelta);
            return Ok(incidencias);
        }

        // ── Resolver una incidencia ──
        [HttpPost("{id}/resolver")]
        public async Task<IActionResult> Resolver(int id)
        {
            await _incidenciasService.ResolverAsync(id);
            return Ok(new { mensaje = "Incidencia resuelta correctamente." });
        }
    }
}