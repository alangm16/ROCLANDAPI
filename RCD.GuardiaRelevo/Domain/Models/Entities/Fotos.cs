
namespace RCD.GuardiaRelevo.Domain.Models.Entities
{
    public class Fotos
    {
        public int Id { get; set; }
        public int IdChecklist { get; set; }
        public byte[] Foto { get; set; } = Array.Empty<byte>();
        public string MimeType { get; set; } = string.Empty;
        public DateTime FechaCreacion { get; set; } = DateTime.Now;
    }
}
