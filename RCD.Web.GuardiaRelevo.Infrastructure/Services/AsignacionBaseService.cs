using Microsoft.EntityFrameworkCore;
using RCD.Web.GuardiaRelevo.Application.DTOs.AsignacionBase;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Domain.Models.Entities;
using RCD.Web.GuardiaRelevo.Infrastructure.Data;

namespace RCD.Web.GuardiaRelevo.Infrastructure.Services;

public class AsignacionBaseService : IAsignacionBaseService
{
    private readonly GuardiaRelevoDbContext _context;

    public AsignacionBaseService(GuardiaRelevoDbContext context)
    {
        _context = context;
    }

    public async Task<AsignacionBaseResponse> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var asignacion = await _context.AsignacionesBase
            .AsNoTracking()
            .Include(a => a.ConfigTurno)
            .Include(a => a.Perfil)
            .FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new KeyNotFoundException($"Asignación con Id {id} no encontrada.");

        return MapToResponse(asignacion);
    }

    public async Task<IReadOnlyList<AsignacionBaseSummaryResponse>> GetVigentesAsync(CancellationToken ct = default)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var asignaciones = await _context.AsignacionesBase
            .AsNoTracking()
            .Include(a => a.ConfigTurno)
            .Include(a => a.Perfil)
            .Where(a => a.Activo && a.FechaVigenciaDesde <= hoy && (a.FechaVigenciaHasta == null || a.FechaVigenciaHasta >= hoy))
            .OrderBy(a => a.ConfigTurno.Nombre)
            .ThenBy(a => a.Rol)
            .ToListAsync(ct);

        return asignaciones.Select(MapToSummary).ToList();
    }

    public async Task<IReadOnlyList<AsignacionBaseResponse>> GetPorTurnoAsync(int configTurnoId, CancellationToken ct = default)
    {
        var asignaciones = await _context.AsignacionesBase
            .AsNoTracking()
            .Include(a => a.ConfigTurno)
            .Include(a => a.Perfil)
            .Where(a => a.ConfigTurnoId == configTurnoId)
            .OrderByDescending(a => a.FechaVigenciaDesde)
            .ToListAsync(ct);

        return asignaciones.Select(MapToResponse).ToList();
    }

    public async Task<AsignacionBaseResponse> CrearAsync(CrearAsignacionBaseRequest request, int? creadoPor = null, CancellationToken ct = default)
    {
        // Validar solapamiento de fechas
        var solapamiento = await _context.AsignacionesBase
            .AnyAsync(a => a.ConfigTurnoId == request.ConfigTurnoId
                && a.Rol == request.Rol
                && a.Activo
                && (request.FechaVigenciaDesde <= a.FechaVigenciaHasta || a.FechaVigenciaHasta == null)
                && (request.FechaVigenciaHasta == null || request.FechaVigenciaHasta >= a.FechaVigenciaDesde), ct);

        if (solapamiento)
            throw new InvalidOperationException($"Ya existe una asignación activa para ese turno y rol en el período indicado.");

        // Validar existencia de perfil y turno
        var perfil = await _context.Perfiles.FirstOrDefaultAsync(p => p.Id == request.PerfilId && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Perfil {request.PerfilId} no encontrado o inactivo.");
        var turno = await _context.ConfigTurnos.FirstOrDefaultAsync(t => t.Id == request.ConfigTurnoId && t.Activo, ct)
            ?? throw new KeyNotFoundException($"Turno {request.ConfigTurnoId} no encontrado o inactivo.");

        var asignacion = new AsignacionBase
        {
            ConfigTurnoId = request.ConfigTurnoId,
            Rol = request.Rol,
            PerfilId = request.PerfilId,
            FechaVigenciaDesde = request.FechaVigenciaDesde,
            FechaVigenciaHasta = request.FechaVigenciaHasta,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            CreadoPor = creadoPor // Se puede setear desde el servicio de usuario si quieres auditoría
        };

        _context.AsignacionesBase.Add(asignacion);
        await _context.SaveChangesAsync(ct);
        return await GetByIdAsync(asignacion.Id, ct);
    }

    public async Task<AsignacionBaseResponse> ActualizarAsync(int id, ActualizarAsignacionBaseRequest request, CancellationToken ct = default)
    {
        var asignacion = await _context.AsignacionesBase
            .FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new KeyNotFoundException($"Asignación con Id {id} no encontrada.");

        // Validar solapamiento excluyendo el propio registro
        var solapamiento = await _context.AsignacionesBase
            .AnyAsync(a => a.Id != id
                && a.ConfigTurnoId == request.ConfigTurnoId
                && a.Rol == request.Rol
                && a.Activo
                && (request.FechaVigenciaDesde <= a.FechaVigenciaHasta || a.FechaVigenciaHasta == null)
                && (request.FechaVigenciaHasta == null || request.FechaVigenciaHasta >= a.FechaVigenciaDesde), ct);

        if (solapamiento)
            throw new InvalidOperationException($"Ya existe otra asignación activa para ese turno y rol en el período indicado.");

        asignacion.ConfigTurnoId = request.ConfigTurnoId;
        asignacion.Rol = request.Rol;
        asignacion.PerfilId = request.PerfilId;
        asignacion.FechaVigenciaDesde = request.FechaVigenciaDesde;
        asignacion.FechaVigenciaHasta = request.FechaVigenciaHasta;
        asignacion.Activo = request.Activo;

        await _context.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var asignacion = await _context.AsignacionesBase
            .FirstOrDefaultAsync(a => a.Id == id && a.Activo, ct)
            ?? throw new KeyNotFoundException($"Asignación activa con Id {id} no encontrada.");

        asignacion.Activo = false;
        await _context.SaveChangesAsync(ct);
    }

    private static AsignacionBaseResponse MapToResponse(AsignacionBase a)
    {
        return new AsignacionBaseResponse
        {
            Id = a.Id,
            ConfigTurnoId = a.ConfigTurnoId,
            Rol = a.Rol,
            PerfilId = a.PerfilId,
            FechaVigenciaDesde = a.FechaVigenciaDesde,
            FechaVigenciaHasta = a.FechaVigenciaHasta,
            Activo = a.Activo,
            FechaCreacion = a.FechaCreacion,
            CreadoPor = a.CreadoPor
        };
    }

    private static AsignacionBaseSummaryResponse MapToSummary(AsignacionBase a)
    {
        return new AsignacionBaseSummaryResponse
        {
            Id = a.Id,
            TurnoNombre = a.ConfigTurno?.Nombre ?? string.Empty,
            Rol = a.Rol,
            GuardiaNombre = a.Perfil?.NombreCompleto ?? string.Empty,
            GuardiaNumeroEmpleado = a.Perfil?.NumeroEmpleado,
            FechaVigenciaDesde = a.FechaVigenciaDesde,
            FechaVigenciaHasta = a.FechaVigenciaHasta,
            Activo = a.Activo
        };
    }
}