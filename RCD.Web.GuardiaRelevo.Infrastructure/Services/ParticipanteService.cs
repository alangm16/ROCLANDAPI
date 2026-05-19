using Microsoft.EntityFrameworkCore;
using RCD.Web.GuardiaRelevo.Application.DTOs.ChecklistRespuesta;
using RCD.Web.GuardiaRelevo.Application.DTOs.Participante;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Domain.Models.Entities;
using RCD.Web.GuardiaRelevo.Infrastructure.Data;

namespace RCD.Web.GuardiaRelevo.Infrastructure.Services;

public class ParticipanteService : IParticipanteService
{
    private readonly GuardiaRelevoDbContext _context;
    private readonly IChecklistRespuestaService _respuestaService;
    private readonly IRelevoService _relevoService;

    public ParticipanteService(
        GuardiaRelevoDbContext context,
        IChecklistRespuestaService respuestaService,
        IRelevoService relevoService)
    {
        _context = context;
        _respuestaService = respuestaService;
        _relevoService = relevoService;
    }

    public async Task<ParticipanteResponse> GetDetalleAsync(int id, CancellationToken ct = default)
    {
        var participante = await _context.Participantes
            .AsNoTracking()
            .Include(p => p.Perfil)
            .Include(p => p.Respuestas)
                .ThenInclude(r => r.Punto)
            .FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Participante {id} no encontrado.");

        return MapToResponse(participante);
    }

    public async Task<IReadOnlyList<ParticipanteResponse>> GetPorRelevoAsync(int relevoId, CancellationToken ct = default)
    {
        var participantes = await _context.Participantes
            .AsNoTracking()
            .Include(p => p.Perfil)
            .Include(p => p.Respuestas)
                .ThenInclude(r => r.Punto)
            .Where(p => p.RelevoId == relevoId && p.Activo)
            .ToListAsync(ct);

        return participantes.Select(MapToResponse).ToList();
    }

    public async Task<ParticipanteResponse> AsignarAsync(AsignarParticipanteRequest request, CancellationToken ct = default)
    {
        var yaExiste = await _context.Participantes
            .AnyAsync(p => p.RelevoId == request.RelevoId && p.Rol == request.Rol && p.Activo, ct);

        if (yaExiste)
            throw new InvalidOperationException($"Ya existe un participante con rol '{request.Rol}' para este relevo.");

        var perfil = await _context.Perfiles
            .FirstOrDefaultAsync(p => p.Id == request.PerfilId && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Perfil {request.PerfilId} no encontrado.");

        var relevo = await _context.Relevos
            .FirstOrDefaultAsync(r => r.Id == request.RelevoId && r.Activo, ct)
            ?? throw new KeyNotFoundException($"Relevo {request.RelevoId} no encontrado.");

        var participante = new Participante
        {
            RelevoId = request.RelevoId,
            PerfilId = request.PerfilId,
            Rol = request.Rol,
            Estado = "Pendiente",
            Activo = true
            // CreadoPor, FechaCreacion los asigna automáticamente el DbContext
        };

        _context.Participantes.Add(participante);
        await _context.SaveChangesAsync(ct);
        return await GetDetalleAsync(participante.Id, ct);
    }

    public async Task<ParticipanteResponse> IniciarAsync(int id, IniciarParticipanteRequest request, CancellationToken ct = default)
    {
        var participante = await _context.Participantes
            .Include(p => p.Relevo)
                .ThenInclude(r => r.ConfigTurno)
            .FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Participante {id} no encontrado.");

        if (participante.Estado != "Pendiente")
            throw new InvalidOperationException($"El participante ya está en estado {participante.Estado}.");

        var turno = participante.Relevo.ConfigTurno;
        var horaActual = TimeOnly.FromDateTime(DateTime.UtcNow);
        var ventanaInicio = participante.Rol == "Saliente" ? turno.HoraInicioSaliente : turno.HoraInicioEntrante;
        var ventanaFin = participante.Rol == "Saliente" ? turno.HoraFinSaliente : turno.HoraFinEntrante;

        if (horaActual < ventanaInicio || horaActual > ventanaFin)
            throw new InvalidOperationException($"No estás dentro de la ventana horaria para iniciar el turno ({ventanaInicio} - {ventanaFin} UTC).");

        participante.Estado = "EnCurso";
        participante.FechaInicio = DateTime.UtcNow;
        participante.Observaciones = request.Observaciones;
        // ModificadoPor, FechaModificacion los asigna automáticamente el DbContext

        await _context.SaveChangesAsync(ct);
        await _relevoService.SincronizarEstadoAsync(participante.RelevoId, ct);

        return await GetDetalleAsync(id, ct);
    }

    public async Task<ParticipanteResponse> CerrarAsync(int id, CerrarParticipanteRequest request, CancellationToken ct = default)
    {
        var participante = await _context.Participantes
            .Include(p => p.Relevo)
                .ThenInclude(r => r.ConfigTurno)
            .FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Participante {id} no encontrado.");

        if (participante.Estado != "EnCurso")
            throw new InvalidOperationException($"No se puede cerrar un participante en estado {participante.Estado}.");

        await _respuestaService.GuardarBatchAsync(id,
            new GuardarRespuestasBatchRequest { Respuestas = request.Respuestas }, ct);

        // Actualizar datos del cierre
        participante.Estado = "Completado";
        participante.FechaFin = DateTime.UtcNow;
        participante.FirmaBase64 = request.FirmaBase64;
        participante.Observaciones = request.Observaciones;
        // ModificadoPor, FechaModificacion los asigna automáticamente el DbContext

        await _context.SaveChangesAsync(ct);

        // Generar incidencias (ya no requiere creadoPor)
        await _respuestaService.GenerarIncidenciasAsync(participante.RelevoId, ct);

        await _relevoService.SincronizarEstadoAsync(participante.RelevoId, ct);

        return await GetDetalleAsync(id, ct);
    }

    public async Task ExpirarAsync(int id, CancellationToken ct = default)
    {
        var participante = await _context.Participantes
            .FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Participante {id} no encontrado.");

        if (participante.Estado != "Pendiente" && participante.Estado != "EnCurso")
            return;

        participante.Estado = "Expirado";
        participante.FechaFin = DateTime.UtcNow;
        // ModificadoPor = null (sistema), FechaModificacion automática
        participante.ModificadoPor = null;
        participante.FechaModificacion = DateTime.UtcNow;

        await _context.SaveChangesAsync(ct);
        await _relevoService.SincronizarEstadoAsync(participante.RelevoId, ct);
    }

    private static ParticipanteResponse MapToResponse(Participante p)
    {
        return new ParticipanteResponse
        {
            Id = p.Id,
            RelevoId = p.RelevoId,
            PerfilId = p.PerfilId,
            NombreGuardia = p.Perfil?.NombreCompleto ?? string.Empty,
            NumeroEmpleado = p.Perfil?.NumeroEmpleado,
            Rol = p.Rol,
            Estado = p.Estado,
            FechaInicio = p.FechaInicio,
            FechaFin = p.FechaFin,
            FirmaBase64 = p.FirmaBase64,
            Observaciones = p.Observaciones,
            Activo = p.Activo,
            FechaCreacion = p.FechaCreacion,
            CreadoPor = p.CreadoPor,
            FechaModificacion = p.FechaModificacion,
            ModificadoPor = p.ModificadoPor,
            Respuestas = p.Respuestas?.Select(r => new RCD.Web.GuardiaRelevo.Application.DTOs.ChecklistRespuesta.ChecklistRespuestaResponse
            {
                Id = r.Id,
                ParticipanteId = r.ParticipanteId,
                PuntoId = r.PuntoId,
                NombrePunto = r.Punto?.Nombre ?? string.Empty,
                CategoriaPunto = r.Punto?.Categoria ?? string.Empty,
                Respuesta = r.Respuesta,
                Comentario = r.Comentario,
                FechaRespuesta = r.FechaRespuesta
            }).ToList() ?? new()
        };
    }
}