
namespace RCD.GuardiaRelevo.Domain.Models.Entities
{
    public class ChecklistPuntos
    {
        public int Id { get; set; }
        public int IdChecklist { get; set; }
        public int IdPunto { get; set; }
        public bool Estado { get; set; }
    }
}
