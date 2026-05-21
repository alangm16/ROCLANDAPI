// Infrastructure/Services/AppConfigService.cs
using Microsoft.EntityFrameworkCore;
using RCD.Web.GuardiaRelevo.Application.DTOs;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Infrastructure.Data;

namespace RCD.Web.GuardiaRelevo.Infrastructure.Services;

public class AppConfigService : IAppConfigService
{
    private readonly GuardiaRelevoDbContext _context;
    private readonly ITorreonDateTimeProvider _dateTimeProvider;

    public AppConfigService(GuardiaRelevoDbContext context, ITorreonDateTimeProvider dateTimeProvider)
    {
        _context = context;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<ConfiguracionAppResponse> GetConfiguracionAsync(CancellationToken ct = default)
    {
        var config = await _context.ConfiguracionApp.AsNoTracking().FirstOrDefaultAsync(c => c.Id == 1, ct);
        if (config == null) throw new InvalidOperationException("Configuración de aplicación no encontrada.");
        var guardiaA = config.GuardiaA_PerfilId.HasValue
            ? await _context.Perfiles.AsNoTracking().Where(p => p.Id == config.GuardiaA_PerfilId).Select(p => p.NombreCompleto).FirstOrDefaultAsync(ct)
            : null;
        var guardiaB = config.GuardiaB_PerfilId.HasValue
            ? await _context.Perfiles.AsNoTracking().Where(p => p.Id == config.GuardiaB_PerfilId).Select(p => p.NombreCompleto).FirstOrDefaultAsync(ct)
            : null;
        return new ConfiguracionAppResponse
        {
            Id = config.Id,
            ZonaHoraria = config.ZonaHoraria,
            OffsetUTCMinutos = config.OffsetUTCMinutos,
            ModoActivo = config.ModoActivo,
            SoloLunesViernes = config.SoloLunesViernes,
            GuardiaA_PerfilId = config.GuardiaA_PerfilId,
            GuardiaA_Nombre = guardiaA,
            GuardiaB_PerfilId = config.GuardiaB_PerfilId,
            GuardiaB_Nombre = guardiaB,
            FechaModificacion = config.FechaModificacion,
            ModificadoPor = config.ModificadoPor
        };
    }

    public async Task<ConfiguracionAppResponse> UpdateConfiguracionAsync(UpdateConfiguracionAppRequest request, CancellationToken ct = default)
    {
        var config = await _context.ConfiguracionApp.FirstOrDefaultAsync(c => c.Id == 1, ct);
        if (config == null) throw new InvalidOperationException("Configuración de aplicación no encontrada.");
        if (request.ZonaHoraria != null) config.ZonaHoraria = request.ZonaHoraria;
        if (request.OffsetUTCMinutos.HasValue) config.OffsetUTCMinutos = request.OffsetUTCMinutos.Value;
        if (request.ModoActivo != null) config.ModoActivo = request.ModoActivo;
        if (request.SoloLunesViernes.HasValue) config.SoloLunesViernes = request.SoloLunesViernes.Value;
        if (request.GuardiaA_PerfilId.HasValue) config.GuardiaA_PerfilId = request.GuardiaA_PerfilId;
        if (request.GuardiaB_PerfilId.HasValue) config.GuardiaB_PerfilId = request.GuardiaB_PerfilId;
        config.FechaModificacion = DateTime.UtcNow;
        await _context.SaveChangesAsync(ct);
        return await GetConfiguracionAsync(ct);
    }

    public async Task<InfoModoResponse> GetInfoModoAsync(CancellationToken ct = default)
    {
        var config = await _context.ConfiguracionApp.AsNoTracking().FirstAsync(c => c.Id == 1, ct);
        var nowUtc = DateTime.UtcNow;
        var nowLocal = _dateTimeProvider.NowLocal;
        var guardiaANombre = config.GuardiaA_PerfilId.HasValue
            ? await _context.Perfiles.AsNoTracking().Where(p => p.Id == config.GuardiaA_PerfilId).Select(p => p.NombreCompleto).FirstOrDefaultAsync(ct) ?? ""
            : "";
        var guardiaBNombre = config.GuardiaB_PerfilId.HasValue
            ? await _context.Perfiles.AsNoTracking().Where(p => p.Id == config.GuardiaB_PerfilId).Select(p => p.NombreCompleto).FirstOrDefaultAsync(ct) ?? ""
            : "";
        var turnos = await _context.ConfigTurnos.AsNoTracking().Where(t => t.Activo).ToListAsync(ct);
        var turnosInfo = turnos.Select(t => new TurnoInfoModo
        {
            Nombre = t.Nombre,
            ProdSalInicio = t.HoraInicioSaliente.ToString("hh\\:mm"),
            ProdSalFin = t.HoraFinSaliente.ToString("hh\\:mm"),
            ProdEntInicio = t.HoraInicioEntrante.ToString("hh\\:mm"),
            ProdEntFin = t.HoraFinEntrante.ToString("hh\\:mm"),
            PruebaSalInicio = t.HoraInicioSalientePrueba?.ToString("hh\\:mm"),
            PruebaSalFin = t.HoraFinSalientePrueba?.ToString("hh\\:mm"),
            PruebaEntInicio = t.HoraInicioEntrantePrueba?.ToString("hh\\:mm"),
            PruebaEntFin = t.HoraFinEntrantePrueba?.ToString("hh\\:mm")
        }).ToList();
        return new InfoModoResponse
        {
            HoraUTC = nowUtc,
            HoraLocalTorreon = nowLocal,
            OffsetUTCMinutos = config.OffsetUTCMinutos,
            ModoActivo = config.ModoActivo,
            SoloLunesViernes = config.SoloLunesViernes,
            GuardiaA_Nombre = guardiaANombre,
            GuardiaB_Nombre = guardiaBNombre,
            Turnos = turnosInfo
        };
    }
}