using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RCD.Web.TruckCheck.Application.DTOs;
using RCD.Web.TruckCheck.Application.Interfaces;
using RCD.Web.TruckCheck.Domain.Models.Entities;
using RCD.Web.TruckCheck.Infrastructure.Data;
using System.CodeDom;

namespace RCD.Web.TruckCheck.Infrastructure.Services
{
    public class ChoferService : IChoferService
    {
        private readonly TruckChecklistDbContext _context;
        private readonly IMemoryCache _cache;

        private const string CacheKeyChoferesActivos = "ChoferesActivosList";

        public ChoferService(TruckChecklistDbContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<int> CrearChoferAsync(CrearChoferRequestDto request)
        {
            var nuevoChofer = new Chofer
            {
                Nombre = request.Nombre,
                Activo = true
            };
            _context.Choferes.Add(nuevoChofer);
            await _context.SaveChangesAsync();
            _cache.Remove(CacheKeyChoferesActivos);
            return nuevoChofer.Id;
        }

        public async Task<bool> ActualizarChoferAsync(ActualizarChoferRequestDto request)
        {
            var chofer = await _context.Choferes.FindAsync(request.Id);
            if (chofer == null)
            {
                return false;
            }
            chofer.Nombre = request.Nombre;
            chofer.Activo = request.Activo;
            await _context.SaveChangesAsync();
            _cache.Remove(CacheKeyChoferesActivos);
            return true;
        }

        public async Task<bool> ActualizarEstadoChoferAsync(ActualizarEstadoChoferRequestDto request)
        {
            var chofer = await _context.Choferes.FindAsync(request.Id);
            if (chofer == null)
            {
                return false;
            }
            chofer.Activo = request.Activo;
            await _context.SaveChangesAsync();
            _cache.Remove(CacheKeyChoferesActivos);
            return true;
        }

        public async Task<ChoferResponseDto?> ObtenerChoferPorIdAsync(int id)
        {
            var chofer = await _context.Choferes.FindAsync(id);
            if (chofer == null)
            {
                return null;
            }
            return new ChoferResponseDto
            {
                Id = chofer.Id,
                Nombre = chofer.Nombre,
                Activo = chofer.Activo
            };
        }

        public async Task<IEnumerable<ChoferResponseDto>> ObtenerTodosActivosAsync()
        {
            if (!_cache.TryGetValue(CacheKeyChoferesActivos, out List<ChoferResponseDto>? choferesActivos))
            {
                choferesActivos = await _context.Choferes
                    .Where(c => c.Activo)
                    .Select(c => new ChoferResponseDto
                    {
                        Id = c.Id,
                        Nombre = c.Nombre,
                        Activo = c.Activo
                    })
                    .ToListAsync();
                var cacheEntryOptions = new MemoryCacheEntryOptions()
                    .SetSlidingExpiration(TimeSpan.FromMinutes(30));
                _cache.Set(CacheKeyChoferesActivos, choferesActivos, cacheEntryOptions);
            }
            return choferesActivos ?? new List<ChoferResponseDto>();
        }
    }
}
