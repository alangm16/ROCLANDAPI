using Microsoft.EntityFrameworkCore;
using RCD.Web.GuardiaRelevo.Application.DTOs.Perfil;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Domain.Models.Entities;
using RCD.Web.GuardiaRelevo.Infrastructure.Data;

namespace RCD.Web.GuardiaRelevo.Infrastructure.Services;

public class PerfilService : IPerfilService
{
    private readonly GuardiaRelevoDbContext _context;

    public PerfilService(GuardiaRelevoDbContext context)
    {
        _context = context;
    }

    public async Task<PerfilResponse> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var perfil = await _context.Perfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Perfil con Id {id} no encontrado.");

        return MapToResponse(perfil);
    }

    public async Task<PerfilResponse> GetBySuperAdminUsuarioIdAsync(int superAdminUsuarioId, CancellationToken ct = default)
    {
        var perfil = await _context.Perfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.SuperAdminUsuarioId == superAdminUsuarioId && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Perfil para SuperAdminUsuarioId {superAdminUsuarioId} no encontrado.");

        return MapToResponse(perfil);
    }

    public async Task<IReadOnlyList<PerfilSummaryResponse>> GetActivosAsync(string? turno = null, CancellationToken ct = default)
    {
        var query = _context.Perfiles
            .AsNoTracking()
            .Where(p => p.Activo);

        if (!string.IsNullOrEmpty(turno))
            query = query.Where(p => p.Turno == turno);

        var perfiles = await query
            .OrderBy(p => p.NombreCompleto)
            .ToListAsync(ct);

        return perfiles.Select(MapToSummary).ToList();
    }

    public async Task<PerfilResponse> CrearAsync(CrearPerfilRequest request, CancellationToken ct = default)
    {
        var existe = await _context.Perfiles
            .AnyAsync(p => p.SuperAdminUsuarioId == request.SuperAdminUsuarioId && p.Activo, ct);

        if (existe)
            throw new InvalidOperationException($"Ya existe un perfil activo para el usuario {request.SuperAdminUsuarioId}.");

        var perfil = new Perfil
        {
            SuperAdminUsuarioId = request.SuperAdminUsuarioId,
            NombreCompleto = request.NombreCompleto,
            NumeroEmpleado = request.NumeroEmpleado,
            Turno = request.Turno,
            Activo = true
            // CreadoPor, FechaCreacion los asigna automáticamente el DbContext
        };

        _context.Perfiles.Add(perfil);
        await _context.SaveChangesAsync(ct);
        return MapToResponse(perfil);
    }

    public async Task<PerfilResponse> ActualizarAsync(int id, ActualizarPerfilRequest request, CancellationToken ct = default)
    {
        var perfil = await _context.Perfiles
            .FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Perfil con Id {id} no encontrado.");

        perfil.NombreCompleto = request.NombreCompleto;
        perfil.NumeroEmpleado = request.NumeroEmpleado;
        perfil.Turno = request.Turno;
        // ModificadoPor, FechaModificacion los asigna automáticamente el DbContext

        await _context.SaveChangesAsync(ct);
        return MapToResponse(perfil);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var perfil = await _context.Perfiles
            .FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Perfil con Id {id} no encontrado.");

        // Verificar si tiene participaciones activas en el día
        var tieneActividad = await _context.Participantes
            .AnyAsync(p => p.PerfilId == id && p.Activo && p.Estado != "Completado", ct);

        if (tieneActividad)
            throw new InvalidOperationException("No se puede desactivar el perfil porque tiene turnos pendientes o en curso.");

        perfil.Activo = false;
        // ModificadoPor, FechaModificacion los asigna automáticamente el DbContext

        await _context.SaveChangesAsync(ct);
    }

    private static PerfilResponse MapToResponse(Perfil p)
    {
        return new PerfilResponse
        {
            Id = p.Id,
            SuperAdminUsuarioId = p.SuperAdminUsuarioId,
            NombreCompleto = p.NombreCompleto,
            NumeroEmpleado = p.NumeroEmpleado,
            Turno = p.Turno,
            Activo = p.Activo,
            FechaCreacion = p.FechaCreacion,
            CreadoPor = p.CreadoPor,
            FechaModificacion = p.FechaModificacion,
            ModificadoPor = p.ModificadoPor
        };
    }

    private static PerfilSummaryResponse MapToSummary(Perfil p)
    {
        return new PerfilSummaryResponse
        {
            Id = p.Id,
            NombreCompleto = p.NombreCompleto,
            NumeroEmpleado = p.NumeroEmpleado,
            Turno = p.Turno,
            Activo = p.Activo
        };
    }
}