
namespace RCD.Home.Domain.Models.Entities.Base
{
    public class AuditableEntity
    {
        public int Id { get; set; }
        public bool Activo { get; set; } = true;
        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
        public int? CreadoPorId { get; set; }  // SuperAdminUsuarioId
        public DateTime? FechaModificacion { get; set; }
        public int? ModificadoPorId { get; set; }  // SuperAdminUsuarioId
    }
}
