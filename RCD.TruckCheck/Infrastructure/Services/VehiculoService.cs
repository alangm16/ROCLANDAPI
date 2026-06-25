using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RCD.TruckCheck.Application.DTOs;
using RCD.TruckCheck.Application.DTOs.ViewsDtos;
using RCD.TruckCheck.Application.Interfaces;
using RCD.TruckCheck.Domain.Models.Entities;
using RCD.TruckCheck.Infrastructure.Data;

namespace RCD.TruckCheck.Infrastructure.Services
{
    public class VehiculoService : IVehiculoService
    {
        private readonly TruckChecklistDbContext _context;
        private readonly IMemoryCache _cache;

        private const string CacheKeyVehiculosActivos = "VehiculosActivosList";

        public VehiculoService(TruckChecklistDbContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<int> CrearVehiculoAsync(CrearVehiculoRequestDto request)
        {
            var nuevoVehiculo = new Vehiculo
            {
                Placas = request.Placas,
                Activo = true
            };

            _context.Vehiculos.Add(nuevoVehiculo);
            await _context.SaveChangesAsync();

            _cache.Remove(CacheKeyVehiculosActivos);

            return nuevoVehiculo.Id;
        }

        public async Task<bool> ActualizarVehiculoAsync(ActualizarVehiculoRequestDto request)
        {
            var vehiculo = await _context.Vehiculos.FindAsync(request.Id);

            if (vehiculo == null)
            {
                return false;
            }

            vehiculo.Placas = request.Placas;
            vehiculo.Activo = request.Activo;

            await _context.SaveChangesAsync();

            _cache.Remove(CacheKeyVehiculosActivos);

            return true;
        }

        public async Task<bool> ActualizarEstadoVehiculoAsync(ActualizarEstadoVehiculoRequestDto request)
        {
            var vehiculo = await _context.Vehiculos.FindAsync(request.Id);
            if (vehiculo == null)
            {
                return false;
            }
            vehiculo.Activo = request.Activo;
            await _context.SaveChangesAsync();

            _cache.Remove(CacheKeyVehiculosActivos);
            return true;
        }

        public async Task<VehiculoResponseDto?> ObtenerVehiculoPorIdAsync(int id)
        {
            var vehiculo = await _context.Vehiculos
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vehiculo == null) return null;

            return new VehiculoResponseDto
            {
                Id = vehiculo.Id,
                Placas = vehiculo.Placas,
                UltimoKilometraje = vehiculo.UltimoKilometraje,
                Marca = vehiculo.Marca,
                Modelo  = vehiculo.Modelo,
                CapacidadTanque = vehiculo.CapacidadTanque,
                Activo = vehiculo.Activo
            };
        }

        public async Task<IEnumerable<VehiculoResponseDto>> ObtenerTodosActivosAsync()
        {
            // 1. Intentamos obtener la lista del caché
            if (!_cache.TryGetValue(CacheKeyVehiculosActivos, out IEnumerable<VehiculoResponseDto>? vehiculos))
            {
                // 2. Si no está en caché (o ya expiró), vamos a la base de datos
                vehiculos = await _context.Vehiculos
                    .AsNoTracking()
                    .Where(v => v.Activo)
                    .Select(v => new VehiculoResponseDto
                    {
                        Id = v.Id,
                        Placas = v.Placas,
                        UltimoKilometraje = v.UltimoKilometraje,
                        Marca = v.Marca,
                        Modelo = v.Modelo,
                        CapacidadTanque= v.CapacidadTanque,
                        Activo = v.Activo
                    })
                    .ToListAsync();

                // 3. Configuramos las reglas de vida del caché
                var cacheOptions = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromHours(12)); // Vive por 12 horas, por ejemplo

                // 4. Guardamos en el caché
                _cache.Set(CacheKeyVehiculosActivos, vehiculos, cacheOptions);
            }

            // Retornamos lo que encontramos (ya sea de RAM o de SQL)
            return vehiculos ?? new List<VehiculoResponseDto>();
        }

        public async Task<IEnumerable<TruckPuedeSalir>> ObtenerTrucksDentroAsync()
        {
            return await _context.TrucksPuedenSalir
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<IEnumerable<TruckPuedeEntrar>> ObtenerTrucksFueraAsync()
        {
            return await _context.TrucksPuedenEntrar
                .AsNoTracking()
                .ToListAsync();
        }
    }
}
