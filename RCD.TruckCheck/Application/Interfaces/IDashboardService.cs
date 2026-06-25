using RCD.TruckCheck.Application.DTOs;

namespace RCD.TruckCheck.Application.Interfaces
{
    public interface IDashboardService
    {
        // KPIs principales
        Task<KpiCamionesAfueraDto> ObtenerTotalCamionesAfueraAsync();
        Task<KpiSalidasHoyDto> ObtenerTotalSalidasHoyAsync();
        Task<KpiPromedioMinutosFueraDto> ObtenerPromedioMinutosFueraAsync();

        // Lista detallada de camiones actualmente fuera (con chofer, sucursal destino, tiempo)
        Task<IEnumerable<CamionAfueraDto>> ObtenerCamionesAfueraAsync();
        Task<IEnumerable<CamionDentroDto>> ObtenerCamionesDentroAsync();

        // Estadísticas de frecuencia
        Task<IEnumerable<SucursalFrecuenciaDto>> ObtenerSucursalesMasVisitadasAsync(int top = 5);
        Task<IEnumerable<VehiculoFrecuenciaDto>> ObtenerVehiculosMasActivosAsync(int top = 5);

        // Flujo de movimientos
        Task<IEnumerable<FlujoHorarioDto>> ObtenerFlujoPorHoraAsync(DateTime? fecha = null);
        Task<IEnumerable<ViajesCamionMensualDto>> ObtenerViajesPorCamionAsync(int anio);
        Task<IEnumerable<FlujoMensualDto>> ObtenerFlujoMensualAsync(int? anio = null);

        // (Opcional) Dashboard completo en una sola llamada
        Task<DashboardResumenDto> ObtenerDashboardResumenAsync();
    }
}
