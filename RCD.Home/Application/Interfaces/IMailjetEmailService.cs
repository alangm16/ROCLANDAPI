using RCD.Home.Application.DTOs;

namespace RCD.Home.Application.Interfaces
{
    public interface IMailjetEmailService
    {
        Task SendContactoEmailAsync(ContactoDto contacto);
    }
}