using RCD.Web.GuardiaRelevo.Domain.Models.Entities.Base;

namespace RCD.Web.GuardiaRelevo.Domain.Models.Entities;

public class Participante : AuditableEntity
{
    public int RelevoId { get; set; }
    public int PerfilId { get; set; }

    /// <summary>Saliente | Entrante</summary>
    public string Rol { get; set; } = string.Empty;

    /// <summary>Pendiente | EnCurso | Completado | Expirado</summary>
    public string Estado { get; set; } = "Pendiente";

    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public string? FirmaBase64 { get; set; }
    public string? Observaciones { get; set; }

    // Navegación
    public Relevo Relevo { get; set; } = null!;
    public Perfil Perfil { get; set; } = null!;
    public ICollection<ChecklistRespuesta> Respuestas { get; set; } = [];
}