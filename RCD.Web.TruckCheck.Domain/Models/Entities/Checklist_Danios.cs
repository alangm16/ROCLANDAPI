namespace RCD.Web.TruckCheck.Domain.Models.Entities
{
    public class Checklist_Danios
    {
        public int Id { get; set; }
        public int IdChecklist { get; set; }
        public int IdZonaDanio { get; set; }
        public string? Notas { get; set; } = null;

        // Propiedades de navegación
        public virtual Checklist Checklist { get; set; } = null!;
        public virtual Zonas_Danio ZonaDanio { get; set; } = null!;
    }
}