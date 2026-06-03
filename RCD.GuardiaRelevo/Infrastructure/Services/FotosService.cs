using Microsoft.EntityFrameworkCore;
using RCD.GuardiaRelevo.Application.DTOs;
using RCD.GuardiaRelevo.Application.Interfaces;
using RCD.GuardiaRelevo.Domain.Models.Entities;
using RCD.GuardiaRelevo.Infrastructure.Data;
using RCD.Shared.Kernel.Exceptions;

namespace RCD.GuardiaRelevo.Infrastructure.Services
{
    public class FotosService : IFotosService
    {
        private readonly GuardiaRelevoDbContext _db;

        public FotosService(GuardiaRelevoDbContext db)
        {
            _db = db;
        }

        // ── AgregarAsync ─────────────────────────────────────────────────────────
        /// Valida que el checklist exista y agrega la foto comprimida.
        /// Devuelve el Id generado por la BD.
        public async Task<int> AgregarAsync(AgregarFotoDto dto)
        {
            // Verificar que el checklist al que se adjunta la foto existe
            bool checklistExiste = await _db.Checklists
                .AnyAsync(c => c.Id == dto.IdChecklist);

            if (!checklistExiste)
                throw new NotFoundException($"Checklist {dto.IdChecklist} no encontrado.");

            var foto = new Fotos
            {
                IdChecklist = dto.IdChecklist,
                Foto = dto.Foto,
                MimeType = dto.MimeType
            };

            _db.Fotos.Add(foto);
            await _db.SaveChangesAsync();

            return foto.Id;
        }

        // ── GetAsync ─────────────────────────────────────────────────────────────
        /// Recupera los bytes y el MimeType de una foto para servirla en la app.
        /// Lanza NotFoundException si el Id no existe.
        public async Task<(byte[] Foto, string MimeType)> GetAsync(int idFoto)
        {
            var foto = await _db.Fotos
                .AsNoTracking()
                .Where(f => f.Id == idFoto)
                .Select(f => new { f.Foto, f.MimeType })
                .FirstOrDefaultAsync()
                ?? throw new NotFoundException($"Foto {idFoto} no encontrada.");

            return (foto.Foto, foto.MimeType);
        }
    }
}