using RCD.Web.GuardiaRelevo.Application.DTOs.Common;
using RCD.Web.GuardiaRelevo.Application.DTOs.Participante;
using RCD.Web.GuardiaRelevo.Application.DTOs.Incidencia;
using System.ComponentModel.DataAnnotations;

namespace RCD.Web.GuardiaRelevo.Application.DTOs.Relevo;

// ── Request ──────────────────────────────────────────────────────────────────

public class CrearRelevoRequest
{
    [Required]
    public int ConfigTurnoId { get; set; }

    [Required]
    public DateOnly Fecha { get; set; }
}

public class ActualizarEstadoRelevoRequest
{
    /// <summary>Pendiente | EnCurso | Completado | Incompleto</summary>
    [Required, MaxLength(20)]
    public string Estado { get; set; } = string.Empty;
}

public class FiltrarRelevosRequest
{
    public DateOnly? FechaDesde { get; set; }
    public DateOnly? FechaHasta { get; set; }
    public int? ConfigTurnoId { get; set; }
    public string? Estado { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

// ── Response ─────────────────────────────────────────────────────────────────

/// <summary>Detalle completo del relevo con participantes e incidencias.</summary>
public class RelevoDetalleResponse : AuditableDto
{
    public int ConfigTurnoId { get; set; }
    public string NombreTurno { get; set; } = string.Empty;
    public DateOnly Fecha { get; set; }
    public string Estado { get; set; } = string.Empty;

    public ParticipanteResponse? Saliente { get; set; }
    public ParticipanteResponse? Entrante { get; set; }

    public List<IncidenciaResponse> Incidencias { get; set; } = [];
}

/// <summary>Fila para listados e historial.</summary>
public class RelevoListResponse
{
    public int Id { get; set; }
    public DateOnly Fecha { get; set; }
    public string NombreTurno { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public string? NombreSaliente { get; set; }
    public string? NombreEntrante { get; set; }
    public int TotalIncidenciasAbiertas { get; set; }
    public int TotalIncidenciasResueltas { get; set; }
}

/// <summary>Vista del relevo activo del día para la pantalla "Hoy".</summary>
public class RelevoHoyResponse
{
    public int RelevoId { get; set; }
    public DateOnly Fecha { get; set; }
    public string NombreTurno { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;

    public TimeOnly HoraInicioSaliente { get; set; }
    public TimeOnly HoraFinSaliente { get; set; }
    public TimeOnly HoraInicioEntrante { get; set; }
    public TimeOnly HoraFinEntrante { get; set; }

    public ParticipanteSummaryResponse? Saliente { get; set; }
    public ParticipanteSummaryResponse? Entrante { get; set; }
}

public class RelevoActivoGuardiaResponse
{
    public RelevoHoyResponse Relevo { get; set; } = null!;
    public int ParticipanteId { get; set; }
    public string Rol { get; set; } = string.Empty;
    public string EstadoParticipante { get; set; } = string.Empty;
    public TimeOnly VentanaInicio { get; set; }
    public TimeOnly VentanaFin { get; set; }
    public bool EstaDentroVentana { get; set; }
    public bool PuedeIniciar { get; set; }
    public bool PuedeCerrar { get; set; }
}