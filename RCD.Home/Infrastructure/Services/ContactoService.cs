using RCD.Home.Application.DTOs;
using RCD.Home.Application.Interfaces;

namespace RCD.Home.Infrastructure.Services
{
    public class ContactoService : IContactoService
    {
        private readonly IMailjetEmailService _mailjetEmailService;

        public ContactoService(IMailjetEmailService mailjetEmailService)
        {
            _mailjetEmailService = mailjetEmailService;
        }

        public async Task HandleAsync(ContactoDto contacto)
        {
            if (string.IsNullOrWhiteSpace(contacto.Correo))
                throw new ArgumentException("Correo requerido");

            await _mailjetEmailService.SendContactoEmailAsync(contacto);
        }
    }
}