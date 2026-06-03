using RCD.GuardiaRelevo.Application.DTOs;

namespace RCD.GuardiaRelevo.Application.Interfaces
{
    public interface IFotosService
    {
        /// Adjunta una foto comprimida a un checklist existente.
        /// Devuelve el Id de la foto generada.
        Task<int> AgregarAsync(AgregarFotoDto dto);

        /// Devuelve los bytes de una foto específica para mostrarla en la app.
        /// Lanza NotFoundException si el Id no existe.
        Task<(byte[] Foto, string MimeType)> GetAsync(int idFoto);
    }
}
