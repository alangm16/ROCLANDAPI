using Microsoft.AspNetCore.Http;

namespace RCD.Home.Application.Interfaces
{
    public interface IImagenStorageService
    {
        Task<string> GuardarAsync(IFormFile archivo);
        Task EliminarAsync(string? nombreArchivo);
        string ObtenerUrlPublica(string nombreArchivo);
    }
}