using RCD.Web.TruckCheck.Application.DTOs;
using RCD.Web.TruckCheck.Application.DTOs.Common;

namespace RCD.Web.TruckCheck.Application.Interfaces
{
    public interface IChecklistService
    {
        Task<int> CrearChecklistAsync(CrearChecklistRequestDto request);

        Task<ChecklistDetalleResponseDto?> ObtenerChecklistPorIdAsync(int id);

        Task<ResultadoPaginado<ChecklistHistorialResponseDto>> ObtenerHistorialAsync(FiltroChecklistRequestDto filtro);

        Task<CatalogosMobileResponseDto> ObtenerCatalogosParaMovilAsync();
    }
}