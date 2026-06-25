
using RCD.GuardiaRelevo.Application.DTOs;

namespace RCD.GuardiaRelevo.Application.Interfaces
{
    public interface IChecklistService
    {
        /// Guarda el rondín del guardia de forma atómica:
        /// inserta el checklist, los resultados por punto y, si el rondín
        /// es entrante (BME / BVE), genera las incidencias automáticamente
        /// comparando con el rondín saliente del mismo día.
        Task<GuardarChecklistResponseDto> GuardarAsync(GuardarChecklistDto dto);

        /// Historial de rondines con filtros opcionales.
        /// Si idGuardia es null devuelve todos (útil para supervisores).
        Task<List<ChecklistResumenDto>> GetHistorialAsync(
            int? idGuardia = null,
            DateTime? desde = null,
            DateTime? hasta = null);

        /// Detalle completo de un rondín: cabecera + resultado de cada punto.
        /// Lanza NotFoundException si el Id no existe.
        Task<ChecklistDetalleDto> GetDetalleAsync(int idChecklist);
        Task<EstadoDiaDto> GetEstadoDiaAsync(DateOnly fechaLocal);
    }
}
