using System.ComponentModel.DataAnnotations;

namespace RCD.Web.GuardiaRelevo.Application.DTOs.AsignacionBase;

// ── Request ──────────────────────────────────────────────────────────────────

public class CrearAsignacionBaseRequest
{
    [Required]
    public int ConfigTurnoId { get; set; }

    [Required, MaxLength(20)]
    public string Rol { get; set; } = string.Empty; // "Saliente" o "Entrante"

    [Required]
    public int PerfilId { get; set; }

    [Required]
    public DateOnly FechaVigenciaDesde { get; set; }

    public DateOnly? FechaVigenciaHasta { get; set; }
}

public class ActualizarAsignacionBaseRequest
{
    [Required]
    public int ConfigTurnoId { get; set; }

    [Required, MaxLength(20)]
    public string Rol { get; set; } = string.Empty;

    [Required]
    public int PerfilId { get; set; }

    [Required]
    public DateOnly FechaVigenciaDesde { get; set; }

    public DateOnly? FechaVigenciaHasta { get; set; }

    public bool Activo { get; set; }
}

// ── Response ─────────────────────────────────────────────────────────────────

/// <summary>Respuesta completa (sin campos de auditoría modificables).</summary>
public class AsignacionBaseResponse
{
    public int Id { get; set; }
    public int ConfigTurnoId { get; set; }
    public string Rol { get; set; } = string.Empty;
    public int PerfilId { get; set; }
    public DateOnly FechaVigenciaDesde { get; set; }
    public DateOnly? FechaVigenciaHasta { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public int? CreadoPor { get; set; }
}

/// <summary>Vista resumida con nombres de turno y guardia (para listados y selects).</summary>
public class AsignacionBaseSummaryResponse
{
    public int Id { get; set; }
    public string TurnoNombre { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public string GuardiaNombre { get; set; } = string.Empty;
    public string? GuardiaNumeroEmpleado { get; set; }
    public DateOnly FechaVigenciaDesde { get; set; }
    public DateOnly? FechaVigenciaHasta { get; set; }
    public bool Activo { get; set; }
}
