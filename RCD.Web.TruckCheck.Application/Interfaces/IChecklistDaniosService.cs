using RCD.Web.TruckCheck.Application.DTOs;

namespace RCD.Web.TruckCheck.Application.Interfaces
{
    public interface IChecklistDaniosService
    {
        // Consultar los daños de un checklist específico
        Task<IEnumerable<ChecklistDanioResponseDto>> ObtenerDaniosPorChecklistAsync(int idChecklist);

        // Actualizar la nota de un daño si el guardia omitió un detalle o se equivocó
        Task<bool> ActualizarNotaDanioAsync(ActualizarChecklistDanioRequestDto request);

        // Eliminar un daño en caso de que el guardia haya presionado una zona por accidente
        Task<bool> EliminarDanioAsync(int idDanio);
    }
}