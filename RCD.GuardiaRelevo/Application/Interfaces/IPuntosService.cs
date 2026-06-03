
using RCD.GuardiaRelevo.Application.DTOs;

namespace RCD.GuardiaRelevo.Application.Interfaces
{
    public interface IPuntosService
    {
        /// <summary>
        /// Devuelve todos los puntos activos ordenados por Orden ascendente,
        /// agrupables por Categoria en la app.
        /// </summary>
        Task<List<PuntoDto>> GetActivosAsync();
    }
}
