using RCD.Web.GuardiaRelevo.Domain.Models.Entities.Base;

namespace RCD.Web.GuardiaRelevo.Domain.Models.Entities;

public class Relevo : AuditableEntity
{
    public int ConfigTurnoId { get; set; }
    public DateOnly Fecha { get; set; }

    /// <summary>Pendiente | EnCurso | Completado | Incompleto</summary>
    public string Estado { get; set; } = "Pendiente";

    // Navegación
    public ConfigTurno ConfigTurno { get; set; } = null!;
    public ICollection<Participante> Participantes { get; set; } = [];
    public ICollection<Incidencia> Incidencias { get; set; } = [];
}