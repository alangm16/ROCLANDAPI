using RCD.GuardiaRelevo.Domain.Models.Entities.Base;

namespace RCD.GuardiaRelevo.Domain.Models.Entities
{
    public class Puntos : AuditableEntity
    {
        public string Categoria { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; } = string.Empty;
        public int Orden { get; set; }
    }
}
