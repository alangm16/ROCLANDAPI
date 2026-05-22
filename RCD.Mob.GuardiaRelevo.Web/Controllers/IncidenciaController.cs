using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RCD.Web.GuardiaRelevo.Application.DTOs;
using RCD.Web.GuardiaRelevo.Application.Interfaces;

namespace RCD.Mob.GuardiaRelevo.Web.Controllers;

[ApiController]
[Route("api/mob/guardiarelevo/[controller]")]
[ApiExplorerSettings(GroupName = "mobile-guardiarelevo")]
[Authorize(Policy = "GuardiaRelevoMobilePolicy")]
public class IncidenciaController : ControllerBase
{
    private readonly IIncidenciaService _incidenciaService;
    private readonly ILogger<IncidenciaController> _logger;

    public IncidenciaController(IIncidenciaService incidenciaService, ILogger<IncidenciaController> logger)
    {
        _incidenciaService = incidenciaService;
        _logger = logger;
    }

    // ── GET /incidencia/relevo/{relevoId} ────────────────────────────────────
    [HttpGet("relevo/{relevoId:int}")]
    public async Task<IActionResult> GetPorRelevo(int relevoId, CancellationToken ct)
    {
        var incidencias = await _incidenciaService.GetPorRelevoAsync(relevoId, ct);
        return Ok(incidencias);
    }

    // ── GET /incidencia/{id} ─────────────────────────────────────────────────
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetDetalle(int id, CancellationToken ct)
    {
        try
        {
            var incidencia = await _incidenciaService.GetDetalleAsync(id, ct);
            return Ok(incidencia);
        }
        catch (KeyNotFoundException ex)
        {
            //_logger.LogWarning(ex, "Incidencia {Id} no encontrada.", id);
            return NotFound(new { mensaje = ex.Message });
        }
    }

    // ── POST /incidencia ─────────────────────────────────────────────────────
    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CrearIncidenciaRequest request, CancellationToken ct)
    {
        try
        {
            var incidencia = await _incidenciaService.CrearAsync(request, ct);
            return CreatedAtAction(nameof(GetDetalle), new { id = incidencia.Id }, incidencia);
        }
        catch (InvalidOperationException ex)
        {
            //_logger.LogWarning(ex, "No se pudo crear la incidencia.");
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    // ── PUT /incidencia/{id} ─────────────────────────────────────────────────
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] ActualizarIncidenciaRequest request, CancellationToken ct)
    {
        try
        {
            var incidencia = await _incidenciaService.ActualizarAsync(id, request, ct);
            return Ok(incidencia);
        }
        catch (KeyNotFoundException ex)
        {
            //_logger.LogWarning(ex, "Incidencia {Id} no encontrada al actualizar.", id);
            return NotFound(new { mensaje = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            //_logger.LogWarning(ex, "No se pudo actualizar la incidencia {Id}.", id);
            return BadRequest(new { mensaje = ex.Message });
        }
    }
}