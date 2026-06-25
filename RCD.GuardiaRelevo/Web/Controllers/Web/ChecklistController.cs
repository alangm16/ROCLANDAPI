using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RCD.GuardiaRelevo.Application.DTOs;
using RCD.GuardiaRelevo.Application.Interfaces;

namespace RCD.GuardiaRelevo.Web.Controllers.Web
{
    [ApiController]
    [Route("api/web/guardia-relevo/[controller]")]
    [ApiExplorerSettings(GroupName = "web-guardia-relevo")]
    [Authorize(Roles = "Gerente, Supervisor")] // Solo supervisores/gerentes pueden acceder (ajustar según necesidad)
    public class ChecklistsController : ControllerBase
    {
        private readonly IChecklistService _checklistService;
        private readonly IPuntosService _puntosService;

        public ChecklistsController(IChecklistService checklistService, IPuntosService puntosService)
        {
            _checklistService = checklistService;
            _puntosService = puntosService;
        }

        // ── 1. Historial con filtros ──
        [HttpGet]
        public async Task<ActionResult<List<ChecklistResumenDto>>> GetHistorial(
            [FromQuery] int? idGuardia,
            [FromQuery] DateTime? desde,
            [FromQuery] DateTime? hasta)
        {
            var historial = await _checklistService.GetHistorialAsync(idGuardia, desde, hasta);
            return Ok(historial);
        }

        // ── 2. Detalle completo de un checklist ──
        [HttpGet("{id}")]
        public async Task<ActionResult<ChecklistDetalleDto>> GetDetalle(int id)
        {
            var detalle = await _checklistService.GetDetalleAsync(id);
            return Ok(detalle);
        }

        // ── 3. Catálogo de puntos activos (para construcción de formularios) ──
        [HttpGet("puntos")]
        public async Task<ActionResult<List<PuntoDto>>> GetPuntosActivos()
        {
            var puntos = await _puntosService.GetActivosAsync();
            return Ok(puntos);
        }
    }
}