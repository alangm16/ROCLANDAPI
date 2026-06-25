
namespace RCD.TruckCheck.Domain.Models.Entities
{
    public class Vehiculo
    {
        public int Id { get; set; }
        public string Placas { get; set; } = string.Empty;
        public int UltimoKilometraje { get; set; }
        public string? Marca { get; set; }
        public string? Modelo { get; set; }
        public int? Anio { get; set; }
        public int? CapacidadTanque { get; set; }
        public bool Activo { get; set; } = true;

        public ICollection<Checklist> Checklists { get; set; } = new List<Checklist>();
        public ICollection<ProgramasMantenimiento> ProgramasMantenimiento { get; set; } = new List<ProgramasMantenimiento>();
        public ICollection<Mantenimiento> Mantenimientos { get; set; } = new List<Mantenimiento>();
    }
}
