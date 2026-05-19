using Microsoft.EntityFrameworkCore;
using RCD.Web.GuardiaRelevo.Application.DTOs.ConfigTurno;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Domain.Models.Entities;
using RCD.Web.GuardiaRelevo.Infrastructure.Data;

namespace RCD.Web.GuardiaRelevo.Infrastructure.Services;

public class ConfigTurnoService : IConfigTurnoService
{
    private readonly GuardiaRelevoDbContext _context;

    public ConfigTurnoService(GuardiaRelevoDbContext context)
    {
        _context = context;
    }

    public async Task<ConfigTurnoResponse> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var turno = await _context.ConfigTurnos
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.Activo, ct)
            ?? throw new KeyNotFoundException($"ConfigTurno con Id {id} no encontrado.");

        return MapToResponse(turno);
    }

    public async Task<IReadOnlyList<ConfigTurnoSummaryResponse>> GetActivosAsync(CancellationToken ct = default)
    {
        var turnos = await _context.ConfigTurnos
            .AsNoTracking()
            .Where(x => x.Activo)
            .OrderBy(x => x.Nombre)
            .ToListAsync(ct);

        return turnos.Select(MapToSummary).ToList();
    }

    public async Task<ConfigTurnoResponse> CrearAsync(CrearConfigTurnoRequest request, CancellationToken ct = default)
    {
        var existe = await _context.ConfigTurnos.AnyAsync(x => x.Nombre == request.Nombre && x.Activo, ct);
        if (existe)
            throw new InvalidOperationException($"Ya existe un turno activo con el nombre '{request.Nombre}'.");

        var turno = new ConfigTurno
        {
            Nombre = request.Nombre,
            HoraInicioSaliente = request.HoraInicioSaliente,
            HoraFinSaliente = request.HoraFinSaliente,
            HoraInicioEntrante = request.HoraInicioEntrante,
            HoraFinEntrante = request.HoraFinEntrante,
            Activo = true
            // CreadoPor, FechaCreacion los asigna automáticamente el DbContext
        };

        _context.ConfigTurnos.Add(turno);
        await _context.SaveChangesAsync(ct);
        return MapToResponse(turno);
    }

    public async Task<ConfigTurnoResponse> ActualizarAsync(int id, ActualizarConfigTurnoRequest request, CancellationToken ct = default)
    {
        var turno = await _context.ConfigTurnos
            .FirstOrDefaultAsync(x => x.Id == id && x.Activo, ct)
            ?? throw new KeyNotFoundException($"ConfigTurno con Id {id} no encontrado.");

        if (turno.Nombre != request.Nombre)
        {
            var conflicto = await _context.ConfigTurnos.AnyAsync(x => x.Nombre == request.Nombre && x.Id != id && x.Activo, ct);
            if (conflicto)
                throw new InvalidOperationException($"Ya existe un turno activo con el nombre '{request.Nombre}'.");
        }

        turno.Nombre = request.Nombre;
        turno.HoraInicioSaliente = request.HoraInicioSaliente;
        turno.HoraFinSaliente = request.HoraFinSaliente;
        turno.HoraInicioEntrante = request.HoraInicioEntrante;
        turno.HoraFinEntrante = request.HoraFinEntrante;
        // ModificadoPor y FechaModificacion los asigna automáticamente el DbContext

        await _context.SaveChangesAsync(ct);
        return MapToResponse(turno);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var turno = await _context.ConfigTurnos
            .FirstOrDefaultAsync(x => x.Id == id && x.Activo, ct)
            ?? throw new KeyNotFoundException($"ConfigTurno con Id {id} no encontrado.");

        // Validar que no tenga relevos futuros asociados
        var tieneRelevosFuturos = await _context.Relevos
            .AnyAsync(r => r.ConfigTurnoId == id && r.Fecha >= DateOnly.FromDateTime(DateTime.Today) && r.Activo, ct);

        if (tieneRelevosFuturos)
            throw new InvalidOperationException("No se puede desactivar el turno porque tiene relevos futuros asociados.");

        turno.Activo = false;
        // ModificadoPor y FechaModificacion los asigna automáticamente el DbContext

        await _context.SaveChangesAsync(ct);
    }

    private static ConfigTurnoResponse MapToResponse(ConfigTurno turno)
    {
        return new ConfigTurnoResponse
        {
            Id = turno.Id,
            Nombre = turno.Nombre,
            HoraInicioSaliente = turno.HoraInicioSaliente,
            HoraFinSaliente = turno.HoraFinSaliente,
            HoraInicioEntrante = turno.HoraInicioEntrante,
            HoraFinEntrante = turno.HoraFinEntrante,
            Activo = turno.Activo,
            FechaCreacion = turno.FechaCreacion,
            CreadoPor = turno.CreadoPor,
            FechaModificacion = turno.FechaModificacion,
            ModificadoPor = turno.ModificadoPor
        };
    }

    private static ConfigTurnoSummaryResponse MapToSummary(ConfigTurno turno)
    {
        return new ConfigTurnoSummaryResponse
        {
            Id = turno.Id,
            Nombre = turno.Nombre,
            Activo = turno.Activo,
            HoraInicioSaliente = turno.HoraInicioSaliente,
            HoraFinSaliente = turno.HoraFinSaliente,
            HoraInicioEntrante = turno.HoraInicioEntrante,
            HoraFinEntrante = turno.HoraFinEntrante
        };
    }
}