using RCD.Web.GuardiaRelevo.Application.DTOs.Common;
using System.ComponentModel.DataAnnotations;

namespace RCD.Web.GuardiaRelevo.Application.DTOs.Perfil;

// ── Request ──────────────────────────────────────────────────────────────────

public class CrearPerfilRequest
{
    [Required]
    public int SuperAdminUsuarioId { get; set; }

    [Required, MaxLength(150)]
    public string NombreCompleto { get; set; } = string.Empty;

    [MaxLength(30)]
    public string? NumeroEmpleado { get; set; }

    /// <summary>Diurno | Nocturno | Mixto | null</summary>
    [MaxLength(20)]
    public string? Turno { get; set; }
}

public class ActualizarPerfilRequest
{
    [Required, MaxLength(150)]
    public string NombreCompleto { get; set; } = string.Empty;

    [MaxLength(30)]
    public string? NumeroEmpleado { get; set; }

    /// <summary>Diurno | Nocturno | Mixto | null</summary>
    [MaxLength(20)]
    public string? Turno { get; set; }
}

// ── Response ─────────────────────────────────────────────────────────────────

/// <summary>Detalle completo de un perfil.</summary>
public class PerfilResponse : AuditableDto
{
    public int SuperAdminUsuarioId { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string? NumeroEmpleado { get; set; }
    public string? Turno { get; set; }
}

/// <summary>Vista resumida para listas y selects.</summary>
public class PerfilSummaryResponse
{
    public int Id { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string? NumeroEmpleado { get; set; }
    public string? Turno { get; set; }
    public bool Activo { get; set; }
}