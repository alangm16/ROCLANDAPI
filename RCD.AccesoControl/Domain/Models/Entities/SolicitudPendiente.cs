namespace RCD.AccesoControl.Domain.Models.Entities;

public class SolicitudPendiente
{
    // Valores válidos para TipoRegistro — espejo del CHECK en la BD
    public static class Tipos
    {
        public const string Visitante = "Visitante";
        public const string Proveedor = "Proveedor";
        public const string Colaborador = "Colaborador";
    }

    public int Id { get; set; }

    /// <summary>
    /// Indica qué tabla de registro origina esta solicitud.
    /// Usar SolicitudPendiente.Tipos.* para asignar el valor.
    /// </summary>
    public string TipoRegistro { get; set; } = null!;

    public int RegistroId { get; set; }
    public int PersonaId { get; set; }
    public DateTime FechaSolicitud { get; set; } = DateTime.UtcNow;
    public string Estado { get; set; } = "Pendiente";
    public int? PerfilId { get; set; }

    // Navegación
    public Persona Persona { get; set; } = null!;
    public Perfil? PerfilResolutor { get; set; }
}