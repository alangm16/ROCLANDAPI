
namespace RCD.GuardiaRelevo.Domain.Models.Entities
{
    public class Incidencias
    {
        public int Id { get; set; }
        public int IdChecklistSaliente { get; set; }
        public int IdChecklistEntrante { get; set; }
        public int IdPunto { get; set; }
        public DateTime FechaDeteccion { get; set; } = DateTime.Now;
        public bool Resuelta { get; set; } = false;
        public DateTime? FechaResolucion { get; set; }
    }
}
