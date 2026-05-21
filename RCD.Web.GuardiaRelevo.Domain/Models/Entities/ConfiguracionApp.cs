namespace RCD.Web.GuardiaRelevo.Domain.Models.Entities;

/// <summary>
/// Configuración global del módulo de relevo (única fila, Id = 1).
/// No hereda de AuditableEntity porque no tiene FechaCreacion ni CreadoPor.
/// </summary>
public class ConfiguracionApp
{
    public int Id { get; set; } = 1;          // Siempre 1
    public string ZonaHoraria { get; set; } = "America/Monterrey";
    public int OffsetUTCMinutos { get; set; } = -360;  // CST: UTC-6
    public string ModoActivo { get; set; } = "Produccion"; // "Produccion" | "Prueba"
    public bool SoloLunesViernes { get; set; } = true;

    public int? GuardiaA_PerfilId { get; set; }
    public int? GuardiaB_PerfilId { get; set; }

    public DateTime FechaModificacion { get; set; } = DateTime.UtcNow;
    public int? ModificadoPor { get; set; }

    // Navegación
    public Perfil? GuardiaA { get; set; }
    public Perfil? GuardiaB { get; set; }
}