using RCD.Web.TruckCheck.Application.DTOs;

namespace RCD.Web.TruckCheck.Application.Interfaces
{
    public interface IVehiculoService
    {
        // 1. Crear: Entra el RequestDto, sale el ID generado (int).
        Task<int> CrearVehiculoAsync(CrearVehiculoRequestDto request);

        // 2. Actualizar: Entra el RequestDto, sale un bool (true si se actualizó, false si no existe).
        Task<bool> ActualizarVehiculoAsync(ActualizarVehiculoRequestDto request);

        // 3. Actualizar Estado (Soft Delete): Entra el RequestDto, sale un bool.
        Task<bool> ActualizarEstadoVehiculoAsync(ActualizarEstadoVehiculoRequestDto request);

        // 4. Buscar por ID: Entra el ID (int), sale el ResponseDto (puede ser null si no se encuentra).
        Task<VehiculoResponseDto?> ObtenerVehiculoPorIdAsync(int id);

        // 5. Listar todos
        Task<IEnumerable<VehiculoResponseDto>> ObtenerTodosActivosAsync();
    }
}