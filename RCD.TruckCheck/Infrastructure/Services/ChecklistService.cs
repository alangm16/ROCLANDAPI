using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RCD.TruckCheck.Application.DTOs;
using RCD.TruckCheck.Application.DTOs.Common; 
using RCD.TruckCheck.Application.Interfaces;
using RCD.TruckCheck.Domain.Models.Entities;
using RCD.TruckCheck.Infrastructure.Data;
using RCD.Shared.Kernel.Interfaces;

namespace RCD.TruckCheck.Infrastructure.Services
{
    public class ChecklistService : IChecklistService
    {
        private readonly TruckChecklistDbContext _context;
        private readonly ICurrentUserService _currentUser;
        public ChecklistService(TruckChecklistDbContext context, ICurrentUserService currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        public async Task<int> CrearChecklistAsync(CrearChecklistRequestDto request)
        {
            var nuevoChecklist = new Checklist
            {
                TipoRegistro = request.TipoRegistro,
                IdSucursal = request.IdSucursal,
                IdVehiculo = request.IdVehiculo,
                NombreChofer = request.NombreChofer,
                Candados = request.Candados,
                Licencia = request.Licencia,
                SinDaniosNuevos = request.SinDaniosNuevos,
                LlantasBienEstado = request.LlantasBienEstado,
                LucesFuncionando = request.LucesFuncionando,
                SinFugasVisibles = request.SinFugasVisibles,
                Kilometraje = request.Kilometraje,
                NivelCombustible = request.nivelCombustible,
                Observacion = request.Observacion,

                // Mapeamos los daños directamente aquí para guardarlos en cascada
                DaniosReportados = request.DaniosReportados?.Select(d => new Checklist_Danios
                {
                    IdZonaDanio = d.IdZonaDanio,
                    Notas = d.Notas
                }).ToList() ?? new List<Checklist_Danios>()
            };

            if (request.FechaHora.HasValue)
            {
                nuevoChecklist.FechaHora = request.FechaHora.Value;
            }

            _context.Checklists.Add(nuevoChecklist);
            await _context.SaveChangesAsync(); // ¡Esto guarda el checklist y todos sus daños en un solo viaje a la BD!

            return nuevoChecklist.Id;
        }

        public async Task<ResultadoPaginado<ChecklistHistorialResponseDto>> ObtenerHistorialAsync(
    FiltroChecklistRequestDto filtro)
        {
            var whereClauses = new List<string>();
            var parameters = new List<SqlParameter>();

            if (filtro.FechaInicio.HasValue)
            {
                whereClauses.Add("c.FechaHora >= @FechaInicio");
                parameters.Add(new SqlParameter("@FechaInicio", filtro.FechaInicio.Value));
            }

            if (filtro.FechaFin.HasValue)
            {
                whereClauses.Add("c.FechaHora <= @FechaFin");
                parameters.Add(new SqlParameter("@FechaFin", filtro.FechaFin.Value));
            }

            if (!string.IsNullOrEmpty(filtro.TipoRegistro))
            {
                whereClauses.Add("c.TipoRegistro = @TipoRegistro");
                parameters.Add(new SqlParameter("@TipoRegistro", filtro.TipoRegistro));
            }

            if (filtro.IdSucursal.HasValue)
            {
                whereClauses.Add("c.IdSucursal = @IdSucursal");
                parameters.Add(new SqlParameter("@IdSucursal", filtro.IdSucursal.Value));
            }

            if (!string.IsNullOrEmpty(filtro.PlacasVehiculo))
            {
                whereClauses.Add("v.Placas LIKE '%' + @Placas + '%'");
                parameters.Add(new SqlParameter("@Placas", filtro.PlacasVehiculo));
            }

            if (!string.IsNullOrEmpty(filtro.NombreChofer))
            {
                whereClauses.Add("c.NombreChofer LIKE '%' + @NombreChofer + '%'");
                parameters.Add(new SqlParameter("@NombreChofer", filtro.NombreChofer));
            }

            if (filtro.IdGuardia.HasValue)
            {
                whereClauses.Add("c.IdGuardia = @IdGuardia");
                parameters.Add(new SqlParameter("@IdGuardia", filtro.IdGuardia.Value));
            }

            if (filtro.IdVehiculo.HasValue)
            {
                whereClauses.Add("c.IdVehiculo = @IdVehiculo");
                parameters.Add(new SqlParameter("@IdVehiculo", filtro.IdVehiculo.Value));
            }

            if (filtro.IdChofer.HasValue)
            {
                whereClauses.Add("c.IdChofer = @IdChofer");
                parameters.Add(new SqlParameter("@IdChofer", filtro.IdChofer.Value));
            }

            string whereSql = whereClauses.Any()
                ? "WHERE " + string.Join(" AND ", whereClauses)
                : "";

            string sql = $@"
SELECT 
    c.Id,
    c.FechaHora AS FechaHoraLocal,
    c.TipoRegistro,
    s.Nombre AS Sucursal,
    v.Placas,
    c.NombreChofer,
    u.NombreCompleto AS Guardia
FROM TBL_ROCLAND_TRUCK_CHECKLIST c
INNER JOIN TBL_ROCLAND_TRUCK_SUCURSALES s ON c.IdSucursal = s.Id
INNER JOIN TBL_ROCLAND_TRUCK_VEHICULOS v ON c.IdVehiculo = v.Id
INNER JOIN TBL_ROCLAND_SUPERADMIN_USUARIOS u ON c.IdGuardia = u.Id
{whereSql}
ORDER BY c.FechaHora DESC
OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;

SELECT COUNT(*)
FROM TBL_ROCLAND_TRUCK_CHECKLIST c
INNER JOIN TBL_ROCLAND_TRUCK_VEHICULOS v ON c.IdVehiculo = v.Id
{whereSql};
";

            using var command = _context.Database.GetDbConnection().CreateCommand();
            command.CommandText = sql;

            parameters.Add(new SqlParameter("@Offset", (filtro.Pagina - 1) * filtro.RegistrosPorPagina));
            parameters.Add(new SqlParameter("@PageSize", filtro.RegistrosPorPagina));

            command.Parameters.AddRange(parameters.ToArray());

            await _context.Database.OpenConnectionAsync();

            using var reader = await command.ExecuteReaderAsync();

            var items = new List<ChecklistHistorialResponseDto>();
            while (await reader.ReadAsync())
            {
                items.Add(new ChecklistHistorialResponseDto
                {
                    Id = reader.GetInt32(0),
                    FechaHoraLocal = reader.GetDateTime(1),
                    TipoRegistro = reader.GetString(2),
                    Sucursal = reader.GetString(3),
                    Placas = reader.GetString(4),
                    NombreChofer = reader.GetString(5),
                    Guardia = reader.GetString(6)
                });
            }

            await reader.NextResultAsync();
            int totalRegistros = await reader.ReadAsync() ? reader.GetInt32(0) : 0;

            await _context.Database.CloseConnectionAsync();

            return new ResultadoPaginado<ChecklistHistorialResponseDto>
            {
                Items = items,
                TotalRegistros = totalRegistros,
                PaginaActual = filtro.Pagina,
                RegistrosPorPagina = filtro.RegistrosPorPagina
            };
        }

        public async Task<ChecklistDetalleResponseDto?> ObtenerChecklistPorIdAsync(int id)
        {
            string sql = @"
SELECT 
    c.Id,
    c.FechaHora AS FechaHoraLocal,
    c.TipoRegistro,
    s.Nombre AS Sucursal,
    v.Placas,
    c.NombreChofer,
    u.NombreCompleto AS Guardia,
    c.Candados,
    c.Licencia,
    c.SinDaniosNuevos,
    c.LlantasBienEstado,
    c.LucesFuncionando,
    c.SinFugasVisibles,
    c.Kilometraje,
    c.nivelCombustible,
    c.Observacion,
    c.FechaCreacion
FROM TBL_ROCLAND_TRUCK_CHECKLIST c
INNER JOIN TBL_ROCLAND_TRUCK_SUCURSALES s ON c.IdSucursal = s.Id
INNER JOIN TBL_ROCLAND_TRUCK_VEHICULOS v ON c.IdVehiculo = v.Id
INNER JOIN TBL_ROCLAND_SUPERADMIN_USUARIOS u ON c.IdGuardia = u.Id
WHERE c.Id = @Id;

SELECT 
    d.Id,
    d.IdChecklist,
    d.IdZonaDanio,
    z.Nombre AS NombreZona,
    d.Notas
FROM TBL_ROCLAND_TRUCK_CHECKLIST_DANIOS d
INNER JOIN TBL_ROCLAND_TRUCK_ZONAS_DANIO z ON d.IdZonaDanio = z.Id
WHERE d.IdChecklist = @Id;
";

            using var command = _context.Database.GetDbConnection().CreateCommand();
            command.CommandText = sql;
            command.Parameters.Add(new SqlParameter("@Id", id));

            await _context.Database.OpenConnectionAsync();
            using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync()) return null;

            var detalle = new ChecklistDetalleResponseDto
            {
                Id = reader.GetInt32(0),
                FechaHoraLocal = reader.GetDateTime(1),
                TipoRegistro = reader.GetString(2),
                Sucursal = reader.GetString(3),
                Placas = reader.GetString(4),
                NombreChofer = reader.GetString(5),
                Guardia = reader.GetString(6),
                Candados = reader.GetBoolean(7),
                Licencia = reader.GetBoolean(8),
                SinDaniosNuevos = reader.GetBoolean(9),
                LlantasBienEstado = reader.GetBoolean(10),
                LucesFuncionando = reader.GetBoolean(11),
                SinFugasVisibles = reader.GetBoolean(12),
                Kilometraje = reader.GetInt32(13),
                nivelCombustible = reader.GetInt32(14),
                Observacion = reader.IsDBNull(15) ? null : reader.GetString(15),
                FechaCreacion = reader.GetDateTime(16),
                DaniosReportados = new List<ChecklistDanioResponseDto>()
            };

            await reader.NextResultAsync();
            while (await reader.ReadAsync())
            {
                detalle.DaniosReportados.Add(new ChecklistDanioResponseDto
                {
                    Id = reader.GetInt32(0),
                    IdChecklist = reader.GetInt32(1),
                    IdZonaDanio = reader.GetInt32(2),
                    NombreZona = reader.GetString(3),
                    Notas = reader.IsDBNull(4) ? null : reader.GetString(4)
                });
            }

            await _context.Database.CloseConnectionAsync();
            return detalle;
        }

        public async Task<CatalogosMobileResponseDto> ObtenerCatalogosParaMovilAsync()
        {
            var sucursales = await _context.Sucursales.AsNoTracking().Where(s => s.Activo)
                .Select(s => new SucursalResponseDto { Id = s.Id, Nombre = s.Nombre, Activo = s.Activo }).ToListAsync();

            var choferes = await _context.Choferes.AsNoTracking().Where(c => c.Activo)
                .Select(c => new ChoferResponseDto { Id = c.Id, Nombre = c.Nombre, Activo = c.Activo }).ToListAsync();

            var zonas = await _context.ZonasDanios.AsNoTracking().Where(z => z.Activo)
                .Select(z => new ZonaResponseDto { Id = z.Id, Nombre = z.Nombre, Activo = z.Activo }).ToListAsync();

            return new CatalogosMobileResponseDto
            {
                Sucursales = sucursales,
                Choferes = choferes,
                ZonasDanio = zonas
            };
        }
    }
}