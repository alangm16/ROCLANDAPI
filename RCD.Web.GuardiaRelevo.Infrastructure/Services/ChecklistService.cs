// Infrastructure/Services/ChecklistService.cs
using Microsoft.EntityFrameworkCore;
using RCD.Web.GuardiaRelevo.Application.DTOs;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Domain.Models.Entities;
using RCD.Web.GuardiaRelevo.Infrastructure.Data;

namespace RCD.Web.GuardiaRelevo.Infrastructure.Services;

public class ChecklistService : IChecklistService
{
    private readonly GuardiaRelevoDbContext _context;
    private readonly IIncidenciaService _incidenciaService;

    public ChecklistService(GuardiaRelevoDbContext context, IIncidenciaService incidenciaService)
    {
        _context = context;
        _incidenciaService = incidenciaService;
    }

    // --- Puntos ---
    public async Task<ChecklistPuntoResponse> GetPuntoByIdAsync(int id, CancellationToken ct = default)
    {
        var punto = await _context.ChecklistPuntos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Punto {id} no encontrado.");
        return MapPuntoResponse(punto);
    }

    public async Task<IReadOnlyList<ChecklistPuntoResponse>> GetPuntosActivosAsync(CancellationToken ct = default)
    {
        var puntos = await _context.ChecklistPuntos.AsNoTracking().Where(p => p.Activo).OrderBy(p => p.Orden).ToListAsync(ct);
        return puntos.Select(MapPuntoResponse).ToList();
    }

    public async Task<IReadOnlyList<ChecklistPuntosPorCategoriaResponse>> GetPuntosAgrupadosPorCategoriaAsync(CancellationToken ct = default)
    {
        var puntos = await _context.ChecklistPuntos.AsNoTracking().Where(p => p.Activo).OrderBy(p => p.Categoria).ThenBy(p => p.Orden).ToListAsync(ct);
        return puntos.GroupBy(p => p.Categoria).Select(g => new ChecklistPuntosPorCategoriaResponse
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
    }

    public async Task<ChecklistPuntoResponse> CrearPuntoAsync(CrearChecklistPuntoRequest request, CancellationToken ct = default)
    {
        var punto = new ChecklistPunto
        {
            Categoria = request.Categoria,
            Nombre = request.Nombre,
            Descripcion = request.Descripcion,
            Orden = request.Orden,
            Activo = true
        };
        _context.ChecklistPuntos.Add(punto);
        await _context.SaveChangesAsync(ct);
        return MapPuntoResponse(punto);
    }

    public async Task<ChecklistPuntoResponse> ActualizarPuntoAsync(int id, ActualizarChecklistPuntoRequest request, CancellationToken ct = default)
    {
        var punto = await _context.ChecklistPuntos.FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Punto {id} no encontrado.");
        punto.Categoria = request.Categoria;
        punto.Nombre = request.Nombre;
        punto.Descripcion = request.Descripcion;
        punto.Orden = request.Orden;
        punto.Activo = request.Activo;
        await _context.SaveChangesAsync(ct);
        return MapPuntoResponse(punto);
    }

    public async Task ReordenarPuntosAsync(ReordenarChecklistPuntosRequest request, CancellationToken ct = default)
    {
        var ids = request.Items.Select(x => x.Id).ToList();
        var puntos = await _context.ChecklistPuntos.Where(p => ids.Contains(p.Id)).ToListAsync(ct);
        foreach (var item in request.Items)
        {
            var punto = puntos.FirstOrDefault(p => p.Id == item.Id);
            if (punto != null) punto.Orden = item.Orden;
        }
        await _context.SaveChangesAsync(ct);
    }

    public async Task DesactivarPuntoAsync(int id, CancellationToken ct = default)
    {
        var punto = await _context.ChecklistPuntos.FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Punto {id} no encontrado.");
        punto.Activo = false;
        await _context.SaveChangesAsync(ct);
    }

    // --- Respuestas ---
    public async Task<IReadOnlyList<ChecklistRespuestaResponse>> GetRespuestasPorParticipanteAsync(int participanteId, CancellationToken ct = default)
    {
        var respuestas = await _context.ChecklistRespuestas.AsNoTracking().Include(r => r.Punto)
            .Where(r => r.ParticipanteId == participanteId).ToListAsync(ct);
        return respuestas.Select(MapRespuestaResponse).ToList();
    }

    public async Task<IReadOnlyList<DiscrepanciaRespuestaResponse>> GetDiscrepanciasPorRelevoAsync(int relevoId, CancellationToken ct = default)
    {
        var participantes = await _context.Participantes.Where(p => p.RelevoId == relevoId).ToListAsync(ct);
        var saliente = participantes.FirstOrDefault(p => p.Rol == "Saliente");
        var entrante = participantes.FirstOrDefault(p => p.Rol == "Entrante");
        if (saliente == null || entrante == null) return new List<DiscrepanciaRespuestaResponse>();

        var respSal = await _context.ChecklistRespuestas.Where(r => r.ParticipanteId == saliente.Id).ToDictionaryAsync(r => r.PuntoId, ct);
        var respEnt = await _context.ChecklistRespuestas.Where(r => r.ParticipanteId == entrante.Id).ToDictionaryAsync(r => r.PuntoId, ct);
        var todosPuntos = respSal.Keys.Union(respEnt.Keys).Distinct();
        var puntos = await _context.ChecklistPuntos.Where(p => todosPuntos.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);

        var result = new List<DiscrepanciaRespuestaResponse>();
        foreach (var puntoId in todosPuntos)
        {
            var punto = puntos[puntoId];
            bool? salOk = respSal.ContainsKey(puntoId) ? respSal[puntoId].Respuesta : null;
            bool? entOk = respEnt.ContainsKey(puntoId) ? respEnt[puntoId].Respuesta : null;
            result.Add(new DiscrepanciaRespuestaResponse
            {
                PuntoId = puntoId,
                NombrePunto = punto.Nombre,
                CategoriaPunto = punto.Categoria,
                RespuestaSaliente = salOk,
                ComentarioSaliente = salOk.HasValue ? respSal[puntoId].Comentario : null,
                RespuestaEntrante = entOk,
                ComentarioEntrante = entOk.HasValue ? respEnt[puntoId].Comentario : null,
                EsDiscrepancia = salOk.HasValue && entOk.HasValue && salOk != entOk
            });
        }
        return result;
    }

    public async Task<ChecklistRespuestaResponse> GuardarRespuestaAsync(int participanteId, GuardarRespuestaRequest request, CancellationToken ct = default)
    {
        var participante = await _context.Participantes.FirstOrDefaultAsync(p => p.Id == participanteId && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Participante {participanteId} no encontrado.");
        if (participante.Estado != "EnCurso")
            throw new InvalidOperationException("Solo se pueden guardar respuestas mientras el turno está en curso.");

        var respuesta = await _context.ChecklistRespuestas.FirstOrDefaultAsync(r => r.ParticipanteId == participanteId && r.PuntoId == request.PuntoId, ct);
        if (respuesta == null)
        {
            respuesta = new ChecklistRespuesta
            {
                ParticipanteId = participanteId,
                PuntoId = request.PuntoId,
                Respuesta = request.Respuesta,
                Comentario = request.Comentario,
                FechaRespuesta = DateTime.UtcNow
            };
            _context.ChecklistRespuestas.Add(respuesta);
        }
        else
        {
            respuesta.Respuesta = request.Respuesta;
            respuesta.Comentario = request.Comentario;
            respuesta.FechaRespuesta = DateTime.UtcNow;
        }
        await _context.SaveChangesAsync(ct);
        await GenerarIncidenciaSiNoOk(respuesta, ct);
        return await GetRespuestaCompleta(respuesta.Id, ct);
    }

    public async Task<IReadOnlyList<ChecklistRespuestaResponse>> GuardarRespuestasBatchAsync(int participanteId, GuardarRespuestasBatchRequest request, CancellationToken ct = default)
    {
        var results = new List<ChecklistRespuestaResponse>();
        foreach (var item in request.Respuestas)
            results.Add(await GuardarRespuestaAsync(participanteId, item, ct));
        return results;
    }

    public async Task GenerarIncidenciasPorDiscrepanciasAsync(int relevoId, CancellationToken ct = default)
    {
        var discrepancias = await GetDiscrepanciasPorRelevoAsync(relevoId, ct);
        foreach (var disc in discrepancias)
        {
            if (disc.RespuestaSaliente == false || disc.RespuestaEntrante == false)
            {
                var comentario = disc.ComentarioEntrante ?? disc.ComentarioSaliente ?? "Sin comentario";
                await _incidenciaService.CrearAsync(new CrearIncidenciaRequest
                {
                    RelevoId = relevoId,
                    PuntoId = disc.PuntoId,
                    TipoOrigen = "NoOk",
                    Descripcion = $"No Ok: {comentario}"
                }, ct);
            }
            else if (disc.RespuestaSaliente != disc.RespuestaEntrante)
            {
                await _incidenciaService.CrearAsync(new CrearIncidenciaRequest
                {
                    RelevoId = relevoId,
                    PuntoId = disc.PuntoId,
                    TipoOrigen = "Discrepancia",
                    Descripcion = $"Discrepancia: Saliente={disc.RespuestaSaliente} / Entrante={disc.RespuestaEntrante}"
                }, ct);
            }
        }
    }

    // Helpers privados
    private async Task GenerarIncidenciaSiNoOk(ChecklistRespuesta respuesta, CancellationToken ct)
    {
        if (!respuesta.Respuesta)
        {
            var participante = await _context.Participantes.AsNoTracking().FirstAsync(p => p.Id == respuesta.ParticipanteId, ct);
            var existe = await _context.Incidencias.AnyAsync(i => i.RelevoId == participante.RelevoId && i.PuntoId == respuesta.PuntoId && i.TipoOrigen == "NoOk" && i.Activo, ct);
            if (!existe)
            {
                await _incidenciaService.CrearAsync(new CrearIncidenciaRequest
                {
                    RelevoId = participante.RelevoId,
                    PuntoId = respuesta.PuntoId,
                    TipoOrigen = "NoOk",
                    Descripcion = $"Punto marcado NoOk: {respuesta.Comentario ?? "Sin comentario"}"
                }, ct);
            }
        }
    }

    private async Task<ChecklistRespuestaResponse> GetRespuestaCompleta(int id, CancellationToken ct)
    {
        var r = await _context.ChecklistRespuestas.Include(r => r.Punto).FirstAsync(r => r.Id == id, ct);
        return MapRespuestaResponse(r);
    }

    private static ChecklistPuntoResponse MapPuntoResponse(ChecklistPunto p) => new()
    {
        Id = p.Id,
        Categoria = p.Categoria,
        Nombre = p.Nombre,
        Descripcion = p.Descripcion,
        Orden = p.Orden,
        Activo = p.Activo,
        FechaCreacion = p.FechaCreacion,
        CreadoPor = p.CreadoPor,
        FechaModificacion = p.FechaModificacion,
        ModificadoPor = p.ModificadoPor
    };
    private static ChecklistRespuestaResponse MapRespuestaResponse(ChecklistRespuesta r) => new()
    {
        Id = r.Id,
        ParticipanteId = r.ParticipanteId,
        PuntoId = r.PuntoId,
        NombrePunto = r.Punto?.Nombre ?? "",
        CategoriaPunto = r.Punto?.Categoria ?? "",
        Respuesta = r.Respuesta,
        Comentario = r.Comentario,
        FechaRespuesta = r.FechaRespuesta
    };
}