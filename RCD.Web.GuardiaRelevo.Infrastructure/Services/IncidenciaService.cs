using Microsoft.EntityFrameworkCore;
using RCD.Web.GuardiaRelevo.Application.DTOs.Common;
using RCD.Web.GuardiaRelevo.Application.DTOs.Incidencia;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Domain.Models.Entities;
using RCD.Web.GuardiaRelevo.Infrastructure.Data;
namespace RCD.Web.GuardiaRelevo.Infrastructure.Services;

public class IncidenciaService : IIncidenciaService
{
    private readonly GuardiaRelevoDbContext _context;

    public IncidenciaService(GuardiaRelevoDbContext context)
    {
        _context = context;
    }

    public async Task<IncidenciaResponse> GetDetalleAsync(int id, CancellationToken ct = default)
    {
        var incidencia = await _context.Incidencias
            .AsNoTracking()
            .Include(i => i.Punto)
            .Include(i => i.Relevo)
            .Include(i => i.ResueltaPor)
            .FirstOrDefaultAsync(i => i.Id == id && i.Activo, ct)
            ?? throw new KeyNotFoundException($"Incidencia con Id {id} no encontrada.");

        return MapToResponse(incidencia);
    }

    public async Task<IReadOnlyList<IncidenciaResponse>> GetPorRelevoAsync(int relevoId, CancellationToken ct = default)
    {
        var incidencias = await _context.Incidencias
            .AsNoTracking()
            .Include(i => i.Punto)
            .Include(i => i.Relevo)
            .Include(i => i.ResueltaPor)
            .Where(i => i.RelevoId == relevoId && i.Activo)
            .ToListAsync(ct);

        return incidencias.Select(MapToResponse).ToList();
    }

    public async Task<PagedResult<IncidenciaListResponse>> GetPagedAsync(FiltrarIncidenciasRequest filtro, CancellationToken ct = default)
    {
        var query = _context.Incidencias
            .AsNoTracking()
            .Include(i => i.Punto)
            .Include(i => i.Relevo)
            .Where(i => i.Activo);

        if (filtro.RelevoId.HasValue)
            query = query.Where(i => i.RelevoId == filtro.RelevoId.Value);
        if (filtro.PuntoId.HasValue)
            query = query.Where(i => i.PuntoId == filtro.PuntoId.Value);
        if (!string.IsNullOrEmpty(filtro.TipoOrigen))
            query = query.Where(i => i.TipoOrigen == filtro.TipoOrigen);
        if (!string.IsNullOrEmpty(filtro.Estado))
            query = query.Where(i => i.Estado == filtro.Estado);
        if (filtro.FechaDesde.HasValue)
            query = query.Where(i => i.Relevo.Fecha >= filtro.FechaDesde.Value);
        if (filtro.FechaHasta.HasValue)
            query = query.Where(i => i.Relevo.Fecha <= filtro.FechaHasta.Value);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(i => i.FechaCreacion)
            .Skip((filtro.Page - 1) * filtro.PageSize)
            .Take(filtro.PageSize)
            .Select(i => new IncidenciaListResponse
            {
                Id = i.Id,
                RelevoId = i.RelevoId,
                FechaRelevo = i.Relevo.Fecha,
                NombrePunto = i.Punto!.Nombre,
                CategoriaPunto = i.Punto.Categoria,
                TipoOrigen = i.TipoOrigen,
                Estado = i.Estado,
                TieneFoto = i.Foto != null,
                FechaCreacion = i.FechaCreacion
            })
            .ToListAsync(ct);

        return new PagedResult<IncidenciaListResponse>
        {
            Items = items,
            TotalCount = total,
            Page = filtro.Page,
            PageSize = filtro.PageSize
        };
    }

    public async Task<IncidenciaResponse> CrearAsync(CrearIncidenciaRequest request, CancellationToken ct = default)
    {
        byte[]? fotoBytes = null;
        if (!string.IsNullOrEmpty(request.FotoBase64))
        {
            fotoBytes = Convert.FromBase64String(request.FotoBase64);
        }

        var incidencia = new Incidencia
        {
            RelevoId = request.RelevoId,
            PuntoId = request.PuntoId,
            TipoOrigen = request.TipoOrigen,
            Descripcion = request.Descripcion,
            Foto = fotoBytes,
            MimeType = request.MimeType,
            Estado = "Abierta",
            Activo = true
            // CreadoPor, FechaCreacion los asigna automáticamente el DbContext
        };

        _context.Incidencias.Add(incidencia);
        await _context.SaveChangesAsync(ct);
        return await GetDetalleAsync(incidencia.Id, ct);
    }

    public async Task<IncidenciaResponse> ActualizarAsync(int id, ActualizarIncidenciaRequest request, CancellationToken ct = default)
    {
        var incidencia = await _context.Incidencias
            .FirstOrDefaultAsync(i => i.Id == id && i.Activo, ct)
            ?? throw new KeyNotFoundException($"Incidencia con Id {id} no encontrada.");

        if (incidencia.Estado == "Resuelta")
            throw new InvalidOperationException("No se puede modificar una incidencia resuelta.");

        var relevo = await _context.Relevos
         .FirstOrDefaultAsync(r => r.Id == incidencia.RelevoId && r.Activo, ct);

        if (relevo?.Estado != "EnCurso")
            throw new InvalidOperationException(
                "Solo se puede modificar una incidencia mientras el relevo está en curso.");

        incidencia.Descripcion = request.Descripcion ?? incidencia.Descripcion;
        if (!string.IsNullOrEmpty(request.FotoBase64))
            incidencia.Foto = Convert.FromBase64String(request.FotoBase64);
        incidencia.MimeType = request.MimeType ?? incidencia.MimeType;
        // ModificadoPor y FechaModificacion los asigna automáticamente el DbContext

        await _context.SaveChangesAsync(ct);
        return await GetDetalleAsync(id, ct);
    }

    public async Task<IncidenciaResponse> ResolverAsync(int id, ResolverIncidenciaRequest request, CancellationToken ct = default)
    {
        var incidencia = await _context.Incidencias
            .FirstOrDefaultAsync(i => i.Id == id && i.Activo, ct)
            ?? throw new KeyNotFoundException($"Incidencia con Id {id} no encontrada.");

        if (incidencia.Estado == "Resuelta")
            throw new InvalidOperationException("La incidencia ya está resuelta.");

        var perfil = await _context.Perfiles
            .FirstOrDefaultAsync(p => p.Id == request.ResueltaPorId && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Perfil {request.ResueltaPorId} no encontrado.");

        incidencia.Estado = "Resuelta";
        incidencia.ResueltaPorId = request.ResueltaPorId;
        incidencia.NotaResolucion = request.NotaResolucion;
        incidencia.FechaResolucion = DateTime.UtcNow;
        // ModificadoPor y FechaModificacion los asigna automáticamente el DbContext

        await _context.SaveChangesAsync(ct);
        return await GetDetalleAsync(id, ct);
    }

    private static IncidenciaResponse MapToResponse(Incidencia i)
    {
        return new IncidenciaResponse
        {
            Id = i.Id,
            RelevoId = i.RelevoId,
            FechaRelevo = i.Relevo?.Fecha ?? DateOnly.MinValue,
            PuntoId = i.PuntoId,
            NombrePunto = i.Punto?.Nombre ?? string.Empty,
            CategoriaPunto = i.Punto?.Categoria ?? string.Empty,
            TipoOrigen = i.TipoOrigen,
            Descripcion = i.Descripcion,
            FotoBase64 = i.Foto != null ? Convert.ToBase64String(i.Foto) : null,
            MimeType = i.MimeType,
            Estado = i.Estado,
            ResueltaPorId = i.ResueltaPorId,
            ResueltaPorNombre = i.ResueltaPor?.NombreCompleto,
            FechaResolucion = i.FechaResolucion,
            NotaResolucion = i.NotaResolucion,
            Activo = i.Activo,
            FechaCreacion = i.FechaCreacion,
            CreadoPor = i.CreadoPor,
            FechaModificacion = i.FechaModificacion,
            ModificadoPor = i.ModificadoPor
        };
    }
}