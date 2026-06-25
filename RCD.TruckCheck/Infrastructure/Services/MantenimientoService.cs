using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RCD.Shared.Kernel.Interfaces;
using RCD.TruckCheck.Application.DTOs;
using RCD.TruckCheck.Application.DTOs.ViewsDtos;
using RCD.TruckCheck.Application.Interfaces;
using RCD.TruckCheck.Domain.Models.Entities;
using RCD.TruckCheck.Infrastructure.Data;

namespace RCD.TruckCheck.Infrastructure.Services
{
    public class MantenimientoService : IMantenimientoService
    {
        private readonly TruckChecklistDbContext _db;
        private readonly ICurrentUserService _currentUser;

        // Código del proyecto en SuperAdmin — ajusta si el tuyo es diferente
        private const string TruckCheckProyectoCodigo = "truck-check";

        public MantenimientoService(TruckChecklistDbContext db, ICurrentUserService currentUser)
        {
            _db = db;
            _currentUser = currentUser;
        }

        // ─────────────────────────────────────────────────────────────
        // TIPOS DE MANTENIMIENTO
        // ─────────────────────────────────────────────────────────────

        public async Task<IEnumerable<TipoMantenimientoDto>> GetTiposAsync(bool soloActivos = true)
        {
            var query = _db.TiposMantenimiento.AsQueryable();

            if (soloActivos)
                query = query.Where(t => t.Activo);

            return await query
                .OrderBy(t => t.Nombre)
                .Select(t => new TipoMantenimientoDto
                {
                    Id = t.Id,
                    Nombre = t.Nombre,
                    Activo = t.Activo
                })
                .ToListAsync();
        }

        public async Task<TipoMantenimientoDto> GetTipoByIdAsync(int id)
        {
            var tipo = await _db.TiposMantenimiento.FindAsync(id)
                ?? throw new KeyNotFoundException($"Tipo de mantenimiento {id} no encontrado.");

            return MapTipo(tipo);
        }

        public async Task<TipoMantenimientoDto> CrearTipoAsync(CrearTipoMantenimientoDto dto)
        {
            var nombre = dto.Nombre.Trim();

            var duplicado = await _db.TiposMantenimiento
                .AnyAsync(t => t.Nombre == nombre);

            if (duplicado)
                throw new InvalidOperationException(
                    $"Ya existe un tipo de mantenimiento con el nombre '{nombre}'.");

            var tipo = new TiposMantenimiento { Nombre = nombre, Activo = true };

            _db.TiposMantenimiento.Add(tipo);
            await _db.SaveChangesAsync();

            return MapTipo(tipo);
        }

        public async Task<TipoMantenimientoDto> ActualizarTipoAsync(int id, ActualizarTipoMantenimientoDto dto)
        {
            var tipo = await _db.TiposMantenimiento.FindAsync(id)
                ?? throw new KeyNotFoundException($"Tipo de mantenimiento {id} no encontrado.");

            var nombre = dto.Nombre.Trim();

            if (tipo.Nombre != nombre)
            {
                var duplicado = await _db.TiposMantenimiento
                    .AnyAsync(t => t.Nombre == nombre && t.Id != id);

                if (duplicado)
                    throw new InvalidOperationException(
                        $"Ya existe un tipo con el nombre '{nombre}'.");
            }

            if (!dto.Activo && tipo.Activo)
            {
                var tieneProgramasActivos = await _db.ProgramasMantenimiento
                    .AnyAsync(p => p.IdTipoMantenimiento == id && p.Activo);

                if (tieneProgramasActivos)
                    throw new InvalidOperationException(
                        "No se puede desactivar un tipo con programas activos. " +
                        "Desactiva primero los programas asociados.");
            }

            tipo.Nombre = nombre;
            tipo.Activo = dto.Activo;

            await _db.SaveChangesAsync();
            return MapTipo(tipo);
        }

        // ─────────────────────────────────────────────────────────────
        // PROGRAMAS DE MANTENIMIENTO
        // ─────────────────────────────────────────────────────────────

        public async Task<IEnumerable<ProgramaMantenimientoDto>> GetProgramasAsync(bool soloActivos = true)
        {
            var query = _db.ProgramasMantenimiento
                .Include(p => p.Vehiculo)
                .Include(p => p.TipoMantenimiento)
                .AsQueryable();

            if (soloActivos)
                query = query.Where(p => p.Activo);

            return await query
                .OrderBy(p => p.Vehiculo.Placas)
                .ThenBy(p => p.TipoMantenimiento.Nombre)
                .Select(p => MapPrograma(p))
                .ToListAsync();
        }

        public async Task<IEnumerable<ProgramaMantenimientoDto>> GetProgramasByVehiculoAsync(int idVehiculo)
        {
            return await _db.ProgramasMantenimiento
                .Include(p => p.Vehiculo)
                .Include(p => p.TipoMantenimiento)
                .Where(p => p.IdVehiculo == idVehiculo)
                .OrderBy(p => p.TipoMantenimiento.Nombre)
                .Select(p => MapPrograma(p))
                .ToListAsync();
        }

        public async Task<ProgramaMantenimientoDto> GetProgramaByIdAsync(int id)
        {
            var programa = await _db.ProgramasMantenimiento
                .Include(p => p.Vehiculo)
                .Include(p => p.TipoMantenimiento)
                .FirstOrDefaultAsync(p => p.Id == id)
                ?? throw new KeyNotFoundException($"Programa de mantenimiento {id} no encontrado.");

            return MapPrograma(programa);
        }

        public async Task<ProgramaMantenimientoDto> CrearProgramaAsync(CrearProgramaMantenimientoDto dto)
        {
            if (dto.IntervaloKm is null && dto.IntervaloDias is null)
                throw new InvalidOperationException(
                    "Debe especificar al menos un intervalo (km o días).");

            var vehiculo = await _db.Vehiculos.FindAsync(dto.IdVehiculo)
                ?? throw new KeyNotFoundException($"Vehículo {dto.IdVehiculo} no encontrado.");

            if (!vehiculo.Activo)
                throw new InvalidOperationException(
                    $"El vehículo {vehiculo.Placas} está inactivo.");

            var tipo = await _db.TiposMantenimiento.FindAsync(dto.IdTipoMantenimiento)
                ?? throw new KeyNotFoundException(
                    $"Tipo de mantenimiento {dto.IdTipoMantenimiento} no encontrado.");

            if (!tipo.Activo)
                throw new InvalidOperationException(
                    $"El tipo '{tipo.Nombre}' está inactivo.");

            var duplicado = await _db.ProgramasMantenimiento
                .AnyAsync(p => p.IdVehiculo == dto.IdVehiculo
                            && p.IdTipoMantenimiento == dto.IdTipoMantenimiento);

            if (duplicado)
                throw new InvalidOperationException(
                    $"Ya existe un programa de '{tipo.Nombre}' para la unidad {vehiculo.Placas}.");

            var programa = new ProgramasMantenimiento
            {
                IdVehiculo = dto.IdVehiculo,
                IdTipoMantenimiento = dto.IdTipoMantenimiento,
                IntervaloKm = dto.IntervaloKm,
                IntervaloDias = dto.IntervaloDias,
                Activo = true
            };

            _db.ProgramasMantenimiento.Add(programa);
            await _db.SaveChangesAsync();

            await _db.Entry(programa).Reference(p => p.Vehiculo).LoadAsync();
            await _db.Entry(programa).Reference(p => p.TipoMantenimiento).LoadAsync();

            return MapPrograma(programa);
        }

        public async Task<ProgramaMantenimientoDto> ActualizarProgramaAsync(int id, ActualizarProgramaMantenimientoDto dto)
        {
            if (dto.Activo && dto.IntervaloKm is null && dto.IntervaloDias is null)
                throw new InvalidOperationException(
                    "Un programa activo debe tener al menos un intervalo (km o días).");

            var programa = await _db.ProgramasMantenimiento
                .Include(p => p.Vehiculo)
                .Include(p => p.TipoMantenimiento)
                .FirstOrDefaultAsync(p => p.Id == id)
                ?? throw new KeyNotFoundException($"Programa {id} no encontrado.");

            programa.IntervaloKm = dto.IntervaloKm;
            programa.IntervaloDias = dto.IntervaloDias;
            programa.Activo = dto.Activo;

            await _db.SaveChangesAsync();
            return MapPrograma(programa);
        }

        // ─────────────────────────────────────────────────────────────
        // HISTORIAL DE MANTENIMIENTOS
        // ─────────────────────────────────────────────────────────────

        public async Task<IEnumerable<MantenimientoDto>> GetHistorialAsync(FiltroHistorialMantenimientoDto filtros)
        {
            // Sin Include(Supervisor) — los usuarios viven en SuperAdmin
            var query = _db.Mantenimientos
                .Include(m => m.Vehiculo)
                .Include(m => m.TipoMantenimiento)
                .AsQueryable();

            if (filtros.IdVehiculo.HasValue)
                query = query.Where(m => m.IdVehiculo == filtros.IdVehiculo.Value);

            if (filtros.IdTipoMantenimiento.HasValue)
                query = query.Where(m => m.IdTipoMantenimiento == filtros.IdTipoMantenimiento.Value);

            if (filtros.FechaDesde.HasValue)
                query = query.Where(m => m.FechaRealizacion >= filtros.FechaDesde.Value);

            if (filtros.FechaHasta.HasValue)
                query = query.Where(m => m.FechaRealizacion <= filtros.FechaHasta.Value.Date.AddDays(1).AddTicks(-1));

            if (!string.IsNullOrWhiteSpace(filtros.Taller))
                query = query.Where(m => m.Taller != null && m.Taller.Contains(filtros.Taller.Trim()));

            var lista = await query
                .OrderByDescending(m => m.FechaRealizacion)
                .ToListAsync();

            // Una sola query a SuperAdmin para todos los supervisores del resultado
            var idsUnicos = lista.Select(m => m.IdSupervisor).Distinct().ToList();
            var nombres = await GetNombresUsuariosAsync(idsUnicos);

            return lista.Select(m => MapMantenimiento(
                m,
                nombres.TryGetValue(m.IdSupervisor, out var nombre) ? nombre : $"Usuario #{m.IdSupervisor}"
            ));
        }

        public async Task<MantenimientoDto> GetMantenimientoByIdAsync(int id)
        {
            // Sin Include(Supervisor)
            var m = await _db.Mantenimientos
                .Include(m => m.Vehiculo)
                .Include(m => m.TipoMantenimiento)
                .FirstOrDefaultAsync(m => m.Id == id)
                ?? throw new KeyNotFoundException($"Mantenimiento {id} no encontrado.");

            var nombreSupervisor = await GetNombreUsuarioAsync(m.IdSupervisor);
            return MapMantenimiento(m, nombreSupervisor);
        }

        public async Task<MantenimientoDto> RegistrarMantenimientoAsync(CrearMantenimientoDto dto)
        {
            var idSupervisor = _currentUser.GetUserId()
                ?? throw new UnauthorizedAccessException(
                    "No se pudo identificar al supervisor en sesión.");

            // Valida que el supervisor en sesión pertenezca al proyecto en SuperAdmin
            var perteneceAlProyecto = await SupervisorPerteneceAlProyectoAsync(idSupervisor);
            if (!perteneceAlProyecto)
                throw new UnauthorizedAccessException(
                    "El usuario en sesión no tiene acceso asignado al proyecto TruckCheck.");

            var vehiculo = await _db.Vehiculos.FindAsync(dto.IdVehiculo)
                ?? throw new KeyNotFoundException($"Vehículo {dto.IdVehiculo} no encontrado.");

            if (dto.KmAlMomento < vehiculo.UltimoKilometraje)
                throw new InvalidOperationException(
                    $"El kilometraje registrado ({dto.KmAlMomento} km) no puede ser " +
                    $"menor al último registrado ({vehiculo.UltimoKilometraje} km).");

            var tienePrograma = await _db.ProgramasMantenimiento
                .AnyAsync(p => p.IdVehiculo == dto.IdVehiculo
                            && p.IdTipoMantenimiento == dto.IdTipoMantenimiento
                            && p.Activo);

            if (!tienePrograma)
                throw new InvalidOperationException(
                    "No existe un programa activo para este tipo de mantenimiento en la unidad indicada.");

            var mantenimiento = new Mantenimiento
            {
                IdVehiculo = dto.IdVehiculo,
                IdTipoMantenimiento = dto.IdTipoMantenimiento,
                IdSupervisor = idSupervisor,
                FechaRealizacion = dto.FechaRealizacion,
                KmAlMomento = dto.KmAlMomento,
                Costo = dto.Costo,
                Taller = dto.Taller?.Trim(),
                Observaciones = dto.Observaciones?.Trim(),
                FechaCreacion = DateTime.Now
            };

            _db.Mantenimientos.Add(mantenimiento);
            await _db.SaveChangesAsync();

            await _db.Entry(mantenimiento).Reference(m => m.Vehiculo).LoadAsync();
            await _db.Entry(mantenimiento).Reference(m => m.TipoMantenimiento).LoadAsync();

            var nombreSupervisor = await GetNombreUsuarioAsync(idSupervisor);
            return MapMantenimiento(mantenimiento, nombreSupervisor);
        }

        public async Task<MantenimientoDto> ActualizarMantenimientoAsync(int id, ActualizarMantenimientoDto dto)
        {
            // Sin Include(Supervisor)
            var mantenimiento = await _db.Mantenimientos
                .Include(m => m.Vehiculo)
                .Include(m => m.TipoMantenimiento)
                .FirstOrDefaultAsync(m => m.Id == id)
                ?? throw new KeyNotFoundException($"Mantenimiento {id} no encontrado.");

            if (dto.KmAlMomento < mantenimiento.Vehiculo.UltimoKilometraje)
                throw new InvalidOperationException(
                    $"El kilometraje ({dto.KmAlMomento} km) no puede ser menor " +
                    $"al último registrado ({mantenimiento.Vehiculo.UltimoKilometraje} km).");

            mantenimiento.FechaRealizacion = dto.FechaRealizacion;
            mantenimiento.KmAlMomento = dto.KmAlMomento;
            mantenimiento.Costo = dto.Costo;
            mantenimiento.Taller = dto.Taller?.Trim();
            mantenimiento.Observaciones = dto.Observaciones?.Trim();

            await _db.SaveChangesAsync();

            var nombreSupervisor = await GetNombreUsuarioAsync(mantenimiento.IdSupervisor);
            return MapMantenimiento(mantenimiento, nombreSupervisor);
        }

        // ─────────────────────────────────────────────────────────────
        // SUPERVISORES DEL PROYECTO  (para dropdowns / validaciones)
        // ─────────────────────────────────────────────────────────────

        /// Retorna todos los usuarios de SuperAdmin que tienen acceso activo
        /// al proyecto TruckCheck, independientemente de su rol.
        public async Task<IEnumerable<SupervisorDto>> GetSupervisoresAsync()
        {
            const string sql = """
                SELECT u.Id, u.NombreCompleto
                FROM TBL_ROCLAND_SUPERADMIN_USUARIOS            u
                JOIN TBL_ROCLAND_SUPERADMIN_PROYECTO_USUARIO_ROL pur ON pur.UsuarioId  = u.Id
                JOIN TBL_ROCLAND_SUPERADMIN_PROYECTOS            p   ON p.Id           = pur.ProyectoId
                WHERE p.Codigo  = @codigo
                  AND pur.Activo = 1
                  AND u.Activo   = 1
                ORDER BY u.NombreCompleto
                """;

            var parametro = new SqlParameter("@codigo", TruckCheckProyectoCodigo);

            return await _db.Database
                .SqlQueryRaw<SupervisorRow>(sql, parametro)
                .Select(r => new SupervisorDto { Id = r.Id, NombreCompleto = r.NombreCompleto })
                .ToListAsync();
        }

        // ─────────────────────────────────────────────────────────────
        // ANALYTICS — vistas SQL (solo lectura)
        // ─────────────────────────────────────────────────────────────

        public async Task<IEnumerable<TruckViajeDto>> GetViajesAsync(
            int? idVehiculo = null,
            DateTime? fechaDesde = null,
            DateTime? fechaHasta = null)
        {
            var query = _db.TruckViajes.AsQueryable();

            if (idVehiculo.HasValue)
                query = query.Where(v => v.IdVehiculo == idVehiculo.Value);

            if (fechaDesde.HasValue)
                query = query.Where(v => v.FechaSalida >= fechaDesde.Value);

            if (fechaHasta.HasValue)
                query = query.Where(v => v.FechaSalida <= fechaHasta.Value.Date.AddDays(1).AddTicks(-1));

            return await query
                .OrderByDescending(v => v.FechaSalida)
                .ToListAsync();
        }

        public async Task<IEnumerable<TruckRendimientoDto>> GetRendimientoAsync(int? idVehiculo = null)
        {
            var query = _db.TruckRendimiento.AsQueryable();

            if (idVehiculo.HasValue)
                query = query.Where(r => r.IdVehiculo == idVehiculo.Value);

            return await query.ToListAsync();
        }

        public async Task<IEnumerable<TruckAlertaMantenimientoDto>> GetAlertasMantenimientoAsync(
            int? idVehiculo = null,
            string? estado = null)
        {
            var query = _db.TruckAlertasMantenimiento.AsQueryable();

            if (idVehiculo.HasValue)
                query = query.Where(a => a.IdVehiculo == idVehiculo.Value);

            if (!string.IsNullOrWhiteSpace(estado))
                query = query.Where(a => a.Estado == estado.ToUpper().Trim());

            return await query
                .OrderByDescending(a => a.PrioridadAlerta)
                .ToListAsync();
        }

        public async Task<IEnumerable<TruckAlertaKmAnomaloDto>> GetAlertasKmAnomaloAsync(int? idVehiculo = null)
        {
            var query = _db.TruckAlertasKmAnomalo.AsQueryable();

            if (idVehiculo.HasValue)
                query = query.Where(a => a.IdVehiculo == idVehiculo.Value);

            return await query
                .OrderByDescending(a => a.Zscore)
                .ToListAsync();
        }

        // ─────────────────────────────────────────────────────────────
        // HELPERS PRIVADOS — raw SQL cross-contexto hacia SuperAdmin
        // ─────────────────────────────────────────────────────────────

        /// Obtiene el NombreCompleto de un único usuario de SuperAdmin.
        private async Task<string> GetNombreUsuarioAsync(int userId)
        {
            const string sql = """
                SELECT NombreCompleto AS Value
                FROM TBL_ROCLAND_SUPERADMIN_USUARIOS
                WHERE Id = @id
                """;

            var resultado = await _db.Database
                .SqlQueryRaw<string>(sql, new SqlParameter("@id", userId))
                .FirstOrDefaultAsync();

            return resultado ?? $"Usuario #{userId}";
        }

        /// Obtiene un diccionario Id → NombreCompleto para varios usuarios en una sola query.
        /// Evita el problema N+1 en GetHistorialAsync.
        private async Task<Dictionary<int, string>> GetNombresUsuariosAsync(IReadOnlyList<int> ids)
        {
            if (ids.Count == 0)
                return new Dictionary<int, string>();

            // Parámetros nominados para evitar SQL injection
            var paramNames = ids.Select((_, i) => $"@p{i}").ToArray();
            var parameters = ids
                .Select((id, i) => new SqlParameter($"@p{i}", id))
                .ToArray<object>();

            var sql = $"""
                SELECT Id, NombreCompleto
                FROM TBL_ROCLAND_SUPERADMIN_USUARIOS
                WHERE Id IN ({string.Join(", ", paramNames)})
                """;

            return await _db.Database
                .SqlQueryRaw<SupervisorRow>(sql, parameters)
                .ToDictionaryAsync(r => r.Id, r => r.NombreCompleto);
        }

        /// Verifica que un userId tenga acceso activo al proyecto TruckCheck en SuperAdmin.
        private async Task<bool> SupervisorPerteneceAlProyectoAsync(int userId)
        {
            const string sql = """
        SELECT COUNT(1) AS Value
        FROM TBL_ROCLAND_SUPERADMIN_PROYECTO_USUARIO_ROL pur
        JOIN TBL_ROCLAND_SUPERADMIN_PROYECTOS            p  ON p.Id = pur.ProyectoId
        WHERE pur.UsuarioId = @userId
          AND p.Codigo      = @codigo
          AND pur.Activo    = 1
        """;

            var count = await _db.Database
                .SqlQueryRaw<int>(sql,
                    new SqlParameter("@userId", userId),
                    new SqlParameter("@codigo", TruckCheckProyectoCodigo))
                .SingleAsync();

            return count > 0;
        }

        // ─────────────────────────────────────────────────────────────
        // TIPOS PRIVADOS para proyección de raw SQL
        // ─────────────────────────────────────────────────────────────

        private sealed record SupervisorRow(int Id, string NombreCompleto);

        // ─────────────────────────────────────────────────────────────
        // MAPPERS PRIVADOS
        // ─────────────────────────────────────────────────────────────

        private static TipoMantenimientoDto MapTipo(TiposMantenimiento t) => new()
        {
            Id = t.Id,
            Nombre = t.Nombre,
            Activo = t.Activo
        };

        private static ProgramaMantenimientoDto MapPrograma(ProgramasMantenimiento p) => new()
        {
            Id = p.Id,
            IdVehiculo = p.IdVehiculo,
            Placas = p.Vehiculo?.Placas ?? string.Empty,
            IdTipoMantenimiento = p.IdTipoMantenimiento,
            TipoMantenimiento = p.TipoMantenimiento?.Nombre ?? string.Empty,
            IntervaloKm = p.IntervaloKm,
            IntervaloDias = p.IntervaloDias,
            Activo = p.Activo
        };

        // Ahora recibe el nombre ya resuelto — sin dependencia de nav property Supervisor
        private static MantenimientoDto MapMantenimiento(Mantenimiento m, string nombreSupervisor) => new()
        {
            Id = m.Id,
            IdVehiculo = m.IdVehiculo,
            Placas = m.Vehiculo?.Placas ?? string.Empty,
            IdTipoMantenimiento = m.IdTipoMantenimiento,
            TipoMantenimiento = m.TipoMantenimiento?.Nombre ?? string.Empty,
            FechaRealizacion = m.FechaRealizacion,
            KmAlMomento = m.KmAlMomento,
            Costo = m.Costo,
            Taller = m.Taller,
            Observaciones = m.Observaciones,
            IdSupervisor = m.IdSupervisor,
            NombreSupervisor = nombreSupervisor,
            FechaCreacion = m.FechaCreacion
        };
    }
}