using Microsoft.EntityFrameworkCore;
using RCD.TruckCheck.Application.DTOs;
using RCD.TruckCheck.Application.Interfaces;
using RCD.TruckCheck.Domain.Models.Entities;
using RCD.TruckCheck.Infrastructure.Data;

namespace RCD.TruckCheck.Infrastructure.Services
{
    public class ChecklistDaniosService : IChecklistDaniosService
    {
        private readonly TruckChecklistDbContext _context;

        public ChecklistDaniosService(TruckChecklistDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<ChecklistDanioResponseDto>> ObtenerDaniosPorChecklistAsync(int idChecklist)
        {
            return await _context.ChecklistDanios
                .Include(d => d.ZonaDanio)
                .Where(d => d.IdChecklist == idChecklist)
                .Select(d => new ChecklistDanioResponseDto
                {
                    Id = d.Id,
                    IdChecklist = d.IdChecklist,
                    IdZonaDanio = d.IdZonaDanio,
                    NombreZona = d.ZonaDanio.Nombre, // Cruzamos el catálogo dinámicamente
                    Notas = d.Notas
                })
                .ToListAsync();
        }

        public async Task<bool> ActualizarNotaDanioAsync(ActualizarChecklistDanioRequestDto request)
        {
            var danio = await _context.ChecklistDanios.FindAsync(request.Id);

            if (danio == null)
                return false;

            danio.Notas = request.Notas;
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<bool> EliminarDanioAsync(int idDanio)
        {
            var danio = await _context.ChecklistDanios.FindAsync(idDanio);

            if (danio == null)
                return false;

            _context.ChecklistDanios.Remove(danio);
            await _context.SaveChangesAsync();

            return true;
        }
    }
}