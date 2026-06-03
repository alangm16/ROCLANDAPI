using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RCD.TruckCheck.Application.DTOs;
using RCD.TruckCheck.Application.DTOs.Common;
using RCD.TruckCheck.Application.Interfaces;

namespace RCD.TruckCheck.Web.Controllers.Web
{
    [ApiController]
    [Route("api/web/truckcheck/[controller]")]
    [ApiExplorerSettings(GroupName = "web-truckcheck")]
    [Authorize] 
    public class ChecklistsController : ControllerBase
    {
        private readonly IChecklistService _checklistService;

        public ChecklistsController(IChecklistService checklistService)
        {
            _checklistService = checklistService;
        }

        // ── 1. HISTORIAL Y REPORTES (WEB) ──
        [HttpGet]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<ActionResult<ResultadoPaginado<ChecklistHistorialResponseDto>>> ObtenerHistorial(
            [FromQuery] FiltroChecklistRequestDto filtro)
        {
            var resultado = await _checklistService.ObtenerHistorialAsync(filtro);
            return Ok(resultado);
        }

        // ── 2. DETALLE DE UN REGISTRO (WEB) ──
        [HttpGet("{id}")]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<ActionResult<ChecklistDetalleResponseDto>> ObtenerPorId(int id)
        {
            var checklist = await _checklistService.ObtenerChecklistPorIdAsync(id);

            if (checklist == null)
                return NotFound(new { mensaje = $"El registro de checklist con ID {id} no existe." });

            return Ok(checklist);
        }

        // ── 3. CREAR NUEVO MOVIMIENTO (MÓVIL) ──
        [HttpPost]
        [Authorize(Roles = "Guardia, Supervisor, Gerente")]
        public async Task<IActionResult> Crear([FromBody] CrearChecklistRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            int nuevoId = await _checklistService.CrearChecklistAsync(request);

            return CreatedAtAction(
                nameof(ObtenerPorId),
                new { id = nuevoId },
                new { id = nuevoId, mensaje = "Checklist registrado exitosamente." }
            );
        }

        [HttpGet("catalogos")]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<ActionResult<CatalogosMobileResponseDto>> ObtenerCatalogosOperativos()
        {
            var respuesta = await _checklistService.ObtenerCatalogosParaMovilAsync();

            return Ok(respuesta);
        }
    }
}