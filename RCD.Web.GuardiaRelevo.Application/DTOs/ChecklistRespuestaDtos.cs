using System.ComponentModel.DataAnnotations;

namespace RCD.Web.GuardiaRelevo.Application.DTOs.ChecklistRespuesta;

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