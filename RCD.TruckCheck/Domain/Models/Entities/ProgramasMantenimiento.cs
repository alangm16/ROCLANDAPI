
namespace RCD.TruckCheck.Domain.Models.Entities
{
    public class ProgramasMantenimiento
    {
        public int Id { get; set; }
        public int IdVehiculo { get; set; }
        public int IdTipoMantenimiento { get; set; }
        public int? IntervaloKm { get; set;  }
        public int? IntervaloDias { get; set; }
        public bool Activo { get; set; }

        public TiposMantenimiento TipoMantenimiento { get; set; } = null!;
        public Vehiculo Vehiculo { get; set; } = null!;
    }
}
