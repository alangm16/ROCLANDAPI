using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RCD.Web.GuardiaRelevo.Application.DTOs.Relevo;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Infrastructure.Services;
using System.Security.Claims;

namespace RCD.Mob.GuardiaRelevo.Web.Controllers;

[ApiController]
[Route("api/mob/guardiarelevo/[controller]")]
[ApiExplorerSettings(GroupName = "mobile-guardiarelevo")]
[Authorize(Policy = "GuardiaRelevoMobilePolicy")]
public class RelevoController : ControllerBase
{
    private readonly IRelevoService _relevoService;
    private readonly IPerfilService _perfilService;
    private readonly IConfigTurnoService _configTurnoService;
    private readonly IParticipanteService _participanteService;
    private readonly ILogger<RelevoController> _logger;

    public RelevoController(IRelevoService relevoService, IPerfilService perfilService, IConfigTurnoService configTurnoService, IParticipanteService participanteService, ILogger<RelevoController> logger)
    {
        _relevoService = relevoService;
        _perfilService = perfilService;
        _configTurnoService = configTurnoService;
        _participanteService = participanteService;
        _logger = logger;
    }

    // ── GET /relevo/hoy?configTurnoId=1 ──────────────────────────────────────
    /// <summary>
    /// Devuelve el relevo activo del día para un turno dado.
    /// Alimenta la pantalla principal "Hoy" del guardia.
    /// </summary>
    [HttpGet("hoy")]
    public async Task<IActionResult> GetHoy(
        [FromQuery] int configTurnoId,
        CancellationToken ct)
    {
        var relevo = await _relevoService.GetHoyAsync(configTurnoId, ct);

        if (relevo is null)
            return NoContent();

        return Ok(relevo);
    }

    // ── GET /relevo/{id} ─────────────────────────────────────────────────────
    /// <summary>
    /// Devuelve el detalle completo de un relevo: participantes, checklist e incidencias.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetDetalle(int id, CancellationToken ct)
    {
        try
        {
            var relevo = await _relevoService.GetDetalleAsync(id, ct);
            return Ok(relevo);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Relevo {Id} no encontrado.", id);
            return NotFound(new { mensaje = ex.Message });
        }
    }

    // ── GET /relevo ───────────────────────────────────────────────────────────
    /// <summary>
    /// Historial paginado de relevos con filtros opcionales.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetPaged(
        [FromQuery] FiltrarRelevosRequest filtro,
        CancellationToken ct)
    {
        var resultado = await _relevoService.GetPagedAsync(filtro, ct);
        return Ok(resultado);
    }

    /// <summary>
    /// Obtiene o crea el relevo activo del guardia autenticado.
    /// Calcula automáticamente su rol (Saliente/Entrante) según la hora actual.
    /// Devuelve toda la información necesaria para que la app móvil inicie el checklist.
    /// </summary>
    [HttpGet("mi-activo")]
    public async Task<IActionResult> GetMiActivo(CancellationToken ct)
    {
        // 1. Obtener el perfil del guardia autenticado
        var superAdminIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                                ?? User.FindFirst("id")?.Value;
        if (!int.TryParse(superAdminIdClaim, out int superAdminId))
            return Unauthorized(new { mensaje = "No se pudo identificar al usuario." });

        var perfil = await _perfilService.GetBySuperAdminUsuarioIdAsync(superAdminId, ct);
        if (perfil == null)
            return Forbid("No tienes un perfil activo en Guardia Relevo.");

        var turnoNombre = perfil.Turno; // "Diurno" o "Nocturno"
        if (string.IsNullOrEmpty(turnoNombre))
            return BadRequest(new { mensaje = "El perfil no tiene un turno asignado (Diurno/Nocturno)." });

        // 2. Obtener la configuración del turno
        var configTurno = await _configTurnoService.GetActivosAsync(ct)
            .ContinueWith(t => t.Result.FirstOrDefault(c => c.Nombre == turnoNombre), ct);
        if (configTurno == null)
            return BadRequest(new { mensaje = $"No existe configuración para el turno '{turnoNombre}'." });

        // 3. Asegurar el relevo del día para ese turno
        var relevo = await _relevoService.AsegurarRelevoHoyAsync(configTurno.Id, ct);
        var relevoHoy = await _relevoService.GetHoyAsync(configTurno.Id, ct);

        // 4. Determinar el rol del guardia según la hora actual
        var horaActual = TimeOnly.FromDateTime(DateTime.UtcNow);
        string rol;
        TimeOnly ventanaInicio, ventanaFin;

        if (horaActual >= configTurno.HoraInicioSaliente && horaActual <= configTurno.HoraFinSaliente)
        {
            rol = "Saliente";
            ventanaInicio = configTurno.HoraInicioSaliente;
            ventanaFin = configTurno.HoraFinSaliente;
        }
        else if (horaActual >= configTurno.HoraInicioEntrante && horaActual <= configTurno.HoraFinEntrante)
        {
            rol = "Entrante";
            ventanaInicio = configTurno.HoraInicioEntrante;
            ventanaFin = configTurno.HoraFinEntrante;
        }
        else
        {
            return BadRequest(new { mensaje = "No estás dentro de ninguna ventana horaria para realizar el rondín." });
        }

        // 5. Asegurar el participante (crearlo si no existe)
        var participante = await _participanteService.AsegurarOParticipanteAsync(relevo.Id, perfil.Id, rol, ct);

        // 6. Construir respuesta enriquecida
        var response = new
        {
            Relevo = relevoHoy,
            ParticipanteId = participante.Id,
            Rol = rol,
            EstadoParticipante = participante.Estado,
            VentanaInicio = ventanaInicio,
            VentanaFin = ventanaFin,
            EstaDentroVentana = horaActual >= ventanaInicio && horaActual <= ventanaFin,
            // adicional: si ya inició o cerró, etc.
            PuedeIniciar = participante.Estado == "Pendiente" && horaActual >= ventanaInicio && horaActual <= ventanaFin,
            PuedeCerrar = participante.Estado == "EnCurso" && horaActual <= ventanaFin
        };

        return Ok(response);
    }
}
