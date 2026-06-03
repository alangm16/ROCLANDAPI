using Microsoft.EntityFrameworkCore;
using RCD.GuardiaRelevo.Application.DTOs;
using RCD.GuardiaRelevo.Application.Interfaces;
using RCD.GuardiaRelevo.Infrastructure.Data;

namespace RCD.GuardiaRelevo.Infrastructure.Services
{
    public class PuntosService : IPuntosService
    {
        private readonly GuardiaRelevoDbContext _db;

        public PuntosService(GuardiaRelevoDbContext db)
        {
            _db = db;
        }

        // ── GetActivosAsync ──────────────────────────────────────────────────────
        /// Devuelve los puntos activos del catálogo ordenados por Orden ascendente.
        /// La app los agrupa por Categoria para presentarlos en el formulario del rondín.
        public async Task<List<PuntoDto>> GetActivosAsync()
        {
            return await _db.Puntos
                .AsNoTracking()
                .Where(p => p.Activo)
                .OrderBy(p => p.Orden)
                .Select(p => new PuntoDto
                {
                    Id = p.Id,
                    Categoria = p.Categoria,
                    Nombre = p.Nombre,
                    Descripcion = p.Descripcion,
                    Orden = p.Orden
                })
                .ToListAsync();
        }
    }
}