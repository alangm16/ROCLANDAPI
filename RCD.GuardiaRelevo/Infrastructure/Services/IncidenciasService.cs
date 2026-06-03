using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RCD.GuardiaRelevo.Application.DTOs;
using RCD.GuardiaRelevo.Application.Interfaces;
using RCD.GuardiaRelevo.Infrastructure.Data;
using RCD.Shared.Kernel.Exceptions;

namespace RCD.GuardiaRelevo.Infrastructure.Services
{
    public class IncidenciasService : IIncidenciasService
    {
        private readonly GuardiaRelevoDbContext _db;

        public IncidenciasService(GuardiaRelevoDbContext db)
        {
            _db = db;
        }

        // ── GetAsync ─────────────────────────────────────────────────────────────
        /// Consulta la vista VW_ROCLAND_RELEVO_INCIDENCIAS con filtro opcional
        /// por estado de resolución.
        public async Task<List<IncidenciaDto>> GetAsync(bool? resuelta = false)
        {
            var query = _db.IncidenciasViews.AsNoTracking();

            if (resuelta.HasValue)
                query = query.Where(v => v.Resuelta == resuelta.Value);

            var rows = await query
                .OrderByDescending(v => v.FechaDeteccionLocal)
                .ToListAsync();

            return rows.Select(v => new IncidenciaDto
            {
                Id = v.Id,
                FechaDeteccionLocal = v.FechaDeteccionLocal,

                IdChecklistSaliente = v.IdChecklistSaliente,
                TipoRondinSaliente = v.TipoRondinSaliente,
                GuardiaSaliente = v.GuardiaSaliente,
                FechaSaliente = v.FechaSaliente,

                IdChecklistEntrante = v.IdChecklistEntrante,
                TipoRondinEntrante = v.TipoRondinEntrante,
                GuardiaEntrante = v.GuardiaEntrante,
                FechaEntrante = v.FechaEntrante,

                IdPunto = v.IdPunto,
                Categoria = v.Categoria,
                Punto = v.Punto,
                DescripcionPunto = v.DescripcionPunto,

                Resuelta = v.Resuelta,
                FechaResolucionLocal = v.FechaResolucionLocal
            }).ToList();
        }

        // ── ResolverAsync ────────────────────────────────────────────────────────
        /// Delega al SP SP_ROCLAND_RELEVO_RESOLVER_INCIDENCIA, que valida
        /// la existencia y el estado antes de actualizar.
        /// Traduce los RAISERROR del SP a excepciones tipadas de la aplicación.
        public async Task ResolverAsync(int idIncidencia)
        {
            // Verificación previa en C# para dar mensajes claros antes de llegar al SP
            var incidencia = await _db.Incidencias
                .AsNoTracking()
                .Where(i => i.Id == idIncidencia)
                .Select(i => new { i.Id, i.Resuelta })
                .FirstOrDefaultAsync()
                ?? throw new NotFoundException($"Incidencia {idIncidencia} no encontrada.");

            if (incidencia.Resuelta)
                throw new InvalidOperationException($"La incidencia {idIncidencia} ya fue resuelta.");

            // Ejecutar el SP (realiza el UPDATE con doble verificación en BD)
            var pId = new SqlParameter("@IdIncidencia", idIncidencia);

            await _db.Database.ExecuteSqlRawAsync(
                "EXEC SP_ROCLAND_RELEVO_RESOLVER_INCIDENCIA @IdIncidencia",
                pId);
        }
    }
}