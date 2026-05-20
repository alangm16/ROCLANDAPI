using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RCD.Web.GuardiaRelevo.Application.DTOs.AsignacionBase;
using RCD.Web.GuardiaRelevo.Web.Responses;
using RCD.Shared.Kernel.Interfaces;
using RCD.Web.GuardiaRelevo.Application.Interfaces;

namespace RCD.Web.GuardiaRelevo.Web.Controllers;

[ApiController]
[Route("api/guardia-relevo/[controller]")]
[ApiExplorerSettings(GroupName = "web-guardiarelevo")]
[Authorize(Roles = "Gerente, Supervisor")]
public class AsignacionBaseController : ControllerBase
{
    private readonly IAsignacionBaseService _service;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<AsignacionBaseController> _logger;

    public AsignacionBaseController(
        IAsignacionBaseService service,
        ICurrentUserService currentUser,
        ILogger<AsignacionBaseController> logger)
    {
        _service = service;
        _currentUser = currentUser;
        _logger = logger;
    }

    // ── Lectura (Gerente y Supervisor) ──
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<AsignacionBaseResponse>>> GetById(int id, CancellationToken ct)
    {
        try
        {
            var result = await _service.GetByIdAsync(id, ct);
            return Ok(ApiResponse<AsignacionBaseResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<AsignacionBaseResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error obteniendo AsignacionBase {Id}", id);
            return StatusCode(500, ApiResponse<AsignacionBaseResponse>.Error("Error interno del servidor."));
        }
    }

    [HttpGet("vigentes")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AsignacionBaseSummaryResponse>>>> GetVigentes(CancellationToken ct)
    {
        var result = await _service.GetVigentesAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<AsignacionBaseSummaryResponse>>.Ok(result));
    }

    [HttpGet("turno/{configTurnoId}")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AsignacionBaseResponse>>>> GetPorTurno(int configTurnoId, CancellationToken ct)
    {
        var result = await _service.GetPorTurnoAsync(configTurnoId, ct);
        return Ok(ApiResponse<IReadOnlyList<AsignacionBaseResponse>>.Ok(result));
    }

    // ── Escritura (solo Gerente) ──
    [HttpPost]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<AsignacionBaseResponse>>> Create(
        [FromBody] CrearAsignacionBaseRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<AsignacionBaseResponse>.Error("Datos inválidos", ModelStateErrors()));

        try
        {
            var creadoPor = _currentUser.GetUserId(); // asumiendo que devuelve int? o int
            var result = await _service.CrearAsync(request, creadoPor, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, ApiResponse<AsignacionBaseResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<AsignacionBaseResponse>.Error(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse<AsignacionBaseResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creando AsignacionBase");
            return StatusCode(500, ApiResponse<AsignacionBaseResponse>.Error("Error interno."));
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<AsignacionBaseResponse>>> Update(
        int id,
        [FromBody] ActualizarAsignacionBaseRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<AsignacionBaseResponse>.Error("Datos inválidos", ModelStateErrors()));

        try
        {
            var result = await _service.ActualizarAsync(id, request, ct);
            return Ok(ApiResponse<AsignacionBaseResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<AsignacionBaseResponse>.Error(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse<AsignacionBaseResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error actualizando AsignacionBase {Id}", id);
            return StatusCode(500, ApiResponse<AsignacionBaseResponse>.Error("Error interno."));
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<object>>> Desactivar(int id, CancellationToken ct)
    {
        try
        {
            await _service.DesactivarAsync(id, ct);
            return Ok(ApiResponse<object>.Ok(null, "Asignación desactivada correctamente"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error desactivando AsignacionBase {Id}", id);
            return StatusCode(500, ApiResponse<object>.Error("Error interno."));
        }
    }

    private List<string> ModelStateErrors() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
}