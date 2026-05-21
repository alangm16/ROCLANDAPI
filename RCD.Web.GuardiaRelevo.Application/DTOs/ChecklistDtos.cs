using System.ComponentModel.DataAnnotations;

namespace RCD.Web.GuardiaRelevo.Application.DTOs;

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

// ── Request ──────────────────────────────────────────────────────────────────

public class GuardarRespuestaRequest
{
    [Required]
    public int PuntoId { get; set; }

    /// <summary>true = OK | false = No OK</summary>
    [Required]
    public bool Respuesta { get; set; }

    [MaxLength(500)]
    public string? Comentario { get; set; }
}

/// <summary>
/// Permite guardar múltiples respuestas en una sola llamada
/// (batch al cerrar el turno del participante).
/// </summary>
public class GuardarRespuestasBatchRequest
{
    [Required, MinLength(1)]
    public List<GuardarRespuestaRequest> Respuestas { get; set; } = [];
}

public class ActualizarRespuestaRequest
{
    /// <summary>true = OK | false = No OK</summary>
    [Required]
    public bool Respuesta { get; set; }

    [MaxLength(500)]
    public string? Comentario { get; set; }
}

// ── Response ─────────────────────────────────────────────────────────────────

public class ChecklistRespuestaResponse
{
    public int Id { get; set; }
    public int ParticipanteId { get; set; }
    public int PuntoId { get; set; }
    public string NombrePunto { get; set; } = string.Empty;
    public string CategoriaPunto { get; set; } = string.Empty;
    public bool Respuesta { get; set; }
    public string? Comentario { get; set; }
    public DateTime FechaRespuesta { get; set; }
}

/// <summary>
/// Comparativa saliente vs entrante por punto (alimenta la vista de discrepancias).
/// </summary>
public class DiscrepanciaRespuestaResponse
{
    public int PuntoId { get; set; }
    public string NombrePunto { get; set; } = string.Empty;
    public string CategoriaPunto { get; set; } = string.Empty;
    public bool? RespuestaSaliente { get; set; }
    public string? ComentarioSaliente { get; set; }
    public bool? RespuestaEntrante { get; set; }
    public string? ComentarioEntrante { get; set; }
    public bool EsDiscrepancia { get; set; }
}

public class DiscrepanciaResumenResponse
{
    public int RelevoId { get; set; }
    public DateOnly Fecha { get; set; }
    public string Turno { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public string Punto { get; set; } = string.Empty;
    public bool RespSaliente { get; set; }
    public string? ComentSaliente { get; set; }
    public bool RespEntrante { get; set; }
    public string? ComentEntrante { get; set; }
    public string TipoOrigen { get; set; } = string.Empty;
    public string EstadoIncidencia { get; set; } = string.Empty;
    public int? IncidenciaId { get; set; }
}