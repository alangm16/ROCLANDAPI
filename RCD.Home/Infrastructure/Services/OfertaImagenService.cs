using DocumentFormat.OpenXml.Packaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.JSInterop.Infrastructure;
using RCD.Home.Application.DTOs;
using RCD.Home.Application.Interfaces;
using RCD.Home.Domain.Models.Entities;
using RCD.Home.Infrastructure.Data;

namespace RCD.Home.Infrastructure.Services
{
    public class OfertaImagenService : IOfertaImagenService
    {
        private const int LimiteMaximoImagenes = 50;

        private readonly HomeDbContext _context;
        private readonly IImagenStorageService _storageService;

        public OfertaImagenService(HomeDbContext context, IImagenStorageService storageService)
        {
            _context = context;
            _storageService = storageService;
        }

        public async Task<List<OfertaImagenDto>> GetAllAsync()
        {
            var imagenes = await _context.Imagenes
                .Where(x => x.Activo)
                .OrderBy(x => x.Orden)
                .ToListAsync();

            return imagenes.Select(MapToDto).ToList();
        }

        public async Task<List<OfertaImagenDto>> GetActivasAsync()
        {
            var imagenes = await _context.Imagenes
                .Where(x => x.Activo)
                .OrderBy(x => x.Orden)
                .ToListAsync();

            return imagenes.Select(MapToDto).ToList();
        }

        public async Task<OfertaImagenDto> UploadAsync(OfertaImagenUploadDto dto)
        {
            var totalActivas = await _context.Imagenes.CountAsync(x => x.Activo);

            if (totalActivas >= LimiteMaximoImagenes)
                throw new InvalidOperationException(
                    $"Se alcanzó el límite máximo de {LimiteMaximoImagenes} imágenes. Elimina alguna antes de subir otra.");

            // Se guarda el archivo primero; si falla, la base de datos ni se toca.
            var nombreArchivo = await _storageService.GuardarAsync(dto.Archivo);

            var maxOrden = await _context.Imagenes.MaxAsync(x => (int?)x.Orden) ?? 0;

            var entidad = new Imagenes
            {
                NombreArchivo = nombreArchivo,
                NombreOriginal = dto.Archivo.FileName,
                Titulo = dto.Titulo,
                EnlaceDestino = dto.EnlaceDestino,
                Orden = maxOrden + 1,
                MostrarEnCarrusel = dto.MostrarEnCarrusel,
                MostrarEnSeccion = dto.MostrarEnSeccion
            };

            try
            {
                _context.Imagenes.Add(entidad);
                await _context.SaveChangesAsync();
            }
            catch
            {
                // Si falla el insert, no dejamos el archivo huérfano en disco.
                _storageService.EliminarAsync(nombreArchivo);
                throw;
            }

            return MapToDto(entidad);
        }

        public async Task DeleteAsync(int id)
        {
            var entidad = await _context.Imagenes.FindAsync(id);

            if (entidad is null)
                return;

            // Elimina el archivo físico primero.
            _storageService.EliminarAsync(entidad.NombreArchivo);

            // Después elimina el registro.
            _context.Imagenes.Remove(entidad);

            await _context.SaveChangesAsync();
        }

        public async Task ReordenarAsync(OfertaImagenReordenDto dto)
        {
            var ids = dto.Items.Select(i => i.Id).ToList();

            var imagenes = await _context.Imagenes
                .Where(x => ids.Contains(x.Id))
                .ToListAsync();

            foreach (var item in dto.Items)
            {
                var imagen = imagenes.FirstOrDefault(x => x.Id == item.Id);
                if (imagen is not null)
                    imagen.Orden = item.Orden;
            }

            await _context.SaveChangesAsync();
        }

        private OfertaImagenDto MapToDto(Imagenes entidad) => new()
        {
            Id = entidad.Id,
            UrlImagen = _storageService.ObtenerUrlPublica(entidad.NombreArchivo),
            Titulo = entidad.Titulo,
            EnlaceDestino = entidad.EnlaceDestino,
            Orden = entidad.Orden,
            MostrarEnCarrusel = entidad.MostrarEnCarrusel,
            MostrarEnSeccion = entidad.MostrarEnSeccion,
            Activo = entidad.Activo,
            FechaCreacion = entidad.FechaCreacion
        };

        public async Task<OfertaImagenDto> ActualizarVisibilidadAsync(OfertaImagenVisibilidadDto dto)
        {
            var entidad = await _context.Imagenes.FindAsync(dto.Id);

            if (entidad is null || !entidad.Activo)
                throw new KeyNotFoundException("La imagen no existe.");

            entidad.MostrarEnCarrusel = dto.MostrarEnCarrusel;
            entidad.MostrarEnSeccion = dto.MostrarEnSeccion;

            await _context.SaveChangesAsync();

            return MapToDto(entidad);
        }

        public async Task<OfertaImagenDto> GetByIdAsync(int id)
        {
            var entidad = await _context.Imagenes
                .Where(x => x.Id == id && x.Activo)
                .FirstOrDefaultAsync();

            if (entidad is null)
                throw new KeyNotFoundException("La imagen no existe.");

            return MapToDto(entidad);
        }

        public async Task<OfertaImagenDto> UpdateDatosAsync(OfertaImagenUpdateDto dto)
        {
            var entidad = await _context.Imagenes.FindAsync(dto.Id);

            if (entidad is null || !entidad.Activo)
                throw new KeyNotFoundException("La imagen no existe.");

            entidad.Titulo = dto.Titulo;
            entidad.EnlaceDestino = dto.EnlaceDestino;

            await _context.SaveChangesAsync();

            return MapToDto(entidad);
        }
    }
}