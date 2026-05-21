using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RCD.Web.GuardiaRelevo.Web.Responses;
using RCD.Shared.Kernel.Interfaces;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Application.DTOs;

namespace RCD.Web.GuardiaRelevo.Web.Controllers;
[ApiController]
[Route("api/guardia-relevo/[controller]")]
[ApiExplorerSettings(GroupName = "web-guardiarelevo")]
[Authorize(Roles = "Gerente, Supervisor")]
public class PerfilController : ControllerBase
{
    private readonly IPerfilService _service;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<PerfilController> _logger;

    public PerfilController(
        IPerfilService service,
        ICurrentUserService currentUser,
        ILogger<PerfilController> logger)
    {
        _service = service;
        _currentUser = currentUser;
        _logger = logger;
    }

    // ── Lectura (Gerente, Supervisor) ──
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<PerfilResponse>>> GetById(int id, CancellationToken ct)
    {
        try
        {
            var result = await _service.GetByIdAsync(id, ct);
            return Ok(ApiResponse<PerfilResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<PerfilResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error obteniendo Perfil {Id}", id);
            return StatusCode(500, ApiResponse<PerfilResponse>.Error("Error interno."));
        }
    }

    [HttpGet("usuario/{superAdminUsuarioId}")]
    public async Task<ActionResult<ApiResponse<PerfilResponse>>> GetByUsuarioId(int superAdminUsuarioId, CancellationToken ct)
    {
        try
        {
            var result = await _service.GetBySuperAdminUsuarioIdAsync(superAdminUsuarioId, ct);
            return Ok(ApiResponse<PerfilResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<PerfilResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error obteniendo Perfil para usuario {UserId}", superAdminUsuarioId);
            return StatusCode(500, ApiResponse<PerfilResponse>.Error("Error interno."));
        }
    }

    [HttpGet("usuarios-asignados")]
    [Authorize(Roles = "Gerente, Supervisor")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UsuarioSuperAdminAsignadoDto>>>> GetUsuariosAsignados(CancellationToken ct)
    {
        var result = await _service.GetUsuariosAsignadosAProyectoAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<UsuarioSuperAdminAsignadoDto>>.Ok(result));
    }

    [HttpGet("activos")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PerfilSummaryResponse>>>> GetActivos([FromQuery] string? turno, CancellationToken ct)
    {
        var result = await _service.GetActivosAsync(turno, ct);
        return Ok(ApiResponse<IReadOnlyList<PerfilSummaryResponse>>.Ok(result));
    }

    // ── Escritura (solo Gerente) ──
    [HttpPost]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<PerfilResponse>>> Create(
        [FromBody] CrearPerfilRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<PerfilResponse>.Error("Datos inválidos", ModelStateErrors()));

        try
        {
            var result = await _service.CrearAsync(request, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, ApiResponse<PerfilResponse>.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse<PerfilResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creando Perfil");
            return StatusCode(500, ApiResponse<PerfilResponse>.Error("Error interno."));
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<PerfilResponse>>> Update(
        int id,
        [FromBody] ActualizarPerfilRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<PerfilResponse>.Error("Datos inválidos", ModelStateErrors()));

        try
        {
            var result = await _service.ActualizarAsync(id, request, ct);
            return Ok(ApiResponse<PerfilResponse>.Ok(result));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<PerfilResponse>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error actualizando Perfil {Id}", id);
            return StatusCode(500, ApiResponse<PerfilResponse>.Error("Error interno."));
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<object>>> Desactivar(int id, CancellationToken ct)
    {
        try
        {
            await _service.DesactivarAsync(id, ct);
            return Ok(ApiResponse<object>.Ok(null, "Perfil desactivado correctamente"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.Error(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ApiResponse<object>.Error(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error desactivando Perfil {Id}", id);
            return StatusCode(500, ApiResponse<object>.Error("Error interno."));
        }
    }

    private List<string> ModelStateErrors() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
}