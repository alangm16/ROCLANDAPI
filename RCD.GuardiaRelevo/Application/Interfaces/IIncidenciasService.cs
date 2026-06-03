
using RCD.GuardiaRelevo.Application.DTOs;

namespace RCD.GuardiaRelevo.Application.Interfaces
{
    public interface IIncidenciasService
    {
        /// Lista de incidencias con filtros opcionales.
        /// resuelta = null  → todas
        /// resuelta = false → solo abiertas (default útil para la app)
        /// resuelta = true  → solo cerradas
        Task<List<IncidenciaDto>> GetAsync(bool? resuelta = false);

        /// Marca una incidencia como resuelta y registra la fecha.
        /// Lanza NotFoundException si el Id no existe.
        /// Lanza InvalidOperationException si ya está resuelta.
        Task ResolverAsync(int idIncidencia);
    }
}
