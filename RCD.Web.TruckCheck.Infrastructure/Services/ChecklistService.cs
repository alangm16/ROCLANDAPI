using Microsoft.EntityFrameworkCore;
using RCD.Web.TruckCheck.Application.DTOs;
using RCD.Web.TruckCheck.Application.DTOs.Common; 
using RCD.Web.TruckCheck.Application.Interfaces;
using RCD.Web.TruckCheck.Domain.Models.Entities;
using RCD.Web.TruckCheck.Infrastructure.Data;

namespace RCD.Web.TruckCheck.Infrastructure.Services
{
    public class ChecklistService : IChecklistService
    {
        private readonly TruckChecklistDbContext _context;

        public ChecklistService(TruckChecklistDbContext context)
        {
            _context = context;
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

        public async Task<ResultadoPaginado<ChecklistHistorialResponseDto>> ObtenerHistorialAsync(FiltroChecklistRequestDto filtro)
        {
            // 1. Iniciamos la consulta incluyendo las tablas relacionadas (Haciendo los JOINs)
            var query = _context.Checklists
                .Include(c => c.Sucursal)
                .Include(c => c.Vehiculo)
                .AsNoTracking()
                .AsQueryable();

            // 2. Aplicamos filtros dinámicos
            if (filtro.FechaInicio.HasValue)
                query = query.Where(c => c.FechaHora >= filtro.FechaInicio.Value);

            if (filtro.FechaFin.HasValue)
                query = query.Where(c => c.FechaHora <= filtro.FechaFin.Value);

            if (!string.IsNullOrEmpty(filtro.TipoRegistro))
                query = query.Where(c => c.TipoRegistro == filtro.TipoRegistro);

            if (filtro.IdSucursal.HasValue)
                query = query.Where(c => c.IdSucursal == filtro.IdSucursal.Value);

            if (!string.IsNullOrEmpty(filtro.PlacasVehiculo))
                query = query.Where(c => c.Vehiculo.Placas.Contains(filtro.PlacasVehiculo));

            if (!string.IsNullOrEmpty(filtro.NombreChofer))
                query = query.Where(c => c.NombreChofer.Contains(filtro.NombreChofer));

            if (filtro.IdGuardia.HasValue)
                query = query.Where(c => c.IdGuardia == filtro.IdGuardia.Value);

            // 3. Ordenamos siempre del más reciente al más antiguo
            query = query.OrderByDescending(c => c.FechaHora);

            // 4. Contamos cuántos registros cumplen los filtros ANTES de paginar
            int totalRegistros = await query.CountAsync();

            // 5. Aplicamos paginación y mapeamos al DTO
            var items = await query
                .Skip((filtro.Pagina - 1) * filtro.RegistrosPorPagina)
                .Take(filtro.RegistrosPorPagina)
                .Select(c => new ChecklistHistorialResponseDto
                {
                    Id = c.Id,
                    // Ajuste de zona horaria (UTC-6) tal como lo tienes en tu vista SQL
                    FechaHoraLocal = c.FechaHora.AddHours(-6),
                    TipoRegistro = c.TipoRegistro,
                    Sucursal = c.Sucursal.Nombre,
                    Placas = c.Vehiculo.Placas,
                    NombreChofer = c.NombreChofer,
                    // NOTA: Como la tabla de Usuarios está en SuperAdmin, aquí solo tenemos el ID.
                    // Si el frontend necesita el nombre, se cruza la información allá, 
                    // o le mandas el string del ID por el momento.
                    Guardia = c.IdGuardia.ToString()
                })
                .ToListAsync();

            // 6. Retornamos el objeto envolvente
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
            var checklist = await _context.Checklists
                .Include(c => c.Sucursal)
                .Include(c => c.Vehiculo)
                .Include(c => c.DaniosReportados) // Traemos la tabla intermedia
                    .ThenInclude(d => d.ZonaDanio) // Traemos los nombres de las zonas
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);

            if (checklist == null) return null;

            return new ChecklistDetalleResponseDto
            {
                Id = checklist.Id,
                FechaHoraLocal = checklist.FechaHora.AddHours(-6),
                TipoRegistro = checklist.TipoRegistro,
                Sucursal = checklist.Sucursal.Nombre,
                Placas = checklist.Vehiculo.Placas,
                NombreChofer = checklist.NombreChofer,
                Guardia = checklist.IdGuardia.ToString(),
                Candados = checklist.Candados,
                Licencia = checklist.Licencia,
                SinDaniosNuevos = checklist.SinDaniosNuevos,
                LlantasBienEstado = checklist.LlantasBienEstado,
                LucesFuncionando = checklist.LucesFuncionando,
                SinFugasVisibles = checklist.SinFugasVisibles,
                Observacion = checklist.Observacion,
                FechaCreacion = checklist.FechaCreacion,

                // Mapeamos la lista de daños
                DaniosReportados = checklist.DaniosReportados.Select(d => new ChecklistDanioResponseDto
                {
                    Id = d.Id,
                    IdChecklist = d.IdChecklist,
                    IdZonaDanio = d.IdZonaDanio,
                    NombreZona = d.ZonaDanio.Nombre,
                    Notas = d.Notas
                }).ToList()
            };
        }

        public async Task<CatalogosMobileResponseDto> ObtenerCatalogosParaMovilAsync()
        {
            // Hacemos consultas paralelas ligeras (AsNoTracking) para armar el paquete de inicio de la App
            var vehiculos = await _context.Vehiculos.AsNoTracking().Where(v => v.Activo)
                .Select(v => new VehiculoResponseDto { Id = v.Id, Placas = v.Placas, Activo = v.Activo }).ToListAsync();

            var sucursales = await _context.Sucursales.AsNoTracking().Where(s => s.Activo)
                .Select(s => new SucursalResponseDto { Id = s.Id, Nombre = s.Nombre, Activo = s.Activo }).ToListAsync();

            var choferes = await _context.Choferes.AsNoTracking().Where(c => c.Activo)
                .Select(c => new ChoferResponseDto { Id = c.Id, Nombre = c.Nombre, Activo = c.Activo }).ToListAsync();

            var zonas = await _context.ZonasDanios.AsNoTracking().Where(z => z.Activo)
                .Select(z => new ZonaResponseDto { Id = z.Id, Nombre = z.Nombre, Activo = z.Activo }).ToListAsync();

            return new CatalogosMobileResponseDto
            {
                Vehiculos = vehiculos,
                Sucursales = sucursales,
                Choferes = choferes,
                ZonasDanio = zonas
            };
        }
    }
} 