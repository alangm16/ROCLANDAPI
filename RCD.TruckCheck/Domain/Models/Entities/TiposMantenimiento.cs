namespace RCD.TruckCheck.Domain.Models.Entities
{
    public class TiposMantenimiento
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public bool Activo { get; set; }

        public ICollection<ProgramasMantenimiento> ProgramasMantenimiento { get; set; }
       = new List<ProgramasMantenimiento>();
        public ICollection<Mantenimiento> Mantenimientos { get; set; } = new List<Mantenimiento>();
    }
}
