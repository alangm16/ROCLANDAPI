using RCD.Web.TruckCheck.Application.DTOs;

namespace RCD.Web.TruckCheck.Application.Interfaces
{
    public interface ISucursalService
    {
        Task<int> CrearSucursalAsync (CrearSucursalRequestDto request);
        Task<bool> ActualizarSucursalAsync(ActualizarSucursalRequestDto request);
        Task<bool> ActualizarEstadoSucursalAsync(ActualizarEstadoSucursalRequestDto request);
        Task<SucursalResponseDto?> ObtenerSucursalPorIdAsync(int id);
        Task<IEnumerable<SucursalResponseDto>> ObtenerTodasActivasAsync();
    }
}
