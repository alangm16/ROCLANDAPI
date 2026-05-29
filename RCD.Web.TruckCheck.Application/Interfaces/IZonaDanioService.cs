using RCD.Web.TruckCheck.Application.DTOs;

namespace RCD.Web.TruckCheck.Application.Interfaces
{
    public interface IZonaDanioService
    {
        Task<int> CrearZonaAsync(CrearZonaRequestDto request);
        Task<bool> ActualizarZonaAsync(ActualizarZonaRequestDto request);
        Task<bool> ActualizarEstadoZonaAsync(ActualizarEstadoZonaRequestDto request);
        Task<ZonaResponseDto?> ObtenerZonaPorIdAsync(int id);
        Task<IEnumerable<ZonaResponseDto>> ObtenerTodasActivasAsync();
        Task<IEnumerable<ZonaResponseDto>> ObtenerTodasAsync();
    }
}