
namespace RCD.Web.TruckCheck.Application.DTOs
{
    public class PerfilContextoDto
    {
        public int SuperAdminUsuarioId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string NombreRol { get; set; } = string.Empty;
        public int NivelRol { get; set; }
        public string Plataforma { get; set; } = string.Empty;
    }
}
