using RCD.Web.GuardiaRelevo.Domain.Models.Entities.Base;

namespace RCD.Web.GuardiaRelevo.Domain.Models.Entities;

public class Incidencia : AuditableEntity
{
    public int RelevoId { get; set; }
    public int PuntoId { get; set; }

    /// <summary>NoOk | Discrepancia</summary>
    public string TipoOrigen { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    /// <summary>Foto almacenada inline en la BD (VARBINARY MAX).</summary>
    public byte[]? Foto { get; set; }

    public string? MimeType { get; set; }

    /// <summary>Abierta | Resuelta</summary>
    public string Estado { get; set; } = "Abierta";

    public int? ResueltaPorId { get; set; }
    public DateTime? FechaResolucion { get; set; }
    public string? NotaResolucion { get; set; }

    // Navegación
    public Relevo Relevo { get; set; } = null!;
    public ChecklistPunto Punto { get; set; } = null!;
    public Perfil? ResueltaPor { get; set; }
}