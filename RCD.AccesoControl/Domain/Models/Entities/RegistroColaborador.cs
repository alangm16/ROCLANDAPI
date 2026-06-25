using System.ComponentModel.DataAnnotations.Schema;

namespace RCD.AccesoControl.Domain.Models.Entities;

public class RegistroColaborador
{
    public int Id { get; set; }
    public int PersonaId { get; set; }
    public int MotivoId { get; set; }

    /// <summary>
    /// Empresa outsourcing o contratista que envía al colaborador.
    /// Distinto de Persona.Empresa: aquí se registra al proveedor de servicio,
    /// no el dato de identificación de la persona.
    /// </summary>
    public string? EmpresaContratista { get; set; }

    /// <summary>
    /// Placas del vehículo si el colaborador llega con unidad propia
    /// (común en cuadrillas de mantenimiento).
    /// </summary>
    public string? UnidadPlacas { get; set; }

    public DateTime FechaEntrada { get; set; }
    public int PerfilEntradaId { get; set; }
    public DateTime? FechaSalida { get; set; }
    public int? GafeteId { get; set; }
    public int? PerfilSalidaId { get; set; }
    public string EstadoAcceso { get; set; } = "Pendiente";
    public bool ConsentimientoFirmado { get; set; } = false;
    public string? Observaciones { get; set; }
    public string? IPSolicitud { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public int? CreadoPor { get; set; }

    [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
    public TimeSpan? HoraEntrada { get; set; }

    [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
    public TimeSpan? HoraSalida { get; set; }

    [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
    public int? MinutosEstancia { get; set; }

    // Navegación
    public Persona Persona { get; set; } = null!;
    public MotivoVisita Motivo { get; set; } = null!;
    public Perfil PerfilEntrada { get; set; } = null!;
    public Perfil? PerfilSalida { get; set; }
    public Gafete? Gafete { get; set; }
}