using RCD.Web.GuardiaRelevo.Application.DTOs.Common;
using System.ComponentModel.DataAnnotations;

namespace RCD.Web.GuardiaRelevo.Application.DTOs.ChecklistPunto;

// ── Request ──────────────────────────────────────────────────────────────────

public class CrearChecklistPuntoRequest
{
    [Required, MaxLength(100)]
    public string Categoria { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Descripcion { get; set; }

    public int Orden { get; set; }
}

public class ActualizarChecklistPuntoRequest
{
    [Required, MaxLength(100)]
    public string Categoria { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Descripcion { get; set; }

    public int Orden { get; set; }
    public bool Activo { get; set; }
}

public class ReordenarChecklistPuntosRequest
{
    /// <summary>Lista de { Id, Orden } para actualizar el orden en bloque.</summary>
    [Required, MinLength(1)]
    public List<PuntoOrdenItem> Items { get; set; } = [];
}

public class PuntoOrdenItem
{
    [Required]
    public int Id { get; set; }
    [Required]
    public int Orden { get; set; }
}

// ── Response ─────────────────────────────────────────────────────────────────

public class ChecklistPuntoResponse : AuditableDto
{
    public string Categoria { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int Orden { get; set; }
}

/// <summary>
/// Agrupa los puntos por categoría para renderizar el checklist en la app.
/// </summary>
public class ChecklistPuntosPorCategoriaResponse
{
    public string Categoria { get; set; } = string.Empty;
    public List<ChecklistPuntoItemResponse> Puntos { get; set; } = [];
}

public class ChecklistPuntoItemResponse
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int Orden { get; set; }
}