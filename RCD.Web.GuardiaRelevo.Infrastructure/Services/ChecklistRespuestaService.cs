using Microsoft.EntityFrameworkCore;
using RCD.Web.GuardiaRelevo.Application.DTOs.ChecklistRespuesta;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Domain.Models.Entities;
using RCD.Web.GuardiaRelevo.Infrastructure.Data;

namespace RCD.Web.GuardiaRelevo.Infrastructure.Services;

public class ChecklistRespuestaService : IChecklistRespuestaService
{
    private readonly GuardiaRelevoDbContext _context;
    private readonly IIncidenciaService _incidenciaService;

    public ChecklistRespuestaService(GuardiaRelevoDbContext context, IIncidenciaService incidenciaService)
    {
        _context = context;
        _incidenciaService = incidenciaService;
    }

    public async Task<IReadOnlyList<ChecklistRespuestaResponse>> GetPorParticipanteAsync(int participanteId, CancellationToken ct = default)
    {
        var respuestas = await _context.ChecklistRespuestas
            .AsNoTracking()
            .Include(r => r.Punto)
            .Where(r => r.ParticipanteId == participanteId)
            .ToListAsync(ct);

        return respuestas.Select(MapToResponse).ToList();
    }

    public async Task<IReadOnlyList<DiscrepanciaRespuestaResponse>> GetDiscrepanciasAsync(int relevoId, CancellationToken ct = default)
    {
        var participantes = await _context.Participantes
            .Where(p => p.RelevoId == relevoId)
            .ToListAsync(ct);

        var saliente = participantes.FirstOrDefault(p => p.Rol == "Saliente");
        var entrante = participantes.FirstOrDefault(p => p.Rol == "Entrante");

        if (saliente == null || entrante == null)
            return new List<DiscrepanciaRespuestaResponse>();

        var respSal = await _context.ChecklistRespuestas
            .Where(r => r.ParticipanteId == saliente.Id)
            .ToDictionaryAsync(r => r.PuntoId, ct);

        var respEnt = await _context.ChecklistRespuestas
            .Where(r => r.ParticipanteId == entrante.Id)
            .ToDictionaryAsync(r => r.PuntoId, ct);

        var todosLosPuntos = respSal.Keys.Union(respEnt.Keys).Distinct();
        var puntos = await _context.ChecklistPuntos
            .Where(p => todosLosPuntos.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var discrepancias = new List<DiscrepanciaRespuestaResponse>();
        foreach (var puntoId in todosLosPuntos)
        {
            var punto = puntos[puntoId];
            var salOk = respSal.ContainsKey(puntoId) ? respSal[puntoId].Respuesta : (bool?)null;
            var entOk = respEnt.ContainsKey(puntoId) ? respEnt[puntoId].Respuesta : (bool?)null;
            var esDiscrepancia = salOk.HasValue && entOk.HasValue && salOk != entOk;

            discrepancias.Add(new DiscrepanciaRespuestaResponse
            {
                PuntoId = puntoId,
                NombrePunto = punto.Nombre,
                CategoriaPunto = punto.Categoria,
                RespuestaSaliente = salOk,
                ComentarioSaliente = salOk.HasValue ? respSal[puntoId].Comentario : null,
                RespuestaEntrante = entOk,
                ComentarioEntrante = entOk.HasValue ? respEnt[puntoId].Comentario : null,
                EsDiscrepancia = esDiscrepancia
            });
        }

        return discrepancias;
    }

    public async Task<ChecklistRespuestaResponse> GuardarAsync(int participanteId, GuardarRespuestaRequest request, CancellationToken ct = default)
    {
        var participante = await _context.Participantes
            .FirstOrDefaultAsync(p => p.Id == participanteId && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Participante {participanteId} no encontrado.");

        if (participante.Estado != "EnCurso")
            throw new InvalidOperationException(
                "Solo se pueden guardar respuestas mientras el turno está en curso.");

        var respuestaExistente = await _context.ChecklistRespuestas
            .FirstOrDefaultAsync(r => r.ParticipanteId == participanteId && r.PuntoId == request.PuntoId, ct);

        if (respuestaExistente != null)
        {
            respuestaExistente.Respuesta = request.Respuesta;
            respuestaExistente.Comentario = request.Comentario;
            respuestaExistente.FechaRespuesta = DateTime.UtcNow;
        }
        else
        {
            respuestaExistente = new ChecklistRespuesta
            {
                ParticipanteId = participanteId,
                PuntoId = request.PuntoId,
                Respuesta = request.Respuesta,
                Comentario = request.Comentario,
                FechaRespuesta = DateTime.UtcNow
            };
            _context.ChecklistRespuestas.Add(respuestaExistente);
        }

        await _context.SaveChangesAsync(ct);
        return await GetRespuestaConPunto(respuestaExistente.Id, ct);
    }

    public async Task<IReadOnlyList<ChecklistRespuestaResponse>> GuardarBatchAsync(
    int participanteId,
    GuardarRespuestasBatchRequest request,
    CancellationToken ct = default)
    {
        var responses = new List<ChecklistRespuestaResponse>();
        foreach (var item in request.Respuestas)
        {
            var resp = await GuardarAsync(participanteId, item, ct); // ← participanteId del parámetro
            responses.Add(resp);
        }
        return responses;
    }

    public async Task GenerarIncidenciasAsync(int relevoId, CancellationToken ct = default)
    {
        var discrepancias = await GetDiscrepanciasAsync(relevoId, ct);
        var incidenciasExistentes = await _context.Incidencias
            .Where(i => i.RelevoId == relevoId && i.Activo)
            .ToListAsync(ct);

        foreach (var disc in discrepancias)
        {
            // 1. Si hay NoOk de cualquier participante -> incidencia NoOk
            if (disc.RespuestaSaliente == false)
            {
                if (!incidenciasExistentes.Any(i => i.PuntoId == disc.PuntoId && i.TipoOrigen == "NoOk"))
                {
                    await _incidenciaService.CrearAsync(new RCD.Web.GuardiaRelevo.Application.DTOs.Incidencia.CrearIncidenciaRequest
                    {
                        RelevoId = relevoId,
                        PuntoId = disc.PuntoId,
                        TipoOrigen = "NoOk",
                        Descripcion = $"No Ok registrado por Saliente: {disc.ComentarioSaliente}"
                    }, ct);
                }
            }
            else if (disc.RespuestaEntrante == false)
            {
                if (!incidenciasExistentes.Any(i => i.PuntoId == disc.PuntoId && i.TipoOrigen == "NoOk"))
                {
                    await _incidenciaService.CrearAsync(new RCD.Web.GuardiaRelevo.Application.DTOs.Incidencia.CrearIncidenciaRequest
                    {
                        RelevoId = relevoId,
                        PuntoId = disc.PuntoId,
                        TipoOrigen = "NoOk",
                        Descripcion = $"No Ok registrado por Entrante: {disc.ComentarioEntrante}"
                    }, ct);
                }
            }
            // 2. Si hay discrepancia (ambos respondieron pero diferente)
            else if (disc.EsDiscrepancia)
            {
                if (!incidenciasExistentes.Any(i => i.PuntoId == disc.PuntoId && i.TipoOrigen == "Discrepancia"))
                {
                    await _incidenciaService.CrearAsync(new RCD.Web.GuardiaRelevo.Application.DTOs.Incidencia.CrearIncidenciaRequest
                    {
                        RelevoId = relevoId,
                        PuntoId = disc.PuntoId,
                        TipoOrigen = "Discrepancia",
                        Descripcion = $"Discrepancia: Saliente={disc.RespuestaSaliente}, Entrante={disc.RespuestaEntrante}"
                    }, ct);
                }
            }
        }
    }

    private async Task<ChecklistRespuestaResponse> GetRespuestaConPunto(int id, CancellationToken ct)
    {
        var respuesta = await _context.ChecklistRespuestas
            .Include(r => r.Punto)
            .FirstAsync(r => r.Id == id, ct);

        return MapToResponse(respuesta);
    }

    private static ChecklistRespuestaResponse MapToResponse(ChecklistRespuesta r)
    {
        return new ChecklistRespuestaResponse
        {
            Id = r.Id,
            ParticipanteId = r.ParticipanteId,
            PuntoId = r.PuntoId,
            NombrePunto = r.Punto?.Nombre ?? string.Empty,
            CategoriaPunto = r.Punto?.Categoria ?? string.Empty,
            Respuesta = r.Respuesta,
            Comentario = r.Comentario,
            FechaRespuesta = r.FechaRespuesta
        };
    }
}