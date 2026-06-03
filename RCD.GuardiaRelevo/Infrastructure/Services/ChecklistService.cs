using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RCD.GuardiaRelevo.Application.DTOs;
using RCD.GuardiaRelevo.Application.Interfaces;
using RCD.GuardiaRelevo.Infrastructure.Data;
using RCD.Shared.Kernel.Interfaces;
using RCD.Shared.Kernel.Exceptions;
using System.Text.Json;

namespace RCD.GuardiaRelevo.Infrastructure.Services
{
    public class ChecklistService : IChecklistService
    {
        private readonly GuardiaRelevoDbContext _db;
        private readonly ICurrentUserService _currentUser;

        private static readonly TimeZoneInfo ZonaServidor = TimeZoneInfo.Local;

        public ChecklistService(GuardiaRelevoDbContext db, ICurrentUserService currentUser)
        {
            _db = db;
            _currentUser = currentUser;
        }

        // ── GuardarAsync ────────────────────────────────────────────────────────
        /// Delega la operación atómica al SP que ya maneja la transacción,
        /// la inserción del checklist, los puntos y la generación de incidencias.
        public async Task<GuardarChecklistResponseDto> GuardarAsync(GuardarChecklistDto dto)
        {
            int? userId = _currentUser.GetUserId();
            if (!userId.HasValue)
                throw new UnauthorizedAccessException("Usuario no autenticado.");
            int idGuardia = userId.Value;

            // Serializar puntos al formato que espera el SP: [{"IdPunto":1,"Estado":1}, ...]
            var puntosJson = JsonSerializer.Serialize(
                dto.Puntos.Select(p => new { p.IdPunto, Estado = p.Estado ? 1 : 0 }));

            // Parámetros del SP
            var pIdGuardia = new SqlParameter("@IdGuardia", idGuardia);
            var pTipoRondin = new SqlParameter("@TipoRondin", dto.TipoRondin);
            var pObservacion = new SqlParameter("@Observacion", (object?)dto.Observacion ?? DBNull.Value);
            var pFirma = new SqlParameter("@Firma", (object?)dto.Firma ?? DBNull.Value);
            var pPuntosJson = new SqlParameter("@PuntosJSON", puntosJson);

            var pIdChecklist = new SqlParameter
            {
                ParameterName = "@IdChecklist",
                SqlDbType = System.Data.SqlDbType.Int,
                Direction = System.Data.ParameterDirection.Output
            };

            await _db.Database.ExecuteSqlRawAsync(
                "EXEC SP_ROCLAND_RELEVO_GUARDAR_CHECKLIST " +
                "@IdGuardia, @TipoRondin, @Observacion, @Firma, @PuntosJSON, @IdChecklist OUTPUT",
                pIdGuardia, pTipoRondin, pObservacion, pFirma, pPuntosJson, pIdChecklist);

            int idChecklist = (int)pIdChecklist.Value;

            // Contar incidencias generadas por el SP (solo aplica en rondines entrantes)
            int incidencias = 0;
            if (dto.TipoRondin is "BME" or "BVE")
            {
                incidencias = await _db.Incidencias
                    .CountAsync(i => i.IdChecklistEntrante == idChecklist);
            }

            return new GuardarChecklistResponseDto
            {
                IdChecklist = idChecklist,
                IncidenciasGeneradas = incidencias
            };
        }

        // ── GetHistorialAsync ────────────────────────────────────────────────────
        /// Consulta la vista VW_ROCLAND_RELEVO_CHECKLIST con filtros opcionales.
        /// Si idGuardia es null devuelve todos los registros (rol supervisor).
        public async Task<List<ChecklistResumenDto>> GetHistorialAsync(
            int? idGuardia = null,
            DateTime? desde = null,
            DateTime? hasta = null)
        {
            var query = _db.ChecklistViews.AsNoTracking();

            if (idGuardia.HasValue)
                query = query.Where(v => v.IdGuardia == idGuardia.Value);

            // Los filtros de fecha llegan en hora local (UTC-6); se convierten a UTC
            // para compararlos contra FechaHora (que la vista expone como FechaHoraLocal).
            if (desde.HasValue)
                query = query.Where(v => v.FechaHoraLocal >= desde.Value);

            if (hasta.HasValue)
            {
                // Incluir todo el día hasta la medianoche
                var hastaFin = hasta.Value.Date.AddDays(1);
                query = query.Where(v => v.FechaHoraLocal < hastaFin);
            }

            var rows = await query
                .OrderByDescending(v => v.FechaHoraLocal)
                .ToListAsync();

            return rows.Select(v => new ChecklistResumenDto
            {
                Id = v.Id,
                FechaHoraLocal = v.FechaHoraLocal,
                TipoRondin = v.TipoRondin,
                DescripcionRondin = v.DescripcionRondin,
                IdGuardia = v.IdGuardia,
                Guardia = v.Guardia,
                TodoOk = v.TodoOK,
                TieneFirma = v.TieneFirma
            }).ToList();
        }

        // ── GetDetalleAsync ──────────────────────────────────────────────────────
        /// Devuelve la cabecera del checklist más el resultado de cada punto.
        /// Lanza NotFoundException si el Id no existe o el registro está inactivo.
        public async Task<ChecklistDetalleDto> GetDetalleAsync(int idChecklist)
        {
            // Cabecera desde la vista (incluye nombre del guardia y descripción del rondín)
            var cabecera = await _db.ChecklistViews
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == idChecklist)
                ?? throw new NotFoundException($"Checklist {idChecklist} no encontrado.");

            // Puntos: join de ChecklistPuntos con el catálogo de Puntos
            var puntos = await (
                from cp in _db.ChecklistPuntos.AsNoTracking()
                join p in _db.Puntos.AsNoTracking() on cp.IdPunto equals p.Id
                where cp.IdChecklist == idChecklist
                orderby p.Orden
                select new ChecklistPuntoDetalleDto
                {
                    IdPunto = p.Id,
                    Categoria = p.Categoria,
                    Nombre = p.Nombre,
                    Descripcion = p.Descripcion,
                    Orden = p.Orden,
                    Estado = cp.Estado
                }
            ).ToListAsync();

            return new ChecklistDetalleDto
            {
                Id = cabecera.Id,
                FechaHoraLocal = cabecera.FechaHoraLocal,
                TipoRondin = cabecera.TipoRondin,
                DescripcionRondin = cabecera.DescripcionRondin,
                IdGuardia = cabecera.IdGuardia,
                Guardia = cabecera.Guardia,
                Observacion = cabecera.Observacion,
                TieneFirma = cabecera.TieneFirma,
                Puntos = puntos
            };
        }
    }
}