

namespace RCD.GuardiaRelevo.Domain.Models.Entities
{
    public class Checklist
    {
        public int Id { get; set; }
        public int IdGuardia { get; set; }
        public DateTime FechaHora { get; set; } = DateTime.Now;
        public string TipoRondin { get; set; } = string.Empty;
        public string? Observacion { get; set; }
        public byte[]? Firma { get; set; }
    }
}
