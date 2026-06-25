using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RCD.TruckCheck.Application.DTOs;
using RCD.TruckCheck.Application.Interfaces;
using RCD.TruckCheck.Domain.Models.Entities;
using RCD.TruckCheck.Infrastructure.Data;

namespace RCD.TruckCheck.Infrastructure.Services
{
    public class SucursalService : ISucursalService
    {
        private readonly TruckChecklistDbContext _context;
        private readonly IMemoryCache _cache;

        private const string CacheKeySucursalesActivas = "SucursalesActivasList";

        public SucursalService(TruckChecklistDbContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<int> CrearSucursalAsync(CrearSucursalRequestDto request)
        {
            var nuevaSucursal = new Sucursal
            {
                Nombre = request.Nombre,
                Activo = true
            };

            _context.Sucursales.Add(nuevaSucursal);
            await _context.SaveChangesAsync();

            _cache.Remove(CacheKeySucursalesActivas);

            return nuevaSucursal.Id;
        }

        public async Task<bool> ActualizarSucursalAsync(ActualizarSucursalRequestDto request)
        {
            var sucursal = await _context.Sucursales.FindAsync(request.Id);
            if (sucursal == null)
            {
                return false;
            }
            sucursal.Nombre = request.Nombre;
            sucursal.Activo = request.Activo;
            await _context.SaveChangesAsync();
            _cache.Remove(CacheKeySucursalesActivas);
            return true;
        }

        public async Task<bool> ActualizarEstadoSucursalAsync(ActualizarEstadoSucursalRequestDto request)
        {
            var sucursal = await _context.Sucursales.FindAsync(request.Id);
            if (sucursal == null)
            {
                return false;
            }
            sucursal.Activo = request.Activo;
            await _context.SaveChangesAsync();
            _cache.Remove(CacheKeySucursalesActivas);
            return true;
        }

        public async Task<SucursalResponseDto?> ObtenerSucursalPorIdAsync(int id)
        {
            var sucursal = await _context.Sucursales.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
            if (sucursal == null)
            {
                return null;
            }
            return new SucursalResponseDto
            {
                Id = sucursal.Id,
                Nombre = sucursal.Nombre,
                DistanciaCEDIS = sucursal.DistanciaCEDIS,
                Activo = sucursal.Activo
            };
        }

        public async Task<IEnumerable<SucursalResponseDto>> ObtenerTodasActivasAsync()
        {
            if (!_cache.TryGetValue(CacheKeySucursalesActivas, out List<SucursalResponseDto>? sucursales))
            {
                sucursales = await _context.Sucursales
                    .AsNoTracking()
                    .Where(s => s.Activo)
                    .Select(s => new SucursalResponseDto
                    {
                        Id = s.Id,
                        Nombre = s.Nombre,
                        DistanciaCEDIS = s.DistanciaCEDIS,
                        Activo = s.Activo
                    })
                    .ToListAsync();
                // 3. Configuramos las reglas de vida del caché
                var cacheOptions = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromHours(12)); // Vive por 12 horas, por ejemplo
                _cache.Set(CacheKeySucursalesActivas, sucursales, cacheOptions);
            }
            return sucursales ?? new List<SucursalResponseDto>();
        }
    }
}
