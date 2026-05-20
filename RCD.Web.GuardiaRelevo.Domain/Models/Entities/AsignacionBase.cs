using RCD.Web.GuardiaRelevo.Domain.Models.Entities.Base;

namespace RCD.Web.GuardiaRelevo.Domain.Models.Entities;

public class AsignacionBase
{
    public int Id { get; set; }
    public int ConfigTurnoId { get; set; }
    public string Rol { get; set; } = string.Empty; // "Saliente" o "Entrante"
    public int PerfilId { get; set; }
    public DateOnly FechaVigenciaDesde { get; set; }
    public DateOnly? FechaVigenciaHasta { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public int? CreadoPor { get; set; }

    // Navegación
    public ConfigTurno ConfigTurno { get; set; } = null!;
    public Perfil Perfil { get; set; } = null!;
}