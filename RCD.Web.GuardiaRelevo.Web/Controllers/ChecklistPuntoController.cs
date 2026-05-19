using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RCD.Web.GuardiaRelevo.Application.DTOs.ChecklistPunto;
using RCD.Web.GuardiaRelevo.Web.Responses;
using RCD.Shared.Kernel.Interfaces;
using RCD.Web.GuardiaRelevo.Application.Interfaces;

namespace RCD.Web.GuardiaRelevo.Web.Controllers;
[ApiController]
[Route("api/guardia-relevo/[controller]")]
[ApiExplorerSettings(GroupName = "web-guardiarelevo")]
[Authorize(Roles = "Gerente, Supervisor")]
public class ChecklistPuntoController : ControllerBase
{
    private readonly IChecklistPuntoService _service;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<ChecklistPuntoController> _logger;

    public ChecklistPuntoController(
        IChecklistPuntoService service,
        ICurrentUserService currentUser,
        ILogger<ChecklistPuntoController> logger)
    {
        _service = service;
        _currentUser = currentUser;
        _logger = logger;
    }

    // ── Lectura (accesible también para Auditor si existiera) ──
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<ChecklistPuntoResponse>>> GetById(int id, CancellationToken ct)
    {
        try
        {
            var result = await _service.GetByIdAsync(id, ct);
            return Ok(ApiResponse<ChecklistPuntoResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<ChecklistPuntoResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error obteniendo ChecklistPunto {Id}", id);
            return StatusCode(500, ApiResponse<ChecklistPuntoResponse>.Error("Error interno del servidor."));
        }
    }

    [HttpGet("activos")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ChecklistPuntoResponse>>>> GetActivos(CancellationToken ct)
    {
        var result = await _service.GetActivosAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<ChecklistPuntoResponse>>.Ok(result));
    }

    [HttpGet("agrupados")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ChecklistPuntosPorCategoriaResponse>>>> GetAgrupados(CancellationToken ct)
    {
        var result = await _service.GetAgrupadosPorCategoriaAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<ChecklistPuntosPorCategoriaResponse>>.Ok(result));
    }

    // ── Escritura (solo Gerente) ──
    [HttpPost]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<ChecklistPuntoResponse>>> Create(
        [FromBody] CrearChecklistPuntoRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<ChecklistPuntoResponse>.Error("Datos inválidos", ModelStateErrors()));

        try
        {
            // El servicio ya NO recibe creadoPor; el DbContext lo asigna automáticamente.
            var result = await _service.CrearAsync(request, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, ApiResponse<ChecklistPuntoResponse>.Ok(result));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creando ChecklistPunto");
            return StatusCode(500, ApiResponse<ChecklistPuntoResponse>.Error("Error interno."));
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<ChecklistPuntoResponse>>> Update(
        int id,
        [FromBody] ActualizarChecklistPuntoRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<ChecklistPuntoResponse>.Error("Datos inválidos", ModelStateErrors()));

        try
        {
            var result = await _service.ActualizarAsync(id, request, ct);
            return Ok(ApiResponse<ChecklistPuntoResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<ChecklistPuntoResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error actualizando ChecklistPunto {Id}", id);
            return StatusCode(500, ApiResponse<ChecklistPuntoResponse>.Error("Error interno."));
        }
    }

    [HttpPatch("reordenar")]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<object>>> Reordenar(
        [FromBody] ReordenarChecklistPuntosRequest request,
        CancellationToken ct)
    {
        try
        {
            await _service.ReordenarAsync(request, ct);
            return Ok(ApiResponse<object>.Ok(null, "Orden actualizado correctamente"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reordenando ChecklistPuntos");
            return StatusCode(500, ApiResponse<object>.Error("Error interno."));
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<object>>> Desactivar(int id, CancellationToken ct)
    {
        try
        {
            await _service.DesactivarAsync(id, ct);
            return Ok(ApiResponse<object>.Ok(null, "Punto desactivado correctamente"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error desactivando ChecklistPunto {Id}", id);
            return StatusCode(500, ApiResponse<object>.Error("Error interno."));
        }
    }

    private List<string> ModelStateErrors() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
}