using RCD.Web.GuardiaRelevo.Domain.Models.Entities.Base;

namespace RCD.Web.GuardiaRelevo.Domain.Models.Entities;

public class ChecklistPunto : AuditableEntity
{
    public string Categoria { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int Orden { get; set; }

    public ICollection<ChecklistRespuesta> Respuestas { get; set; } = [];
    public ICollection<Incidencia> Incidencias { get; set; } = [];
}