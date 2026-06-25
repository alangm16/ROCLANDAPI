using RCD.GuardiaRelevo.Application.DTOs;

namespace RCD.GuardiaRelevo.Application.Interfaces
{
    public interface IDashboardService
    {
        Task<DashboardResumenDto> GetResumenAsync();
        Task<List<ChecklistsPorDiaDto>> GetChecklistsPorDiaAsync(int dias = 7);
        Task<Dictionary<string, int>> GetIncidenciasPorEstadoAsync();
        Task<List<IncidenciasPorDiaDto>> GetIncidenciasPorDiaAsync(int dias = 30);
    }
}