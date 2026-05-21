// Infrastructure/Services/TurnoConfiguracionService.cs
using Microsoft.EntityFrameworkCore;
using RCD.Web.GuardiaRelevo.Application.DTOs;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Domain.Models.Entities;
using RCD.Web.GuardiaRelevo.Infrastructure.Data;

namespace RCD.Web.GuardiaRelevo.Infrastructure.Services;

public class TurnoConfiguracionService : ITurnoConfiguracionService
{
    private readonly GuardiaRelevoDbContext _context;
    private readonly ITorreonDateTimeProvider _dateTimeProvider;

    public TurnoConfiguracionService(GuardiaRelevoDbContext context, ITorreonDateTimeProvider dateTimeProvider)
    {
        _context = context;
        _dateTimeProvider = dateTimeProvider;
    }

    // --- ConfigTurno ---
    public async Task<ConfigTurnoResponse> GetConfigTurnoByIdAsync(int id, CancellationToken ct = default)
    {
        var turno = await _context.ConfigTurnos.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id && t.Activo, ct)
            ?? throw new KeyNotFoundException($"Turno {id} no encontrado.");
        return MapConfigTurnoResponse(turno);
    }

    public async Task<IReadOnlyList<ConfigTurnoSummaryResponse>> GetConfigTurnosActivosAsync(CancellationToken ct = default)
    {
        var turnos = await _context.ConfigTurnos.AsNoTracking().Where(t => t.Activo).OrderBy(t => t.Nombre).ToListAsync(ct);
        return turnos.Select(t => new ConfigTurnoSummaryResponse
        {
            Id = t.Id,
            Nombre = t.Nombre,
            Activo = t.Activo,
            HoraInicioSaliente = t.HoraInicioSaliente,
            HoraFinSaliente = t.HoraFinSaliente,
            HoraInicioEntrante = t.HoraInicioEntrante,
            HoraFinEntrante = t.HoraFinEntrante,
            HoraInicioSalientePrueba = t.HoraInicioSalientePrueba,
            HoraFinSalientePrueba = t.HoraFinSalientePrueba,
            HoraInicioEntrantePrueba = t.HoraInicioEntrantePrueba,
            HoraFinEntrantePrueba = t.HoraFinEntrantePrueba
        }).ToList();
    }

    public async Task<ConfigTurnoResponse> CrearConfigTurnoAsync(CrearConfigTurnoRequest request, CancellationToken ct = default)
    {
        if (await _context.ConfigTurnos.AnyAsync(t => t.Nombre == request.Nombre && t.Activo, ct))
            throw new InvalidOperationException($"Ya existe un turno activo con nombre '{request.Nombre}'.");
        var turno = new ConfigTurno
        {
            Nombre = request.Nombre,
            HoraInicioSaliente = request.HoraInicioSaliente,
            HoraFinSaliente = request.HoraFinSaliente,
            HoraInicioEntrante = request.HoraInicioEntrante,
            HoraFinEntrante = request.HoraFinEntrante,
            Activo = true
        };
        _context.ConfigTurnos.Add(turno);
        await _context.SaveChangesAsync(ct);
        return MapConfigTurnoResponse(turno);
    }

    public async Task<ConfigTurnoResponse> ActualizarConfigTurnoAsync(int id, ActualizarConfigTurnoRequest request, CancellationToken ct = default)
    {
        var turno = await _context.ConfigTurnos.FirstOrDefaultAsync(t => t.Id == id && t.Activo, ct)
            ?? throw new KeyNotFoundException($"Turno {id} no encontrado.");
        if (turno.Nombre != request.Nombre && await _context.ConfigTurnos.AnyAsync(t => t.Nombre == request.Nombre && t.Id != id && t.Activo, ct))
            throw new InvalidOperationException($"Ya existe otro turno activo con nombre '{request.Nombre}'.");
        turno.Nombre = request.Nombre;
        turno.HoraInicioSaliente = request.HoraInicioSaliente;
        turno.HoraFinSaliente = request.HoraFinSaliente;
        turno.HoraInicioEntrante = request.HoraInicioEntrante;
        turno.HoraFinEntrante = request.HoraFinEntrante;
        await _context.SaveChangesAsync(ct);
        return MapConfigTurnoResponse(turno);
    }

    public async Task DesactivarConfigTurnoAsync(int id, CancellationToken ct = default)
    {
        var turno = await _context.ConfigTurnos.FirstOrDefaultAsync(t => t.Id == id && t.Activo, ct)
            ?? throw new KeyNotFoundException($"Turno {id} no encontrado.");
        var hoy = _dateTimeProvider.TodayLocal;
        var tieneRelevosFuturos = await _context.Relevos.AnyAsync(r => r.ConfigTurnoId == id && r.Fecha >= hoy && r.Activo, ct);
        if (tieneRelevosFuturos)
            throw new InvalidOperationException("No se puede desactivar el turno porque tiene relevos futuros.");
        turno.Activo = false;
        await _context.SaveChangesAsync(ct);
    }

    // --- AsignacionBase ---
    public async Task<AsignacionBaseResponse> GetAsignacionBaseByIdAsync(int id, CancellationToken ct = default)
    {
        var asignacion = await _context.AsignacionesBase.AsNoTracking().Include(a => a.ConfigTurno).Include(a => a.Perfil)
            .FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw new KeyNotFoundException($"Asignación {id} no encontrada.");
        return MapAsignacionResponse(asignacion);
    }

    public async Task<IReadOnlyList<AsignacionBaseSummaryResponse>> GetAsignacionesVigentesAsync(CancellationToken ct = default)
    {
        var hoy = _dateTimeProvider.TodayLocal;
        var asignaciones = await _context.AsignacionesBase
            .AsNoTracking().Include(a => a.ConfigTurno).Include(a => a.Perfil)
            .Where(a => a.Activo && a.FechaVigenciaDesde <= hoy && (a.FechaVigenciaHasta == null || a.FechaVigenciaHasta >= hoy))
            .OrderBy(a => a.ConfigTurno.Nombre).ThenBy(a => a.Rol)
            .ToListAsync(ct);
        return asignaciones.Select(a => new AsignacionBaseSummaryResponse
        {
            Id = a.Id,
            TurnoNombre = a.ConfigTurno?.Nombre ?? "",
            Rol = a.Rol,
            GuardiaNombre = a.Perfil?.NombreCompleto ?? "",
            GuardiaNumeroEmpleado = a.Perfil?.NumeroEmpleado,
            FechaVigenciaDesde = a.FechaVigenciaDesde,
            FechaVigenciaHasta = a.FechaVigenciaHasta,
            Activo = a.Activo
        }).ToList();
    }

    public async Task<IReadOnlyList<AsignacionBaseResponse>> GetAsignacionesPorTurnoAsync(int configTurnoId, CancellationToken ct = default)
    {
        var asignaciones = await _context.AsignacionesBase.AsNoTracking().Include(a => a.ConfigTurno).Include(a => a.Perfil)
            .Where(a => a.ConfigTurnoId == configTurnoId).OrderByDescending(a => a.FechaVigenciaDesde).ToListAsync(ct);
        return asignaciones.Select(MapAsignacionResponse).ToList();
    }

    public async Task<AsignacionBaseResponse> CrearAsignacionBaseAsync(CrearAsignacionBaseRequest request, int? creadoPor = null, CancellationToken ct = default)
    {
        await ValidarSinSolapamiento(request.ConfigTurnoId, request.Rol, request.FechaVigenciaDesde, request.FechaVigenciaHasta, null, ct);
        var asignacion = new AsignacionBase
        {
            ConfigTurnoId = request.ConfigTurnoId,
            Rol = request.Rol,
            PerfilId = request.PerfilId,
            FechaVigenciaDesde = request.FechaVigenciaDesde,
            FechaVigenciaHasta = request.FechaVigenciaHasta,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            CreadoPor = creadoPor
        };
        _context.AsignacionesBase.Add(asignacion);
        await _context.SaveChangesAsync(ct);
        return await GetAsignacionBaseByIdAsync(asignacion.Id, ct);
    }

    public async Task<AsignacionBaseResponse> ActualizarAsignacionBaseAsync(int id, ActualizarAsignacionBaseRequest request, CancellationToken ct = default)
    {
        var asignacion = await _context.AsignacionesBase.FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new KeyNotFoundException($"Asignación {id} no encontrada.");
        await ValidarSinSolapamiento(request.ConfigTurnoId, request.Rol, request.FechaVigenciaDesde, request.FechaVigenciaHasta, id, ct);
        asignacion.ConfigTurnoId = request.ConfigTurnoId;
        asignacion.Rol = request.Rol;
        asignacion.PerfilId = request.PerfilId;
        asignacion.FechaVigenciaDesde = request.FechaVigenciaDesde;
        asignacion.FechaVigenciaHasta = request.FechaVigenciaHasta;
        asignacion.Activo = request.Activo;
        await _context.SaveChangesAsync(ct);
        return await GetAsignacionBaseByIdAsync(id, ct);
    }

    public async Task DesactivarAsignacionBaseAsync(int id, CancellationToken ct = default)
    {
        var asignacion = await _context.AsignacionesBase.FirstOrDefaultAsync(a => a.Id == id && a.Activo, ct)
            ?? throw new KeyNotFoundException($"Asignación activa {id} no encontrada.");
        asignacion.Activo = false;
        await _context.SaveChangesAsync(ct);
    }

    // Helpers privados
    private async Task ValidarSinSolapamiento(int turnoId, string rol, DateOnly desde, DateOnly? hasta, int? excluirId, CancellationToken ct)
    {
        var solapamiento = await _context.AsignacionesBase
            .AnyAsync(a => a.Id != excluirId && a.ConfigTurnoId == turnoId && a.Rol == rol && a.Activo
                && (desde <= a.FechaVigenciaHasta || a.FechaVigenciaHasta == null)
                && (hasta == null || hasta >= a.FechaVigenciaDesde), ct);
        if (solapamiento)
            throw new InvalidOperationException("Ya existe una asignación activa para ese turno y rol en el período indicado.");
    }

    private static ConfigTurnoResponse MapConfigTurnoResponse(ConfigTurno t) => new()
    {
        Id = t.Id,
        Nombre = t.Nombre,
        HoraInicioSaliente = t.HoraInicioSaliente,
        HoraFinSaliente = t.HoraFinSaliente,
        HoraInicioEntrante = t.HoraInicioEntrante,
        HoraFinEntrante = t.HoraFinEntrante,
        HoraInicioSalientePrueba = t.HoraInicioSalientePrueba,
        HoraFinSalientePrueba = t.HoraFinSalientePrueba,
        HoraInicioEntrantePrueba = t.HoraInicioEntrantePrueba,
        HoraFinEntrantePrueba = t.HoraFinEntrantePrueba,
        Activo = t.Activo,
        FechaCreacion = t.FechaCreacion,
        CreadoPor = t.CreadoPor,
        FechaModificacion = t.FechaModificacion,
        ModificadoPor = t.ModificadoPor
    };
    private static AsignacionBaseResponse MapAsignacionResponse(AsignacionBase a) => new()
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