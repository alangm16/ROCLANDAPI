using RCD.Web.GuardiaRelevo.Application.DTOs.Common;
using System.ComponentModel.DataAnnotations;

namespace RCD.Web.GuardiaRelevo.Application.DTOs.Incidencia;

// ── Request ──────────────────────────────────────────────────────────────────

public class CrearIncidenciaRequest
{
    [Required]
    public int RelevoId { get; set; }

    [Required]
    public int PuntoId { get; set; }

    /// <summary>NoOk | Discrepancia</summary>
    [Required, MaxLength(20)]
    public string TipoOrigen { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Descripcion { get; set; }

    /// <summary>Foto en Base64 enviada desde la app móvil.</summary>
    public string? FotoBase64 { get; set; }

    [MaxLength(50)]
    public string? MimeType { get; set; }
}

public class ActualizarIncidenciaRequest
{
    [MaxLength(500)]
    public string? Descripcion { get; set; }

    /// <summary>Foto actualizada en Base64.</summary>
    public string? FotoBase64 { get; set; }

    [MaxLength(50)]
    public string? MimeType { get; set; }
}

public class ResolverIncidenciaRequest
{
    [Required]
    public int ResueltaPorId { get; set; }

    [Required, MaxLength(500)]
    public string NotaResolucion { get; set; } = string.Empty;
}

public class FiltrarIncidenciasRequest
{
    public int? RelevoId { get; set; }
    public int? PuntoId { get; set; }
    public string? TipoOrigen { get; set; }   // NoOk | Discrepancia
    public string? Estado { get; set; }   // Abierta | Resuelta
    public DateOnly? FechaDesde { get; set; }
    public DateOnly? FechaHasta { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

// ── Response ─────────────────────────────────────────────────────────────────

/// <summary>Detalle completo de una incidencia.</summary>
public class IncidenciaResponse : AuditableDto
{
    public int RelevoId { get; set; }
    public DateOnly FechaRelevo { get; set; }
    public int PuntoId { get; set; }
    public string NombrePunto { get; set; } = string.Empty;
    public string CategoriaPunto { get; set; } = string.Empty;

    /// <summary>NoOk | Discrepancia</summary>
    public string TipoOrigen { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    /// <summary>
    /// URL o Base64 de la foto según la estrategia de exposición elegida.
    /// Null cuando la incidencia es solo textual.
    /// </summary>
    public string? FotoBase64 { get; set; }
    public string? MimeType { get; set; }

    /// <summary>Abierta | Resuelta</summary>
    public string Estado { get; set; } = string.Empty;

    public int? ResueltaPorId { get; set; }
    public string? ResueltaPorNombre { get; set; }
    public DateTime? FechaResolucion { get; set; }
    public string? NotaResolucion { get; set; }
}

/// <summary>Fila para listados rápidos de incidencias.</summary>
public class IncidenciaListResponse
{
    public int Id { get; set; }
    public int RelevoId { get; set; }
    public DateOnly FechaRelevo { get; set; }
    public string NombrePunto { get; set; } = string.Empty;
    public string CategoriaPunto { get; set; } = string.Empty;
    public string TipoOrigen { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public bool TieneFoto { get; set; }
    public DateTime FechaCreacion { get; set; }
}