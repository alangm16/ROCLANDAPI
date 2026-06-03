using System.ComponentModel.DataAnnotations;

namespace RCD.GuardiaRelevo.Application.DTOs;
public class GuardarChecklistDto
{
    /// Tipo de rondín según turno y rol del guardia.
    /// Valores válidos: AMS | BME | AVS | BVE
    /// La app determina cuál corresponde según la hora actual.
    [Required]
    [RegularExpression("^(AMS|BME|AVS|BVE)$",
        ErrorMessage = "TipoRondin debe ser AMS, BME, AVS o BVE.")]
    public string TipoRondin { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Observacion { get; set; }

    /// Firma del guardia como arreglo de bytes (comprimida en la app).
    public byte[]? Firma { get; set; }

    /// Resultado de cada punto activo del catálogo.
    /// La app debe enviar todos los puntos activos; no se permiten omisiones.
    [Required]
    [MinLength(1, ErrorMessage = "Se requiere al menos un punto en el rondín.")]
    public List<ChecklistPuntoItemDto> Puntos { get; set; } = [];
}

public class ChecklistPuntoItemDto
{
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "IdPunto debe ser mayor a 0.")]
    public int IdPunto { get; set; }

    [Required]
    public bool Estado { get; set; }   // true = OK  |  false = Problema
}

public class GuardarChecklistResponseDto
{
    public int IdChecklist { get; set; }
    public int IncidenciasGeneradas { get; set; }
}

public class ChecklistResumenDto
{
    public int Id { get; set; }
    public DateTime FechaHoraLocal { get; set; }
    public string TipoRondin { get; set; } = string.Empty;
    public string DescripcionRondin { get; set; } = string.Empty;
    public int IdGuardia { get; set; }
    public string Guardia { get; set; } = string.Empty;
    public bool TodoOk { get; set; }
    public bool TieneFirma { get; set; }
}

public class ChecklistDetalleDto
{
    public int Id { get; set; }
    public DateTime FechaHoraLocal { get; set; }
    public string TipoRondin { get; set; } = string.Empty;
    public string DescripcionRondin { get; set; } = string.Empty;
    public int IdGuardia { get; set; }
    public string Guardia { get; set; } = string.Empty;
    public string? Observacion { get; set; }
    public bool TieneFirma { get; set; }

    public List<ChecklistPuntoDetalleDto> Puntos { get; set; } = [];
}

/// Resultado de un punto dentro del detalle de un rondín.
public class ChecklistPuntoDetalleDto
{
    public int IdPunto { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int Orden { get; set; }
    public bool Estado { get; set; }   // true = OK  |  false = Problema
}