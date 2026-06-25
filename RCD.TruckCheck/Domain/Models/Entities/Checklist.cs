
namespace RCD.TruckCheck.Domain.Models.Entities
{
    public class Checklist
    {
        public int Id { get; set;  }
        public DateTime FechaHora { get; set; }
        public string TipoRegistro { get; set; } = string.Empty;
        public int IdSucursal { get; set; }
        public int IdVehiculo { get; set; }
        public bool Candados { get; set; }
        public bool Licencia { get; set; }
        public bool SinDaniosNuevos { get; set; }
        public bool LlantasBienEstado { get; set; }
        public bool LucesFuncionando { get; set; }
        public bool SinFugasVisibles { get; set; }
        public int Kilometraje { get; set; }
        public int NivelCombustible { get; set; }
        public string NombreChofer { get; set; } = string.Empty;
        public int? IdChofer { get; set; }
        public int IdGuardia { get; set; }
        public string? Observacion { get; set; } = string.Empty;
        public DateTime FechaCreacion { get; set; }

        // Propiedades de navegación
        public Sucursal Sucursal { get; set; } = null!;
        public Vehiculo Vehiculo { get; set; } = null!;
        public Chofer? Chofer { get; set; }
        public ICollection<Checklist_Danios> DaniosReportados { get; set; } = new List<Checklist_Danios>();
    }
}
