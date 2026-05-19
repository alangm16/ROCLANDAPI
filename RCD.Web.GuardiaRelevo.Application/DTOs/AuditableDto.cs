namespace RCD.Web.GuardiaRelevo.Application.DTOs.Common;

/// <summary>
/// Campos de auditoría comunes expuestos en los response DTOs
/// que provienen de entidades que heredan AuditableEntity.
/// </summary>
public abstract class AuditableDto
{
    public int Id { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public int? CreadoPor { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public int? ModificadoPor { get; set; }
}