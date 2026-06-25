using RCD.TruckCheck.Domain.Models.Entities;

public class Mantenimiento
{
    public int Id { get; set; }

    public int IdVehiculo { get; set; }
    public int IdTipoMantenimiento { get; set; }
    public int IdSupervisor { get; set; }

    public DateTime FechaRealizacion { get; set; }
    public int KmAlMomento { get; set; }

    public decimal? Costo { get; set; }
    public string? Taller { get; set; }
    public string? Observaciones { get; set; }

    public DateTime FechaCreacion { get; set; }

    public Vehiculo Vehiculo { get; set; } = null!;
    public TiposMantenimiento TipoMantenimiento { get; set; } = null!;
}