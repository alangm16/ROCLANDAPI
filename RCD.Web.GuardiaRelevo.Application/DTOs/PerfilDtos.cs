using System.ComponentModel.DataAnnotations;

namespace RCD.Web.GuardiaRelevo.Application.DTOs;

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

public class UsuarioSuperAdminAsignadoDto
{
    public int SuperAdminUsuarioId { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string RolProyecto { get; set; } = string.Empty;  // Guardia, Supervisor, Gerente
    public bool TienePerfilLocal { get; set; }               // si ya existe en TBL_ROCLAND_RELEVO_PERFILES
    public int? PerfilLocalId { get; set; }                  // Id del perfil si existe
}