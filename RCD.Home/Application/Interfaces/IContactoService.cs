using RCD.Home.Application.DTOs;

namespace RCD.Home.Application.Interfaces
{
    public interface IContactoService
    {
        Task HandleAsync(ContactoDto contacto);
    }
}
