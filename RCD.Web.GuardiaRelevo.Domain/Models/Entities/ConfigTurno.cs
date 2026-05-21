using RCD.Web.GuardiaRelevo.Domain.Models.Entities.Base;

namespace RCD.Web.GuardiaRelevo.Domain.Models.Entities;

public class ConfigTurno : AuditableEntity
{
    public string Nombre { get; set; } = string.Empty;

    // Horarios reales (producción)
    public TimeOnly HoraInicioSaliente { get; set; }
    public TimeOnly HoraFinSaliente { get; set; }
    public TimeOnly HoraInicioEntrante { get; set; }
    public TimeOnly HoraFinEntrante { get; set; }

    // Horarios simulados (modo prueba)
    public TimeOnly? HoraInicioSalientePrueba { get; set; }
    public TimeOnly? HoraFinSalientePrueba { get; set; }
    public TimeOnly? HoraInicioEntrantePrueba { get; set; }
    public TimeOnly? HoraFinEntrantePrueba { get; set; }

    // Navegación
    public ICollection<Relevo> Relevos { get; set; } = [];
    public ICollection<AsignacionBase> Asignaciones { get; set; } = [];
}