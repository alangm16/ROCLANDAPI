using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RCD.Web.GuardiaRelevo.Application.DTOs.Common;
using RCD.Web.GuardiaRelevo.Application.DTOs.Incidencia;
using RCD.Web.GuardiaRelevo.Web.Responses;
using RCD.Shared.Kernel.Interfaces;
using RCD.Web.GuardiaRelevo.Application.Interfaces;

namespace RCD.Web.GuardiaRelevo.Web.Controllers;
[ApiController]
[Route("api/guardia-relevo/[controller]")]
[ApiExplorerSettings(GroupName = "web-guardiarelevo")]
[Authorize(Roles = "Gerente, Supervisor")]
public class IncidenciaController : ControllerBase
{
    private readonly IIncidenciaService _service;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<IncidenciaController> _logger;

    public IncidenciaController(
        IIncidenciaService service,
        ICurrentUserService currentUser,
        ILogger<IncidenciaController> logger)
    {
        _service = service;
        _currentUser = currentUser;
        _logger = logger;
    }

    // ── Lectura (Gerente, Supervisor) ──
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<IncidenciaResponse>>> GetDetalle(int id, CancellationToken ct)
    {
        try
        {
            var result = await _service.GetDetalleAsync(id, ct);
            return Ok(ApiResponse<IncidenciaResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<IncidenciaResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error obteniendo Incidencia {Id}", id);
            return StatusCode(500, ApiResponse<IncidenciaResponse>.Error("Error interno del servidor."));
        }
    }

    [HttpGet("relevo/{relevoId}")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<IncidenciaResponse>>>> GetPorRelevo(int relevoId, CancellationToken ct)
    {
        var result = await _service.GetPorRelevoAsync(relevoId, ct);
        return Ok(ApiResponse<IReadOnlyList<IncidenciaResponse>>.Ok(result));
    }

    [HttpGet("paged")]
    public async Task<ActionResult<ApiResponse<PagedResult<IncidenciaListResponse>>>> GetPaged([FromQuery] FiltrarIncidenciasRequest filtro, CancellationToken ct)
    {
        var result = await _service.GetPagedAsync(filtro, ct);
        return Ok(ApiResponse<PagedResult<IncidenciaListResponse>>.Ok(result));
    }

    // ── Escritura (solo Gerente, por ahora) ──
    // En el futuro, podría permitirse a Supervisores crear incidencias manuales.
    [HttpPost]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<IncidenciaResponse>>> Create(
        [FromBody] CrearIncidenciaRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<IncidenciaResponse>.Error("Datos inválidos", ModelStateErrors()));

        try
        {
            // El servicio ya no recibe creadoPor; el DbContext lo asigna automáticamente.
            var result = await _service.CrearAsync(request, ct);
            return CreatedAtAction(nameof(GetDetalle), new { id = result.Id }, ApiResponse<IncidenciaResponse>.Ok(result));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creando Incidencia");
            return StatusCode(500, ApiResponse<IncidenciaResponse>.Error("Error interno."));
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<IncidenciaResponse>>> Update(
        int id,
        [FromBody] ActualizarIncidenciaRequest request,
        CancellationToken ct)
    {
        try
        {
            var result = await _service.ActualizarAsync(id, request, ct);
            return Ok(ApiResponse<IncidenciaResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<IncidenciaResponse>.Error(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<IncidenciaResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error actualizando Incidencia {Id}", id);
            return StatusCode(500, ApiResponse<IncidenciaResponse>.Error("Error interno."));
        }
    }

    [HttpPatch("{id}/resolver")]
    [Authorize(Roles = "Gerente, Supervisor")] // Supervisores también pueden resolver incidencias
    public async Task<ActionResult<ApiResponse<IncidenciaResponse>>> Resolver(
        int id,
        [FromBody] ResolverIncidenciaRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<IncidenciaResponse>.Error("Datos inválidos", ModelStateErrors()));

        try
        {
            var result = await _service.ResolverAsync(id, request, ct);
            return Ok(ApiResponse<IncidenciaResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<IncidenciaResponse>.Error(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<IncidenciaResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resolviendo Incidencia {Id}", id);
            return StatusCode(500, ApiResponse<IncidenciaResponse>.Error("Error interno."));
        }
    }

    private List<string> ModelStateErrors() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
}