using Microsoft.EntityFrameworkCore;
using RCD.Web.GuardiaRelevo.Application.DTOs.Common;
using RCD.Web.GuardiaRelevo.Application.DTOs.Participante;
using RCD.Web.GuardiaRelevo.Application.DTOs.Relevo;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Domain.Constants;
using RCD.Web.GuardiaRelevo.Domain.Models.Entities;
using RCD.Web.GuardiaRelevo.Infrastructure.Data;

namespace RCD.Web.GuardiaRelevo.Infrastructure.Services;

public class RelevoService : IRelevoService
{
    private readonly GuardiaRelevoDbContext _context;
    private readonly IParticipanteService _participanteService;
    public RelevoService(GuardiaRelevoDbContext context, IParticipanteService participanteService)
    {
        _context = context;
        _participanteService = participanteService;
    }

    public async Task<RelevoDetalleResponse> GetDetalleAsync(int id, CancellationToken ct = default)
    {
        var relevo = await _context.Relevos
            .AsNoTracking()
            .Include(r => r.ConfigTurno)
            .Include(r => r.Participantes)
                .ThenInclude(p => p.Perfil)
            .Include(r => r.Participantes)
                .ThenInclude(p => p.Respuestas)
                    .ThenInclude(r => r.Punto)
            .Include(r => r.Incidencias)
                .ThenInclude(i => i.Punto)
            .FirstOrDefaultAsync(r => r.Id == id && r.Activo, ct)
            ?? throw new KeyNotFoundException($"Relevo con Id {id} no encontrado.");

        return MapToDetalleResponse(relevo);
    }

    public async Task<RelevoHoyResponse?> GetHoyAsync(int configTurnoId, CancellationToken ct = default)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var relevo = await _context.Relevos
            .AsNoTracking()
            .Include(r => r.ConfigTurno)
            .Include(r => r.Participantes)
                .ThenInclude(p => p.Perfil)
            .FirstOrDefaultAsync(r => r.ConfigTurnoId == configTurnoId && r.Fecha == hoy && r.Activo, ct);

        if (relevo == null)
            return null;

        return MapToHoyResponse(relevo);
    }

    public async Task<PagedResult<RelevoListResponse>> GetPagedAsync(FiltrarRelevosRequest filtro, CancellationToken ct = default)
    {
        var query = _context.Relevos
            .AsNoTracking()
            .Include(r => r.ConfigTurno)
            .Include(r => r.Participantes)
                .ThenInclude(p => p.Perfil)
            .Where(r => r.Activo);

        if (filtro.FechaDesde.HasValue)
            query = query.Where(r => r.Fecha >= filtro.FechaDesde.Value);
        if (filtro.FechaHasta.HasValue)
            query = query.Where(r => r.Fecha <= filtro.FechaHasta.Value);
        if (filtro.ConfigTurnoId.HasValue)
            query = query.Where(r => r.ConfigTurnoId == filtro.ConfigTurnoId.Value);
        if (!string.IsNullOrEmpty(filtro.Estado))
            query = query.Where(r => r.Estado == filtro.Estado);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(r => r.Fecha)
            .ThenBy(r => r.ConfigTurno.Nombre)
            .Skip((filtro.Page - 1) * filtro.PageSize)
            .Take(filtro.PageSize)
            .Select(r => new RelevoListResponse
            {
                Id = r.Id,
                Fecha = r.Fecha,
                NombreTurno = r.ConfigTurno.Nombre,
                Estado = r.Estado,
                NombreSaliente = r.Participantes.FirstOrDefault(p => p.Rol == "Saliente") != null ?
                    r.Participantes.First(p => p.Rol == "Saliente").Perfil.NombreCompleto : null,
                NombreEntrante = r.Participantes.FirstOrDefault(p => p.Rol == "Entrante") != null ?
                    r.Participantes.First(p => p.Rol == "Entrante").Perfil.NombreCompleto : null,
                TotalIncidenciasAbiertas = r.Incidencias.Count(i => i.Estado == "Abierta" && i.Activo),
                TotalIncidenciasResueltas = r.Incidencias.Count(i => i.Estado == "Resuelta" && i.Activo)
            })
            .ToListAsync(ct);

        return new PagedResult<RelevoListResponse>
        {
            Items = items,
            TotalCount = total,
            Page = filtro.Page,
            PageSize = filtro.PageSize
        };
    }

    public async Task<RelevoDetalleResponse> CrearAsync(CrearRelevoRequest request, CancellationToken ct = default)
    {
        var yaExiste = await _context.Relevos
            .AnyAsync(r => r.ConfigTurnoId == request.ConfigTurnoId && r.Fecha == request.Fecha && r.Activo, ct);

        if (yaExiste)
            throw new InvalidOperationException($"Ya existe un relevo para el turno {request.ConfigTurnoId} en la fecha {request.Fecha}.");

        var relevo = new Relevo
        {
            ConfigTurnoId = request.ConfigTurnoId,
            Fecha = request.Fecha,
            Estado = "Pendiente",
            Activo = true
            // CreadoPor, FechaCreacion los asigna automáticamente el DbContext
        };

        _context.Relevos.Add(relevo);
        await _context.SaveChangesAsync(ct);
        return await GetDetalleAsync(relevo.Id, ct);
    }

    public async Task<RelevoDetalleResponse> ActualizarEstadoAsync(int id, ActualizarEstadoRelevoRequest request, CancellationToken ct = default)
    {
        var relevo = await _context.Relevos
            .FirstOrDefaultAsync(r => r.Id == id && r.Activo, ct)
            ?? throw new KeyNotFoundException($"Relevo con Id {id} no encontrado.");

        if (!new[] { "Pendiente", "EnCurso", "Completado", "Incompleto" }.Contains(request.Estado))
            throw new InvalidOperationException($"Estado {request.Estado} no válido.");

        relevo.Estado = request.Estado;
        // ModificadoPor, FechaModificacion los asigna automáticamente el DbContext

        await _context.SaveChangesAsync(ct);
        return await GetDetalleAsync(id, ct);
    }

    public async Task SincronizarEstadoAsync(int relevoId, CancellationToken ct = default)
    {
        var relevo = await _context.Relevos
            .Include(r => r.Participantes)
            .FirstOrDefaultAsync(r => r.Id == relevoId && r.Activo, ct)
            ?? throw new KeyNotFoundException($"Relevo {relevoId} no encontrado.");

        var participantes = relevo.Participantes.Where(p => p.Activo).ToList();
        var saliente = participantes.FirstOrDefault(p => p.Rol == "Saliente");
        var entrante = participantes.FirstOrDefault(p => p.Rol == "Entrante");

        string nuevoEstado = relevo.Estado;

        if (saliente == null || entrante == null)
        {
            nuevoEstado = "Pendiente";
        }
        else if (saliente.Estado == "Completado" && entrante.Estado == "Completado")
        {
            nuevoEstado = "Completado";
        }
        else if (saliente.Estado == "Expirado" || entrante.Estado == "Expirado")
        {
            nuevoEstado = "Incompleto";
        }
        else if (saliente.Estado == "EnCurso" || entrante.Estado == "EnCurso")
        {
            nuevoEstado = "EnCurso";
        }
        else
        {
            nuevoEstado = "Pendiente";
        }

        if (relevo.Estado != nuevoEstado)
        {
            relevo.Estado = nuevoEstado;
            // FechaModificacion la asigna automáticamente el DbContext (ya que es Modified)
            await _context.SaveChangesAsync(ct);
        }
    }

    // Métodos de mapeo (sin cambios)
    private static RelevoDetalleResponse MapToDetalleResponse(Relevo r)
    {
        return new RelevoDetalleResponse
        {
            Id = r.Id,
            ConfigTurnoId = r.ConfigTurnoId,
            NombreTurno = r.ConfigTurno?.Nombre ?? string.Empty,
            Fecha = r.Fecha,
            Estado = r.Estado,
            Saliente = r.Participantes.FirstOrDefault(p => p.Rol == "Saliente") != null ?
                MapToParticipanteResponse(r.Participantes.First(p => p.Rol == "Saliente")) : null,
            Entrante = r.Participantes.FirstOrDefault(p => p.Rol == "Entrante") != null ?
                MapToParticipanteResponse(r.Participantes.First(p => p.Rol == "Entrante")) : null,
            Incidencias = r.Incidencias.Where(i => i.Activo).Select(i => MapToIncidenciaResponse(i)).ToList(),
            Activo = r.Activo,
            FechaCreacion = r.FechaCreacion,
            CreadoPor = r.CreadoPor,
            FechaModificacion = r.FechaModificacion,
            ModificadoPor = r.ModificadoPor
        };
    }

    private static RCD.Web.GuardiaRelevo.Application.DTOs.Participante.ParticipanteResponse MapToParticipanteResponse(Participante p)
    {
        return new RCD.Web.GuardiaRelevo.Application.DTOs.Participante.ParticipanteResponse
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

    private static RCD.Web.GuardiaRelevo.Application.DTOs.Incidencia.IncidenciaResponse MapToIncidenciaResponse(Incidencia i)
    {
        return new RCD.Web.GuardiaRelevo.Application.DTOs.Incidencia.IncidenciaResponse
        {
            Id = i.Id,
            RelevoId = i.RelevoId,
            FechaRelevo = i.Relevo?.Fecha ?? DateOnly.MinValue,
            PuntoId = i.PuntoId,
            NombrePunto = i.Punto?.Nombre ?? string.Empty,
            CategoriaPunto = i.Punto?.Categoria ?? string.Empty,
            TipoOrigen = i.TipoOrigen,
            Descripcion = i.Descripcion,
            FotoBase64 = i.Foto != null ? Convert.ToBase64String(i.Foto) : null,
            MimeType = i.MimeType,
            Estado = i.Estado,
            ResueltaPorId = i.ResueltaPorId,
            ResueltaPorNombre = i.ResueltaPor?.NombreCompleto,
            FechaResolucion = i.FechaResolucion,
            NotaResolucion = i.NotaResolucion,
            Activo = i.Activo,
            FechaCreacion = i.FechaCreacion,
            CreadoPor = i.CreadoPor,
            FechaModificacion = i.FechaModificacion,
            ModificadoPor = i.ModificadoPor
        };
    }

    private static RelevoHoyResponse MapToHoyResponse(Relevo r)
    {
        var turno = r.ConfigTurno;
        var saliente = r.Participantes.FirstOrDefault(p => p.Rol == "Saliente");
        var entrante = r.Participantes.FirstOrDefault(p => p.Rol == "Entrante");

        return new RelevoHoyResponse
        {
            RelevoId = r.Id,
            Fecha = r.Fecha,
            NombreTurno = turno?.Nombre ?? string.Empty,
            Estado = r.Estado,
            HoraInicioSaliente = turno?.HoraInicioSaliente ?? new TimeOnly(),
            HoraFinSaliente = turno?.HoraFinSaliente ?? new TimeOnly(),
            HoraInicioEntrante = turno?.HoraInicioEntrante ?? new TimeOnly(),
            HoraFinEntrante = turno?.HoraFinEntrante ?? new TimeOnly(),
            Saliente = saliente != null ? new RCD.Web.GuardiaRelevo.Application.DTOs.Participante.ParticipanteSummaryResponse
            {
                Id = saliente.Id,
                PerfilId = saliente.PerfilId,
                NombreGuardia = saliente.Perfil?.NombreCompleto ?? string.Empty,
                Rol = saliente.Rol,
                Estado = saliente.Estado,
                FechaInicio = saliente.FechaInicio,
                FechaFin = saliente.FechaFin,
                TotalOk = saliente.Respuestas?.Count(x => x.Respuesta == true) ?? 0,
                TotalNoOk = saliente.Respuestas?.Count(x => x.Respuesta == false) ?? 0
            } : null,
            Entrante = entrante != null ? new RCD.Web.GuardiaRelevo.Application.DTOs.Participante.ParticipanteSummaryResponse
            {
                Id = entrante.Id,
                PerfilId = entrante.PerfilId,
                NombreGuardia = entrante.Perfil?.NombreCompleto ?? string.Empty,
                Rol = entrante.Rol,
                Estado = entrante.Estado,
                FechaInicio = entrante.FechaInicio,
                FechaFin = entrante.FechaFin,
                TotalOk = entrante.Respuestas?.Count(x => x.Respuesta == true) ?? 0,
                TotalNoOk = entrante.Respuestas?.Count(x => x.Respuesta == false) ?? 0
            } : null
        };
    }

    public async Task<RelevoDetalleResponse> AsegurarRelevoHoyAsync(int configTurnoId, CancellationToken ct)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var existente = await _context.Relevos
            .FirstOrDefaultAsync(r => r.ConfigTurnoId == configTurnoId && r.Fecha == hoy && r.Activo, ct);

        if (existente != null)
            return await GetDetalleAsync(existente.Id, ct);

        var request = new CrearRelevoRequest { ConfigTurnoId = configTurnoId, Fecha = hoy };
        return await CrearAsync(request, ct);
    }

    public async Task<RelevoActivoGuardiaResponse> ObtenerRelevoActivoParaGuardiaAsync(
    int perfilId, CancellationToken ct)
    {
        // 1. Obtener el perfil y su turno base (solo para validar existencia)
        var perfil = await _context.Perfiles
            .FirstOrDefaultAsync(p => p.Id == perfilId && p.Activo, ct)
            ?? throw new KeyNotFoundException("Perfil no encontrado.");

        // 2. Obtener todas las configuraciones de turno activas
        var turnos = await _context.ConfigTurnos
            .Where(t => t.Activo)
            .ToListAsync(ct);

        // 3. Hora actual UTC (como está en el servicio)
        var horaActual = TimeOnly.FromDateTime(DateTime.UtcNow);

        // 4. Determinar qué turno está activo según la ventana horaria
        var turnoActivo = turnos.FirstOrDefault(t =>
            (horaActual >= t.HoraInicioSaliente && horaActual <= t.HoraFinSaliente) ||
            (horaActual >= t.HoraInicioEntrante && horaActual <= t.HoraFinEntrante));

        if (turnoActivo == null)
            throw new InvalidOperationException(
                $"La hora {horaActual:HH:mm} no coincide con ninguna ventana de relevo.");

        // 5. Determinar el rol (Saliente/Entrante) usando la tabla AsignacionBase
        //    Buscamos la asignación vigente para este turno y perfil
        var asignacion = await _context.AsignacionesBase
            .FirstOrDefaultAsync(a => a.ConfigTurnoId == turnoActivo.Id
                && a.PerfilId == perfilId
                && a.Activo
                && DateOnly.FromDateTime(DateTime.UtcNow) >= a.FechaVigenciaDesde
                && (a.FechaVigenciaHasta == null || DateOnly.FromDateTime(DateTime.UtcNow) <= a.FechaVigenciaHasta), ct);

        if (asignacion == null)
            throw new InvalidOperationException(
                $"El guardia {perfil.NombreCompleto} no tiene asignación vigente para el turno {turnoActivo.Nombre}.");

        string rol = asignacion.Rol;

        // 6. Validar que la hora actual esté dentro de la ventana específica del rol
        TimeOnly ventanaInicio, ventanaFin;
        if (rol == RolParticipante.Saliente)
        {
            ventanaInicio = turnoActivo.HoraInicioSaliente;
            ventanaFin = turnoActivo.HoraFinSaliente;
        }
        else
        {
            ventanaInicio = turnoActivo.HoraInicioEntrante;
            ventanaFin = turnoActivo.HoraFinEntrante;
        }

        bool estaDentro = horaActual >= ventanaInicio && horaActual <= ventanaFin;

        // 7. Asegurar la existencia del relevo y del participante
        var relevo = await AsegurarRelevoHoyAsync(turnoActivo.Id, ct);
        var participanteResponse = await _participanteService.AsegurarOParticipanteAsync(relevo.Id, perfilId, rol, ct);

        // 8. Construir respuesta
        var relevoHoy = await GetHoyAsync(turnoActivo.Id, ct);
        return new RelevoActivoGuardiaResponse
        {
            Relevo = relevoHoy!,
            ParticipanteId = participanteResponse.Id,
            Rol = rol,
            EstadoParticipante = participanteResponse.Estado,
            VentanaInicio = ventanaInicio,
            VentanaFin = ventanaFin,
            EstaDentroVentana = estaDentro,
            PuedeIniciar = participanteResponse.Estado == EstadoParticipante.Pendiente && estaDentro,
            PuedeCerrar = participanteResponse.Estado == EstadoParticipante.EnCurso
        };
    }
}