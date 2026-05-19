using RCD.Web.GuardiaRelevo.Application.DTOs.Common;
using RCD.Web.GuardiaRelevo.Application.DTOs.ChecklistRespuesta;
using System.ComponentModel.DataAnnotations;

namespace RCD.Web.GuardiaRelevo.Application.DTOs.Participante;
// ── Request ──────────────────────────────────────────────────────────────────

public class AsignarParticipanteRequest
{
    [Required]
    public int RelevoId { get; set; }

    [Required]
    public int PerfilId { get; set; }

    /// <summary>Saliente | Entrante</summary>
    [Required, MaxLength(20)]
    public string Rol { get; set; } = string.Empty;
}

public class IniciarParticipanteRequest
{
    /// <summary>
    /// Marca el inicio del turno. El backend registra la FechaInicio = UtcNow.
    /// Se incluye en caso de que el cliente necesite enviar contexto adicional.
    /// </summary>
    public string? Observaciones { get; set; }
}

public class CerrarParticipanteRequest
{
    [Required, MaxLength(500)]
    public string? Observaciones { get; set; }

    /// <summary>Firma del guardia en Base64.</summary>
    [Required]
    public string FirmaBase64 { get; set; } = string.Empty;

    /// <summary>Respuestas del checklist enviadas al cerrar el turno.</summary>
    [Required, MinLength(1)]
    public List<GuardarRespuestaRequest> Respuestas { get; set; } = [];
}

public class ActualizarEstadoParticipanteRequest
{
    /// <summary>Pendiente | EnCurso | Completado | Expirado</summary>
    [Required, MaxLength(20)]
    public string Estado { get; set; } = string.Empty;
}

// ── Response ─────────────────────────────────────────────────────────────────

/// <summary>Detalle completo del participante con sus respuestas de checklist.</summary>
public class ParticipanteResponse : AuditableDto
{
    public int RelevoId { get; set; }
    public int PerfilId { get; set; }
    public string NombreGuardia { get; set; } = string.Empty;
    public string? NumeroEmpleado { get; set; }

    /// <summary>Saliente | Entrante</summary>
    public string Rol { get; set; } = string.Empty;

    /// <summary>Pendiente | EnCurso | Completado | Expirado</summary>
    public string Estado { get; set; } = string.Empty;

    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public string? FirmaBase64 { get; set; }
    public string? Observaciones { get; set; }

    public List<ChecklistRespuestaResponse> Respuestas { get; set; } = [];
}

/// <summary>Vista resumida para la pantalla "Hoy" y encabezados de relevo.</summary>
public class ParticipanteSummaryResponse
{
    public int Id { get; set; }
    public int PerfilId { get; set; }
    public string NombreGuardia { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public int TotalOk { get; set; }
    public int TotalNoOk { get; set; }
}