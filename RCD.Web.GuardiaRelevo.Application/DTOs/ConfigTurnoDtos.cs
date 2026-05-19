using RCD.Web.GuardiaRelevo.Application.DTOs.Common;
using System.ComponentModel.DataAnnotations;

namespace RCD.Web.GuardiaRelevo.Application.DTOs.ConfigTurno;

// ── Request ──────────────────────────────────────────────────────────────────

public class CrearConfigTurnoRequest
{
    [Required, MaxLength(30)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    public TimeOnly HoraInicioSaliente { get; set; }

    [Required]
    public TimeOnly HoraFinSaliente { get; set; }

    [Required]
    public TimeOnly HoraInicioEntrante { get; set; }

    [Required]
    public TimeOnly HoraFinEntrante { get; set; }
}

public class ActualizarConfigTurnoRequest
{
    [Required, MaxLength(30)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    public TimeOnly HoraInicioSaliente { get; set; }

    [Required]
    public TimeOnly HoraFinSaliente { get; set; }

    [Required]
    public TimeOnly HoraInicioEntrante { get; set; }

    [Required]
    public TimeOnly HoraFinEntrante { get; set; }
}

// ── Response ─────────────────────────────────────────────────────────────────

public class ConfigTurnoResponse : AuditableDto
{
    public string Nombre { get; set; } = string.Empty;
    public TimeOnly HoraInicioSaliente { get; set; }
    public TimeOnly HoraFinSaliente { get; set; }
    public TimeOnly HoraInicioEntrante { get; set; }
    public TimeOnly HoraFinEntrante { get; set; }
}

/// <summary>Vista resumida para selects y combos.</summary>
public class ConfigTurnoSummaryResponse
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }

    public TimeOnly HoraInicioSaliente { get; set; }
    public TimeOnly HoraFinSaliente { get; set; }
    public TimeOnly HoraInicioEntrante { get; set; }
    public TimeOnly HoraFinEntrante { get; set; }
}