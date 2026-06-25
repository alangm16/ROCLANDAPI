using Microsoft.EntityFrameworkCore;
using RCD.GuardiaRelevo.Application.DTOs;
using RCD.GuardiaRelevo.Application.Interfaces;
using RCD.GuardiaRelevo.Infrastructure.Data;

namespace RCD.GuardiaRelevo.Infrastructure.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly GuardiaRelevoDbContext _db;
        private static readonly TimeZoneInfo ZonaLocal = TimeZoneInfo.Local;

        public DashboardService(GuardiaRelevoDbContext db)
        {
            _db = db;
        }

        public async Task<DashboardResumenDto> GetResumenAsync()
        {
            var hoyLocal = TimeZoneInfo.ConvertTime(DateTime.UtcNow, ZonaLocal).Date;
            var hoyUtc = TimeZoneInfo.ConvertTimeToUtc(hoyLocal, ZonaLocal);

            var checklistsHoy = await _db.Checklists
                .CountAsync(c => c.FechaHora >= hoyUtc && c.FechaHora < hoyUtc.AddDays(1));

            var incidenciasAbiertas = await _db.Incidencias.CountAsync(i => !i.Resuelta);
            var incidenciasResueltas = await _db.Incidencias.CountAsync(i => i.Resuelta);

            var salientes = await _db.Checklists
                .CountAsync(c => c.TipoRondin == "AMS" || c.TipoRondin == "AVS");
            var entrantes = await _db.Checklists
                .CountAsync(c => c.TipoRondin == "BME" || c.TipoRondin == "BVE");

            double porcentajeResueltas = 0;
            var totalIncidencias = incidenciasAbiertas + incidenciasResueltas;
            if (totalIncidencias > 0)
                porcentajeResueltas = (double)incidenciasResueltas / totalIncidencias * 100;

            return new DashboardResumenDto
            {
                TotalChecklistsHoy = checklistsHoy,
                TotalIncidenciasAbiertas = incidenciasAbiertas,
                TotalIncidenciasResueltas = incidenciasResueltas,
                TotalChecklistsSalientes = salientes,
                TotalChecklistsEntrantes = entrantes,
                PorcentajeIncidenciasResueltas = porcentajeResueltas
            };
        }

        public async Task<List<ChecklistsPorDiaDto>> GetChecklistsPorDiaAsync(int dias = 7)
        {
            var hoyLocal = TimeZoneInfo.ConvertTime(DateTime.UtcNow, ZonaLocal).Date;
            var fechaInicio = hoyLocal.AddDays(-dias + 1);

            var resultados = new List<ChecklistsPorDiaDto>();

            for (var date = fechaInicio; date <= hoyLocal; date = date.AddDays(1))
            {
                var utcStart = TimeZoneInfo.ConvertTimeToUtc(date, ZonaLocal);
                var utcEnd = TimeZoneInfo.ConvertTimeToUtc(date.AddDays(1), ZonaLocal);

                var cantidad = await _db.Checklists
                    .CountAsync(c => c.FechaHora >= utcStart && c.FechaHora < utcEnd);

                resultados.Add(new ChecklistsPorDiaDto { Fecha = date, Cantidad = cantidad });
            }

            return resultados;
        }

        public async Task<Dictionary<string, int>> GetIncidenciasPorEstadoAsync()
        {
            var abiertas = await _db.Incidencias.CountAsync(i => !i.Resuelta);
            var resueltas = await _db.Incidencias.CountAsync(i => i.Resuelta);
            return new Dictionary<string, int>
            {
                { "Abiertas", abiertas },
                { "Resueltas", resueltas }
            };
        }

        public async Task<List<IncidenciasPorDiaDto>> GetIncidenciasPorDiaAsync(int dias = 30)
        {
            var hoyLocal = TimeZoneInfo.ConvertTime(DateTime.UtcNow, ZonaLocal).Date;
            var fechaInicioLocal = hoyLocal.AddDays(-dias + 1);

            // Convertir el rango local a UTC para filtrar en la BD
            var utcStart = TimeZoneInfo.ConvertTimeToUtc(fechaInicioLocal, ZonaLocal);
            var utcEnd = TimeZoneInfo.ConvertTimeToUtc(hoyLocal.AddDays(1), ZonaLocal);

            // Obtener solo las fechas UTC y estado de las incidencias dentro del rango
            var incidencias = await _db.Incidencias
                .Where(i => i.FechaDeteccion >= utcStart && i.FechaDeteccion < utcEnd)
                .Select(i => new { i.FechaDeteccion, i.Resuelta })
                .ToListAsync();

            // Agrupar en memoria usando la fecha local
            var agrupados = incidencias
                .GroupBy(i => TimeZoneInfo.ConvertTime(i.FechaDeteccion, ZonaLocal).Date)
                .Select(g => new { Fecha = g.Key, Creadas = g.Count(), Resueltas = g.Count(x => x.Resuelta) })
                .ToDictionary(x => x.Fecha, x => new { x.Creadas, x.Resueltas });

            // Construir la lista para todos los días del rango
            var resultados = new List<IncidenciasPorDiaDto>();
            for (var date = fechaInicioLocal; date <= hoyLocal; date = date.AddDays(1))
            {
                if (agrupados.TryGetValue(date, out var item))
                {
                    resultados.Add(new IncidenciasPorDiaDto
                    {
                        Fecha = date,
                        Creadas = item.Creadas,
                        Resueltas = item.Resueltas
                    });
                }
                else
                {
                    resultados.Add(new IncidenciasPorDiaDto
                    {
                        Fecha = date,
                        Creadas = 0,
                        Resueltas = 0
                    });
                }
            }

            return resultados;
        }
    }
}