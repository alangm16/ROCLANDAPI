using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RCD.AccesoControl.Application.DTOs;
using RCD.AccesoControl.Application.Interfaces;
using RCD.AccesoControl.Infrastructure.Data;

namespace RCD.AccesoControl.Infrastructure.Services;

public class CatalogoService : ICatalogoService
{
    private readonly AccesoControlWebDbContext _db;
    private readonly IMemoryCache _cache;

    private const string CacheKeyAreas = "Catalogos_Areas";
    private const string CacheKeyTiposId = "Catalogos_TiposId";

    // Las claves de motivos incluyen el tipo para que cada combinación se cachee por separado.
    // Ej: "Catalogos_Motivos_Visitante", "Catalogos_Motivos_Colaborador", "Catalogos_Motivos_todos"
    private static string CacheKeyMotivos(string? tipo) =>
        $"Catalogos_Motivos_{tipo ?? "todos"}";

    private static readonly TimeSpan _cacheDuration = TimeSpan.FromHours(8);

    public CatalogoService(AccesoControlWebDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<IEnumerable<CatalogoDto>> ObtenerAreasAsync()
    {
        if (!_cache.TryGetValue(CacheKeyAreas, out IEnumerable<CatalogoDto>? areas))
        {
            areas = await _db.Areas
                .Where(a => a.Activo)
                .OrderBy(a => a.Nombre)
                .Select(a => new CatalogoDto(a.Id, a.Nombre))
                .ToListAsync();

            _cache.Set(CacheKeyAreas, areas, _cacheDuration);
        }

        return areas ?? Array.Empty<CatalogoDto>();
    }

    public async Task<IEnumerable<CatalogoDto>> ObtenerTiposIdentificacionAsync()
    {
        if (!_cache.TryGetValue(CacheKeyTiposId, out IEnumerable<CatalogoDto>? tipos))
        {
            tipos = await _db.TiposIdentificacion
                .Where(t => t.Activo)
                .OrderBy(t => t.Nombre)
                .Select(t => new CatalogoDto(t.Id, t.Nombre))
                .ToListAsync();

            _cache.Set(CacheKeyTiposId, tipos, _cacheDuration);
        }

        return tipos ?? Array.Empty<CatalogoDto>();
    }

    /// <summary>
    /// Devuelve motivos activos. Cuando se proporciona tipoPersona, filtra por ese tipo
    /// y cachea el resultado de forma independiente por combinación.
    /// Valores válidos: "Visitante" | "Proveedor" | "Colaborador" | null (todos)
    /// </summary>
    public async Task<IEnumerable<CatalogoDto>> ObtenerMotivosVisitaAsync(string? tipoPersona = null)
    {
        var cacheKey = CacheKeyMotivos(tipoPersona);

        if (!_cache.TryGetValue(cacheKey, out IEnumerable<CatalogoDto>? motivos))
        {
            var query = _db.MotivosVisita.Where(m => m.Activo);

            if (!string.IsNullOrWhiteSpace(tipoPersona))
                query = query.Where(m => m.TipoPersona == tipoPersona);

            motivos = await query
                .OrderBy(m => m.Nombre)
                .Select(m => new CatalogoDto(m.Id, m.Nombre))
                .ToListAsync();

            _cache.Set(cacheKey, motivos, _cacheDuration);
        }

        return motivos ?? Array.Empty<CatalogoDto>();
    }
}