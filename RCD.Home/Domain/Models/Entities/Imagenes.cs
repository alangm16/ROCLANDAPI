using RCD.Home.Domain.Models.Entities.Base;

namespace RCD.Home.Domain.Models.Entities
{
    public class Imagenes : AuditableEntity
    {
        public string NombreArchivo { get; set; } = string.Empty;
        public string? NombreOriginal { get; set; }
        public string? Titulo { get; set; }
        public string? EnlaceDestino { get; set; }
        public int Orden { get; set; }
        public bool MostrarEnCarrusel { get; set; }
        public bool MostrarEnSeccion { get; set; }
    }
}