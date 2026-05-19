using Microsoft.EntityFrameworkCore;
using RCD.Web.GuardiaRelevo.Application.DTOs.ChecklistPunto;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Domain.Models.Entities;
using RCD.Web.GuardiaRelevo.Infrastructure.Data;

namespace RCD.Web.GuardiaRelevo.Infrastructure.Services;

public class ChecklistPuntoService : IChecklistPuntoService
{
    private readonly GuardiaRelevoDbContext _context;

    public ChecklistPuntoService(GuardiaRelevoDbContext context)
    {
        _context = context;
    }

    public async Task<ChecklistPuntoResponse> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var punto = await _context.ChecklistPuntos
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.Activo, ct)
            ?? throw new KeyNotFoundException($"ChecklistPunto con Id {id} no encontrado.");

        return MapToResponse(punto);
    }

    public async Task<IReadOnlyList<ChecklistPuntoResponse>> GetActivosAsync(CancellationToken ct = default)
    {
        var puntos = await _context.ChecklistPuntos
            .AsNoTracking()
            .Where(x => x.Activo)
            .OrderBy(x => x.Orden)
            .ToListAsync(ct);

        return puntos.Select(MapToResponse).ToList();
    }

    public async Task<IReadOnlyList<ChecklistPuntosPorCategoriaResponse>> GetAgrupadosPorCategoriaAsync(CancellationToken ct = default)
    {
        var puntos = await _context.ChecklistPuntos
            .AsNoTracking()
            .Where(x => x.Activo)
            .OrderBy(x => x.Categoria)
            .ThenBy(x => x.Orden)
            .ToListAsync(ct);

        var grouped = puntos
            .GroupBy(x => x.Categoria)
            .Select(g => new ChecklistPuntosPorCategoriaResponse
            {
                Categoria = g.Key,
                Puntos = g.Select(p => new ChecklistPuntoItemResponse
                {
                    Id = p.Id,
                    Nombre = p.Nombre,
                    Descripcion = p.Descripcion,
                    Orden = p.Orden
                }).ToList()
            }).ToList();

        return grouped;
    }

    public async Task<ChecklistPuntoResponse> CrearAsync(CrearChecklistPuntoRequest request, CancellationToken ct = default)
    {
        var punto = new ChecklistPunto
        {
            Categoria = request.Categoria,
            Nombre = request.Nombre,
            Descripcion = request.Descripcion,
            Orden = request.Orden,
            Activo = true
            // CreadoPor, FechaCreacion los asigna automáticamente el DbContext
        };

        _context.ChecklistPuntos.Add(punto);
        await _context.SaveChangesAsync(ct);

        return MapToResponse(punto);
    }

    public async Task<ChecklistPuntoResponse> ActualizarAsync(int id, ActualizarChecklistPuntoRequest request, CancellationToken ct = default)
    {
        var punto = await _context.ChecklistPuntos
            .FirstOrDefaultAsync(x => x.Id == id && x.Activo, ct)
            ?? throw new KeyNotFoundException($"ChecklistPunto con Id {id} no encontrado.");

        punto.Categoria = request.Categoria;
        punto.Nombre = request.Nombre;
        punto.Descripcion = request.Descripcion;
        punto.Orden = request.Orden;
        punto.Activo = request.Activo;
        // ModificadoPor y FechaModificacion los asigna automáticamente el DbContext

        await _context.SaveChangesAsync(ct);
        return MapToResponse(punto);
    }

    public async Task ReordenarAsync(ReordenarChecklistPuntosRequest request, CancellationToken ct = default)
    {
        var ids = request.Items.Select(x => x.Id).ToList();
        var puntos = await _context.ChecklistPuntos
            .Where(x => ids.Contains(x.Id))
            .ToListAsync(ct);

        foreach (var item in request.Items)
        {
            var punto = puntos.FirstOrDefault(x => x.Id == item.Id);
            if (punto != null)
            {
                punto.Orden = item.Orden;
                // ModificadoPor y FechaModificacion los asigna automáticamente el DbContext
            }
        }

        await _context.SaveChangesAsync(ct);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var punto = await _context.ChecklistPuntos
            .FirstOrDefaultAsync(x => x.Id == id && x.Activo, ct)
            ?? throw new KeyNotFoundException($"ChecklistPunto con Id {id} no encontrado.");

        punto.Activo = false;
        // ModificadoPor y FechaModificacion los asigna automáticamente el DbContext

        await _context.SaveChangesAsync(ct);
    }

    private static ChecklistPuntoResponse MapToResponse(ChecklistPunto punto)
    {
        return new ChecklistPuntoResponse
        {
            Id = punto.Id,
            Categoria = punto.Categoria,
            Nombre = punto.Nombre,
            Descripcion = punto.Descripcion,
            Orden = punto.Orden,
            Activo = punto.Activo,
            FechaCreacion = punto.FechaCreacion,
            CreadoPor = punto.CreadoPor,
            FechaModificacion = punto.FechaModificacion,
            ModificadoPor = punto.ModificadoPor
        };
    }
}