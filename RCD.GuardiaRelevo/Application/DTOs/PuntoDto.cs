
namespace RCD.GuardiaRelevo.Application.DTOs
{
    public class PuntoDto
    {
        public int Id { get; set; }
        public string Categoria { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public int Orden { get; set; }
    }
}
