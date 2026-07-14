using System.ComponentModel.DataAnnotations;

namespace RCD.Home.Application.DTOs
{
    public class ContactoDto
    {
        [Required]
        public string Nombre { get; set; } = string.Empty;

        public string Telefono { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Correo { get; set; } = string.Empty;

        public string Empresa { get; set; } = string.Empty;

        [Required]
        public string Mensaje { get; set; } = string.Empty;
    }
}
