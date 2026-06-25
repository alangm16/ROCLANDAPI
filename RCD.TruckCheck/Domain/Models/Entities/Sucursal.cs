
namespace RCD.TruckCheck.Domain.Models.Entities
{
    public class Sucursal
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public int? DistanciaCEDIS { get; set; } 
        public bool Activo { get; set; } = true;

        public ICollection<Checklist> Checklists { get; set; } = new List<Checklist>();
    }
}
