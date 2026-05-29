namespace RCD.Web.TruckCheck.Domain.Models.Entities
{
    public class Zonas_Danio
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = null!;
        public bool Activo { get; set; }

        // Propiedad de navegación inversa
        public virtual ICollection<Checklist_Danios> ChecklistsConDanio { get; set; } = new List<Checklist_Danios>();
    }
}