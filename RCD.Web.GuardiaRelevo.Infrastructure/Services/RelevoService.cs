// Infrastructure/Services/RelevoService.cs (nueva versión)
using Microsoft.EntityFrameworkCore;
using RCD.Web.GuardiaRelevo.Application.DTOs;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Domain.Constants;
using RCD.Web.GuardiaRelevo.Domain.Models.Entities;
using RCD.Web.GuardiaRelevo.Infrastructure.Data;

namespace RCD.Web.GuardiaRelevo.Infrastructure.Services;

public class RelevoService : IRelevoService
{
    private readonly GuardiaRelevoDbContext _context;
    private readonly IChecklistService _checklistService;
    private readonly ITorreonDateTimeProvider _dateTimeProvider;

    public RelevoService(GuardiaRelevoDbContext context, IChecklistService checklistService, ITorreonDateTimeProvider dateTimeProvider)
    {
        _context = context;
        _checklistService = checklistService;
        _dateTimeProvider = dateTimeProvider;
    }

    // --- Relevo ---
    public async Task<RelevoDetalleResponse> GetRelevoDetalleAsync(int id, CancellationToken ct = default)
    {
        var relevo = await _context.Relevos.AsNoTracking()
            .Include(r => r.ConfigTurno)
            .Include(r => r.Participantes).ThenInclude(p => p.Perfil)
            .Include(r => r.Participantes).ThenInclude(p => p.Respuestas).ThenInclude(r => r.Punto)
            .Include(r => r.Incidencias).ThenInclude(i => i.Punto)
            .FirstOrDefaultAsync(r => r.Id == id && r.Activo, ct)
            ?? throw new KeyNotFoundException($"Relevo {id} no encontrado.");
        return MapToDetalleResponse(relevo);
    }

    public async Task<RelevoHoyResponse?> GetRelevoHoyAsync(int configTurnoId, CancellationToken ct = default)
    {
        var hoy = _dateTimeProvider.TodayLocal;
        var turno = await _context.ConfigTurnos.AsNoTracking().FirstOrDefaultAsync(t => t.Id == configTurnoId && t.Activo, ct);
        if (turno == null) return null;
        var resumen = await _context.RelevosResumen.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Fecha == hoy && r.Turno == turno.Nombre, ct);
        if (resumen == null) return null;
        return new RelevoHoyResponse
        {
            RelevoId = resumen.RelevoId,
            Fecha = resumen.Fecha,
            NombreTurno = turno.Nombre,
            Estado = resumen.EstadoRelevo,
            HoraInicioSaliente = turno.HoraInicioSaliente,
            HoraFinSaliente = turno.HoraFinSaliente,
            HoraInicioEntrante = turno.HoraInicioEntrante,
            HoraFinEntrante = turno.HoraFinEntrante,
            Saliente = new ParticipanteSummaryResponse
            {
                Id = 0,
                NombreGuardia = resumen.Saliente ?? "",
                Rol = "Saliente",
                Estado = resumen.EstadoSaliente ?? "Pendiente",
                FechaInicio = resumen.InicioSaliente,
                FechaFin = resumen.FinSaliente,
                TotalOk = resumen.OkSaliente,
                TotalNoOk = resumen.NoOkSaliente
            },
            Entrante = new ParticipanteSummaryResponse
            {
                Id = 0,
                NombreGuardia = resumen.Entrante ?? "",
                Rol = "Entrante",
                Estado = resumen.EstadoEntrante ?? "Pendiente",
                FechaInicio = resumen.InicioEntrante,
                FechaFin = resumen.FinEntrante,
                TotalOk = resumen.OkEntrante,
                TotalNoOk = resumen.NoOkEntrante
            }
        };
    }

    public async Task<PagedResult<RelevoListResponse>> GetRelevosPagedAsync(FiltrarRelevosRequest filtro, CancellationToken ct = default)
    {
        var query = _context.RelevosResumen.AsNoTracking();
        if (filtro.FechaDesde.HasValue) query = query.Where(r => r.Fecha >= filtro.FechaDesde.Value);
        if (filtro.FechaHasta.HasValue) query = query.Where(r => r.Fecha <= filtro.FechaHasta.Value);
        if (filtro.ConfigTurnoId.HasValue)
        {
            var turnoNombre = await _context.ConfigTurnos.Where(t => t.Id == filtro.ConfigTurnoId.Value && t.Activo)
                .Select(t => t.Nombre).FirstOrDefaultAsync(ct);
            if (!string.IsNullOrEmpty(turnoNombre)) query = query.Where(r => r.Turno == turnoNombre);
        }
        if (!string.IsNullOrEmpty(filtro.Estado)) query = query.Where(r => r.EstadoRelevo == filtro.Estado);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(r => r.Fecha).ThenBy(r => r.Turno)
            .Skip((filtro.Page - 1) * filtro.PageSize).Take(filtro.PageSize)
            .Select(r => new RelevoListResponse
            {
                Id = r.RelevoId,
                Fecha = r.Fecha,
                NombreTurno = r.Turno,
                Estado = r.EstadoRelevo,
                NombreSaliente = r.Saliente,
                NombreEntrante = r.Entrante,
                TotalIncidenciasAbiertas = r.IncidenciasAbiertas,
                TotalIncidenciasResueltas = r.IncidenciasResueltas
            }).ToListAsync(ct);
        return new PagedResult<RelevoListResponse> { Items = items, TotalCount = total, Page = filtro.Page, PageSize = filtro.PageSize };
    }

    public async Task<RelevoDetalleResponse> CrearRelevoAsync(CrearRelevoRequest request, CancellationToken ct = default)
    {
        if (await _context.Relevos.AnyAsync(r => r.ConfigTurnoId == request.ConfigTurnoId && r.Fecha == request.Fecha && r.Activo, ct))
            throw new InvalidOperationException($"Ya existe un relevo para el turno {request.ConfigTurnoId} en la fecha {request.Fecha}.");
        var relevo = new Relevo { ConfigTurnoId = request.ConfigTurnoId, Fecha = request.Fecha, Estado = "Pendiente", Activo = true };
        _context.Relevos.Add(relevo);
        await _context.SaveChangesAsync(ct);
        return await GetRelevoDetalleAsync(relevo.Id, ct);
    }

    public async Task<RelevoDetalleResponse> ActualizarEstadoRelevoAsync(int id, ActualizarEstadoRelevoRequest request, CancellationToken ct = default)
    {
        var relevo = await _context.Relevos.FirstOrDefaultAsync(r => r.Id == id && r.Activo, ct)
            ?? throw new KeyNotFoundException($"Relevo {id} no encontrado.");
        if (!new[] { "Pendiente", "EnCurso", "Completado", "Incompleto" }.Contains(request.Estado))
            throw new InvalidOperationException($"Estado {request.Estado} no válido.");
        relevo.Estado = request.Estado;
        await _context.SaveChangesAsync(ct);
        return await GetRelevoDetalleAsync(id, ct);
    }

    public async Task SincronizarEstadoRelevoAsync(int relevoId, CancellationToken ct = default)
    {
        var relevo = await _context.Relevos.Include(r => r.Participantes).FirstOrDefaultAsync(r => r.Id == relevoId && r.Activo, ct);
        if (relevo == null) return;
        var participantes = relevo.Participantes.Where(p => p.Activo).ToList();
        var saliente = participantes.FirstOrDefault(p => p.Rol == "Saliente");
        var entrante = participantes.FirstOrDefault(p => p.Rol == "Entrante");
        if (saliente == null || entrante == null) return;
        string nuevoEstado = (saliente.Estado, entrante.Estado) switch
        {
            ("Completado", "Completado") => "Completado",
            (_, "Expirado") or ("Expirado", _) => "Incompleto",
            (_, "EnCurso") or ("EnCurso", _) => "EnCurso",
            _ => "Pendiente"
        };
        if (relevo.Estado != nuevoEstado)
        {
            relevo.Estado = nuevoEstado;
            await _context.SaveChangesAsync(ct);
        }
    }

    public async Task<RelevoDetalleResponse> AsegurarRelevoHoyAsync(int configTurnoId, CancellationToken ct = default)
    {
        var hoy = _dateTimeProvider.TodayLocal;
        var existente = await _context.Relevos.FirstOrDefaultAsync(r => r.ConfigTurnoId == configTurnoId && r.Fecha == hoy && r.Activo, ct);
        if (existente != null) return await GetRelevoDetalleAsync(existente.Id, ct);
        return await CrearRelevoAsync(new CrearRelevoRequest { ConfigTurnoId = configTurnoId, Fecha = hoy }, ct);
    }

    public async Task<RelevoActivoGuardiaResponse> ObtenerRelevoActivoParaGuardiaAsync(int perfilId, CancellationToken ct = default)
    {
        var perfil = await _context.Perfiles.FirstOrDefaultAsync(p => p.Id == perfilId && p.Activo, ct)
            ?? throw new KeyNotFoundException("Perfil no encontrado.");

        var ahora = _dateTimeProvider.NowLocal;
        var horaActual = TimeOnly.FromDateTime(ahora);
        var fecha = DateOnly.FromDateTime(ahora);

        // Obtener configuración de modo
        var config = await _context.ConfiguracionApp.AsNoTracking().FirstAsync(c => c.Id == 1, ct);
        var turnosActivos = await _context.ConfigTurnos.Where(t => t.Activo).ToListAsync(ct);

        // Determinar turno activo según el modo (usando horas de prueba si corresponde)
        var turnoActivo = turnosActivos.FirstOrDefault(t =>
        {
            if (config.ModoActivo == "Prueba")
            {
                var salInicio = t.HoraInicioSalientePrueba ?? t.HoraInicioSaliente;
                var salFin = t.HoraFinSalientePrueba ?? t.HoraFinSaliente;
                var entInicio = t.HoraInicioEntrantePrueba ?? t.HoraInicioEntrante;
                var entFin = t.HoraFinEntrantePrueba ?? t.HoraFinEntrante;
                return (horaActual >= salInicio && horaActual <= salFin) ||
                       (horaActual >= entInicio && horaActual <= entFin);
            }
            else
            {
                return (horaActual >= t.HoraInicioSaliente && horaActual <= t.HoraFinSaliente) ||
                       (horaActual >= t.HoraInicioEntrante && horaActual <= t.HoraFinEntrante);
            }
        });

        if (turnoActivo == null)
            throw new InvalidOperationException($"La hora {horaActual:HH:mm} no coincide con ninguna ventana de relevo (modo {config.ModoActivo}).");

        // Obtener asignación vigente del perfil para este turno
        var asignacion = await _context.AsignacionesBase
            .FirstOrDefaultAsync(a => a.ConfigTurnoId == turnoActivo.Id && a.PerfilId == perfilId && a.Activo
                && a.FechaVigenciaDesde <= fecha && (a.FechaVigenciaHasta == null || a.FechaVigenciaHasta >= fecha), ct);

        if (asignacion == null)
            throw new InvalidOperationException($"El guardia {perfil.NombreCompleto} no tiene asignación vigente para el turno {turnoActivo.Nombre}.");

        string rol = asignacion.Rol;

        // Determinar la ventana horaria según el modo y el rol
        (TimeOnly Inicio, TimeOnly Fin) ventana;
        if (config.ModoActivo == "Prueba")
        {
            if (rol == "Saliente")
                ventana = (turnoActivo.HoraInicioSalientePrueba ?? turnoActivo.HoraInicioSaliente,
                           turnoActivo.HoraFinSalientePrueba ?? turnoActivo.HoraFinSaliente);
            else
                ventana = (turnoActivo.HoraInicioEntrantePrueba ?? turnoActivo.HoraInicioEntrante,
                           turnoActivo.HoraFinEntrantePrueba ?? turnoActivo.HoraFinEntrante);
        }
        else
        {
            if (rol == "Saliente")
                ventana = (turnoActivo.HoraInicioSaliente, turnoActivo.HoraFinSaliente);
            else
                ventana = (turnoActivo.HoraInicioEntrante, turnoActivo.HoraFinEntrante);
        }

        bool dentroVentana = horaActual >= ventana.Inicio && horaActual <= ventana.Fin;

        var relevo = await AsegurarRelevoHoyAsync(turnoActivo.Id, ct);
        var participante = await AsegurarOParticipanteAsync(relevo.Id, perfilId, rol, ct);
        var relevoHoy = await GetRelevoHoyAsync(turnoActivo.Id, ct);

        return new RelevoActivoGuardiaResponse
        {
            Relevo = relevoHoy!,
            ParticipanteId = participante.Id,
            Rol = rol,
            EstadoParticipante = participante.Estado,
            VentanaInicio = ventana.Inicio,
            VentanaFin = ventana.Fin,
            EstaDentroVentana = dentroVentana,
            PuedeIniciar = participante.Estado == EstadoParticipante.Pendiente && dentroVentana,
            PuedeCerrar = participante.Estado == EstadoParticipante.EnCurso
        };
    }

    // --- Participante ---
    public async Task<ParticipanteResponse> GetParticipanteDetalleAsync(int id, CancellationToken ct = default)
    {
        var participante = await _context.Participantes.AsNoTracking()
            .Include(p => p.Perfil).Include(p => p.Respuestas).ThenInclude(r => r.Punto)
            .FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Participante {id} no encontrado.");
        return MapToParticipanteResponse(participante);
    }

    public async Task<IReadOnlyList<ParticipanteResponse>> GetParticipantesPorRelevoAsync(int relevoId, CancellationToken ct = default)
    {
        var participantes = await _context.Participantes.AsNoTracking()
            .Include(p => p.Perfil).Include(p => p.Respuestas).ThenInclude(r => r.Punto)
            .Where(p => p.RelevoId == relevoId && p.Activo).ToListAsync(ct);
        return participantes.Select(MapToParticipanteResponse).ToList();
    }

    public async Task<ParticipanteResponse> AsignarParticipanteAsync(AsignarParticipanteRequest request, CancellationToken ct = default)
    {
        if (await _context.Participantes.AnyAsync(p => p.RelevoId == request.RelevoId && p.Rol == request.Rol && p.Activo, ct))
            throw new InvalidOperationException($"Ya existe un participante con rol '{request.Rol}' para este relevo.");
        var participante = new Participante
        {
            RelevoId = request.RelevoId,
            PerfilId = request.PerfilId,
            Rol = request.Rol,
            Estado = "Pendiente",
            Activo = true
        };
        _context.Participantes.Add(participante);
        await _context.SaveChangesAsync(ct);
        return await GetParticipanteDetalleAsync(participante.Id, ct);
    }

    public async Task<ParticipanteResponse> IniciarParticipanteAsync(int id, IniciarParticipanteRequest request, CancellationToken ct = default)
    {
        var participante = await _context.Participantes
            .Include(p => p.Relevo)
                .ThenInclude(r => r.ConfigTurno)
            .FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Participante {id} no encontrado.");

        if (participante.Estado != "Pendiente")
            throw new InvalidOperationException($"El participante ya está en estado {participante.Estado}.");

        var turno = participante.Relevo.ConfigTurno;
        var ahora = _dateTimeProvider.NowLocal;
        var horaActual = TimeOnly.FromDateTime(ahora);

        // ✅ Tupla con nombre
        (TimeOnly Inicio, TimeOnly Fin) ventana = participante.Rol == "Saliente"
            ? (turno.HoraInicioSaliente, turno.HoraFinSaliente)
            : (turno.HoraInicioEntrante, turno.HoraFinEntrante);

        if (horaActual < ventana.Inicio || horaActual > ventana.Fin)
            throw new InvalidOperationException($"No estás dentro de la ventana horaria ({ventana.Inicio} - {ventana.Fin} hora local).");

        participante.Estado = "EnCurso";
        participante.FechaInicio = ahora;
        participante.Observaciones = request.Observaciones;

        await _context.SaveChangesAsync(ct);
        await SincronizarEstadoRelevoAsync(participante.RelevoId, ct);

        return await GetParticipanteDetalleAsync(id, ct);
    }

    public async Task<ParticipanteResponse> CerrarParticipanteAsync(int id, CerrarParticipanteRequest request, CancellationToken ct = default)
    {
        var participante = await _context.Participantes.Include(p => p.Relevo).ThenInclude(r => r.ConfigTurno)
            .FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Participante {id} no encontrado.");
        if (participante.Estado != "EnCurso")
            throw new InvalidOperationException($"No se puede cerrar un participante en estado {participante.Estado}.");
        var turno = participante.Relevo.ConfigTurno;
        var ahora = _dateTimeProvider.NowLocal;
        var horaActual = TimeOnly.FromDateTime(ahora);
        var ventanaFin = participante.Rol == "Saliente" ? turno.HoraFinSaliente : turno.HoraFinEntrante;
        if (horaActual > ventanaFin)
            throw new InvalidOperationException($"La ventana para cerrar el turno terminó a las {ventanaFin} hora local.");

        // ✅ Usar _checklistService directamente
        await _checklistService.GuardarRespuestasBatchAsync(id, new GuardarRespuestasBatchRequest { Respuestas = request.Respuestas }, ct);

        participante.Estado = "Completado";
        participante.FechaFin = ahora;
        participante.FirmaBase64 = request.FirmaBase64;
        participante.Observaciones = request.Observaciones;
        await _context.SaveChangesAsync(ct);
        if (participante.Rol == "Entrante")
            await _checklistService.GenerarIncidenciasPorDiscrepanciasAsync(participante.RelevoId, ct);
        await SincronizarEstadoRelevoAsync(participante.RelevoId, ct);
        return await GetParticipanteDetalleAsync(id, ct);
    }

    public async Task ExpirarParticipanteAsync(int id, CancellationToken ct = default)
    {
        var participante = await _context.Participantes.FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct);
        if (participante == null || (participante.Estado != "Pendiente" && participante.Estado != "EnCurso")) return;
        participante.Estado = "Expirado";
        participante.FechaFin = _dateTimeProvider.NowLocal;
        await _context.SaveChangesAsync(ct);
        await SincronizarEstadoRelevoAsync(participante.RelevoId, ct);
    }

    public async Task<ParticipanteResponse> AsegurarOParticipanteAsync(int relevoId, int perfilId, string rol, CancellationToken ct = default)
    {
        var existente = await _context.Participantes.FirstOrDefaultAsync(p => p.RelevoId == relevoId && p.PerfilId == perfilId && p.Rol == rol && p.Activo, ct);
        if (existente != null) return await GetParticipanteDetalleAsync(existente.Id, ct);
        return await AsignarParticipanteAsync(new AsignarParticipanteRequest { RelevoId = relevoId, PerfilId = perfilId, Rol = rol }, ct);
    }

    // --- Mapeos privados ---
    private RelevoDetalleResponse MapToDetalleResponse(Relevo r)
    {
        return new RelevoDetalleResponse
        {
            Id = r.Id,
            ConfigTurnoId = r.ConfigTurnoId,
            NombreTurno = r.ConfigTurno?.Nombre ?? "",
            Fecha = r.Fecha,
            Estado = r.Estado,
            Saliente = r.Participantes.FirstOrDefault(p => p.Rol == "Saliente") is Participante s ? MapToParticipanteResponse(s) : null,
            Entrante = r.Participantes.FirstOrDefault(p => p.Rol == "Entrante") is Participante e ? MapToParticipanteResponse(e) : null,
            Incidencias = r.Incidencias?.Where(i => i.Activo).Select(MapIncidenciaResponse).ToList() ?? new(),
            Activo = r.Activo,
            FechaCreacion = r.FechaCreacion,
            CreadoPor = r.CreadoPor,
            FechaModificacion = r.FechaModificacion,
            ModificadoPor = r.ModificadoPor
        };
    }

    private ParticipanteResponse MapToParticipanteResponse(Participante p)
    {
        return new ParticipanteResponse
        {
            Id = p.Id,
            RelevoId = p.RelevoId,
            PerfilId = p.PerfilId,
            NombreGuardia = p.Perfil?.NombreCompleto ?? "",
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
            Respuestas = p.Respuestas?.Select(r => new ChecklistRespuestaResponse
            {
                Id = r.Id,
                ParticipanteId = r.ParticipanteId,
                PuntoId = r.PuntoId,
                NombrePunto = r.Punto?.Nombre ?? "",
                CategoriaPunto = r.Punto?.Categoria ?? "",
                Respuesta = r.Respuesta,
                Comentario = r.Comentario,
                FechaRespuesta = r.FechaRespuesta
            }).ToList() ?? new()
        };
    }

    private IncidenciaResponse MapIncidenciaResponse(Incidencia i)
    {
        return new IncidenciaResponse
        {
            Id = i.Id,
            RelevoId = i.RelevoId,
            FechaRelevo = i.Relevo?.Fecha ?? DateOnly.MinValue,
            PuntoId = i.PuntoId,
            NombrePunto = i.Punto?.Nombre ?? "",
            CategoriaPunto = i.Punto?.Categoria ?? "",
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
}