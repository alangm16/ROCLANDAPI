using RCD.Web.TruckCheck.Application.DTOs;

namespace RCD.Web.TruckCheck.Application.Interfaces
{
    public interface IChoferService
    {
        Task<int> CrearChoferAsync(CrearChoferRequestDto request);
        Task<bool> ActualizarChoferAsync(ActualizarChoferRequestDto request);
        Task<bool> ActualizarEstadoChoferAsync(ActualizarEstadoChoferRequestDto request);
        Task<ChoferResponseDto?> ObtenerChoferPorIdAsync(int id);
        Task<IEnumerable<ChoferResponseDto>> ObtenerTodosActivosAsync();
    }
}
