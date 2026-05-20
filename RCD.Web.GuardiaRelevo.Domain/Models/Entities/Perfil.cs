using RCD.Web.GuardiaRelevo.Domain.Models.Entities.Base;

namespace RCD.Web.GuardiaRelevo.Domain.Models.Entities;

public class Perfil : AuditableEntity
{
    public int SuperAdminUsuarioId { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string? NumeroEmpleado { get; set; }
    public string? Turno { get; set; }
    public ICollection<Participante> Participantes { get; set; } = [];
    public ICollection<Incidencia> IncidenciasResueltas { get; set; } = [];
    public ICollection<AsignacionBase> AsignacionesBase { get; set; } = [];
}