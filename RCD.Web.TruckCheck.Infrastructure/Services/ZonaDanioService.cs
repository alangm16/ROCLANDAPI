using Azure.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Caching.Memory;
using RCD.Web.TruckCheck.Application.DTOs;
using RCD.Web.TruckCheck.Application.Interfaces;
using RCD.Web.TruckCheck.Domain.Models.Entities;
using RCD.Web.TruckCheck.Infrastructure.Data;

namespace RCD.Web.TruckCheck.Infrastructure.Services
{
    public class ZonaDanioService : IZonaDanioService
    {
        private readonly TruckChecklistDbContext _context;
        private readonly IMemoryCache _cache;

        private const string CacheKeyZonasDanio = "ZonasDanioCache";

        public ZonaDanioService(TruckChecklistDbContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<int> CrearZonaAsync(CrearZonaRequestDto request)
        {
            var nuevaZona = new Zonas_Danio
            {
                Nombre = request.Nombre,
                Activo = true
            };

            _context.ZonasDanios.Add(nuevaZona);
            await _context.SaveChangesAsync();

            _cache.Remove(CacheKeyZonasDanio);
            return nuevaZona.Id;
        }

        public async Task<bool> ActualizarZonaAsync(ActualizarZonaRequestDto request)
        {
            var zonaExistente = await _context.ZonasDanios.FindAsync(request.Id);

            if (zonaExistente == null)
                return false;

            zonaExistente.Nombre = request.Nombre;
            zonaExistente.Activo = request.Activo;

            await _context.SaveChangesAsync();

            _cache.Remove(CacheKeyZonasDanio);

            return true;
        }

        public async Task<bool> ActualizarEstadoZonaAsync(ActualizarEstadoZonaRequestDto request)
        {
            var zonaExistente = await _context.ZonasDanios.FindAsync(request.Id);
            if (zonaExistente == null)
                return false;
            zonaExistente.Activo = request.Activo;
            await _context.SaveChangesAsync();
            _cache.Remove(CacheKeyZonasDanio);
            return true;
        }

        public async Task<ZonaResponseDto?> ObtenerZonaPorIdAsync(int id)
        {
            var zona = await _context.ZonasDanios.FindAsync(id);
            if (zona == null)
                return null;
            return new ZonaResponseDto
            {
                Id = zona.Id,
                Nombre = zona.Nombre,
                Activo = zona.Activo
            };
        }

        public async Task<IEnumerable<ZonaResponseDto>> ObtenerTodasActivasAsync()
        {
            if (!_cache.TryGetValue(CacheKeyZonasDanio, out List<ZonaResponseDto>? zonasCache))
            {
                // Asignamos directamente a la variable del caché
                zonasCache = await _context.ZonasDanios
                    .AsNoTracking()
                    .Where(z => z.Activo)
                    .Select(z => new ZonaResponseDto
                    {
                        Id = z.Id,
                        Nombre = z.Nombre,
                        Activo = z.Activo
                    })
                    .ToListAsync();

                var cacheEntryOptions = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromHours(12));

                // Guardamos los datos correctos
                _cache.Set(CacheKeyZonasDanio, zonasCache, cacheEntryOptions);
            }

            return zonasCache ?? new List<ZonaResponseDto>();
        }

        public async Task<IEnumerable<ZonaResponseDto>> ObtenerTodasAsync()
        {
            var zonas = await _context.ZonasDanios
                .AsNoTracking()
                .Select(z => new ZonaResponseDto
                {
                    Id = z.Id,
                    Nombre = z.Nombre,
                    Activo = z.Activo
                })
                .ToListAsync();
            return zonas;
        }

    }
}
