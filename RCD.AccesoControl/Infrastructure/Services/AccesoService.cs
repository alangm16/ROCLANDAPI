using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using RCD.AccesoControl.Infrastructure.Data;
using RCD.AccesoControl.Application.DTOs;
using RCD.AccesoControl.Domain.Models.Entities;
using RCD.AccesoControl.Application.Interfaces;
using RCD.AccesoControl.Infrastructure.Hubs;
using Microsoft.Extensions.Logging;
using MediatR;
using RCD.Shared.Infrastructure.Notifications;

namespace RCD.AccesoControl.Infrastructure.Services;

public class AccesoService : IAccesoService
{
    private readonly AccesoControlWebDbContext _db;
    private readonly IHubContext<AccesoControlHub> _hub;
    private readonly ILogger<AccesoService> _logger;
    private readonly IFcmService _fcm;
    private static readonly TimeSpan _offsetMexico = TimeSpan.FromHours(-6);
    private readonly IPublisher _publisher;
    private readonly IPerfilFcmTokenProvider _tokenProvider;

    public AccesoService(
        AccesoControlWebDbContext db,
        IHubContext<AccesoControlHub> hub,
        ILogger<AccesoService> logger,
        IFcmService fcm, IPublisher publisher, IPerfilFcmTokenProvider tokenProvider)
    {
        _db = db;
        _hub = hub;
        _logger = logger;
        _fcm = fcm;
        _tokenProvider = tokenProvider;
        _publisher = publisher;
    }

    public async Task<PersonaBusquedaResponse?> BuscarPersonaAsync(string numId)
    {
        var persona = await _db.Personas
            .Include(p => p.TipoIdentificacion)
            .FirstOrDefaultAsync(p => p.Activo && p.NumeroIdentificacion == numId);

        if (persona is null) return null;

        return new PersonaBusquedaResponse
        {
            Id = persona.Id,
            Nombre = persona.Nombre,
            TipoId = persona.TipoIdentificacion?.Nombre ?? string.Empty,
            TipoIdentificacionId = persona.TipoIdentificacionId,
            NumeroIdentificacion = persona.NumeroIdentificacion,
            Empresa = persona.Empresa,
            Telefono = persona.Telefono,
            Email = persona.Email,
            TotalVisitas = persona.TotalVisitas,
            FechaUltimaVisita = persona.FechaUltimaVisita,
        };
    }

    public async Task<VisitanteResponse> RegistrarVisitanteAsync(
        CrearVisitanteRequest req, int perfilEntradaId, string ip) // ── FIX: parámetro perfilEntradaId
    {
        var persona = await ObtenerOCrearPersonaAsync(
            req.TipoIdentificacionId,
            req.NumeroIdentificacion,
            req.Nombre,
            null,
            req.Telefono,
            req.Email);

        var registro = new RegistroVisitante
        {
            PersonaId = persona.Id,
            AreaId = req.AreaId,
            MotivoId = req.MotivoId,
            FechaEntrada = DateTime.UtcNow,
            PerfilEntradaId = perfilEntradaId, // ── FIX: Usar perfilEntradaId en lugar de GuardiaEntradaId = 1
            EstadoAcceso = "Pendiente",
            ConsentimientoFirmado = req.ConsentimientoFirmado,
            Observaciones = req.Observaciones,
            IPSolicitud = ip,
            FechaCreacion = DateTime.UtcNow,
        };

        _db.RegistrosVisitantes.Add(registro);
        await _db.SaveChangesAsync(); // Guardamos primero para obtener registro.Id

        var solicitud = new SolicitudPendiente
        {
            TipoRegistro = "Visitante",
            RegistroId = registro.Id,
            PersonaId = persona.Id,
            FechaSolicitud = DateTime.UtcNow,
            Estado = "Pendiente",
            PerfilId = perfilEntradaId // ── FIX: Asignamos el perfil a la solicitud
        };
        _db.SolicitudesPendientes.Add(solicitud);
        await _db.SaveChangesAsync();

        await ActualizarContadorAsync(persona.Id);

        var area = await _db.Areas.FindAsync(req.AreaId);
        var motivo = await _db.MotivosVisita.FindAsync(req.MotivoId);

        await _hub.Clients.All.SendAsync("NuevaSolicitud", new NuevaSolicitudEvent(
            SolicitudId: solicitud.Id,
            RegistroId: registro.Id,
            TipoRegistro: "Visitante",
            NombrePersona: persona.Nombre,
            Empresa: persona.Empresa,
            NumeroIdentificacion: persona.NumeroIdentificacion,
            TipoID: persona.TipoIdentificacion?.Nombre ?? "",
            Motivo: motivo?.Nombre ?? "",
            Area: area?.Nombre ?? "",
            FechaSolicitud: registro.FechaEntrada
        ));

        await EnviarPushAGuardiasAsync(
            titulo: "Nueva solicitud — Visitante",
            cuerpo: $"{persona.Nombre} · {motivo?.Nombre}",
            solicitudId: solicitud.Id,
            tipoRegistro: "Visitante");

        _logger.LogInformation(
            "Visitante registrado: PersonaId={PersonaId}, RegistroId={RegistroId}",
            persona.Id, registro.Id);

        await _publisher.Publish(new RCD.Shared.Kernel.Events.VisitanteRegistradoEvent(
            registro.Id,
            persona.Nombre,
            motivo?.Nombre ?? "Sin motivo",
            DateTime.UtcNow
        ));

        return new VisitanteResponse(
            registro.Id, persona.Id, persona.Nombre,
            area!.Nombre, motivo!.Nombre, registro.EstadoAcceso, registro.FechaEntrada,
            persona.TotalVisitas > 0,
            persona.TotalVisitas);
    }

    public async Task<ProveedorResponse> RegistrarProveedorAsync(
        CrearProveedorRequest req, int perfilEntradaId, string ip) // ── FIX: parámetro perfilEntradaId
    {
        var persona = await ObtenerOCrearPersonaAsync(
            req.TipoIdentificacionId,
            req.NumeroIdentificacion,
            req.Nombre,
            req.Empresa,
            req.Telefono,
            req.Email);

        var registro = new RegistroProveedor
        {
            PersonaId = persona.Id,
            MotivoId = req.MotivoId,
            FechaEntrada = DateTime.UtcNow,
            UnidadPlacas = req.UnidadPlacas,
            FacturaRemision = req.FacturaRemision,
            PerfilEntradaId = perfilEntradaId, // ── FIX: Usar perfilEntradaId
            EstadoAcceso = "Pendiente",
            ConsentimientoFirmado = req.ConsentimientoFirmado,
            Observaciones = req.Observaciones,
            IPSolicitud = ip,
            FechaCreacion = DateTime.UtcNow,
        };

        _db.RegistrosProveedores.Add(registro);
        await _db.SaveChangesAsync();

        var solicitud = new SolicitudPendiente
        {
            TipoRegistro = "Proveedor",
            RegistroId = registro.Id,
            PersonaId = persona.Id,
            FechaSolicitud = DateTime.UtcNow,
            Estado = "Pendiente",
            PerfilId = perfilEntradaId // ── FIX: Asignamos el perfil
        };
        _db.SolicitudesPendientes.Add(solicitud);
        await _db.SaveChangesAsync();

        await ActualizarContadorAsync(persona.Id);

        var motivo = await _db.MotivosVisita.FindAsync(req.MotivoId);

        await _hub.Clients.All.SendAsync("NuevaSolicitud", new NuevaSolicitudEvent(
            SolicitudId: solicitud.Id,
            RegistroId: registro.Id,
            TipoRegistro: "Proveedor",
            NombrePersona: persona.Nombre,
            Empresa: persona.Empresa,
            NumeroIdentificacion: persona.NumeroIdentificacion,
            TipoID: persona.TipoIdentificacion?.Nombre ?? "",
            Motivo: motivo?.Nombre ?? "",
            Area: null,
            FechaSolicitud: registro.FechaEntrada
        ));

        await EnviarPushAGuardiasAsync(
            titulo: "Nueva solicitud — Proveedor",
            cuerpo: $"{persona.Nombre} · {persona.Empresa}",
            solicitudId: solicitud.Id,
            tipoRegistro: "Proveedor");

        _logger.LogInformation(
            "Proveedor registrado: PersonaId={PersonaId}, RegistroId={RegistroId}",
            persona.Id, registro.Id);

        return new ProveedorResponse(
            registro.Id, persona.Id, persona.Nombre,
            persona.Empresa ?? "", motivo!.Nombre, registro.EstadoAcceso, registro.FechaEntrada,
            persona.TotalVisitas > 0,
            persona.TotalVisitas);
    }

    public async Task<IEnumerable<SolicitudPendienteResponse>> ObtenerSolicitudesPendientesAsync()
    {
        // Se mantiene igual (Solo lecturas)
        var solicitudes = await _db.SolicitudesPendientes
            .Include(s => s.Persona).ThenInclude(p => p.TipoIdentificacion)
            .Where(s => s.Estado == "Pendiente")
            .ToListAsync();

        var respuestas = new List<SolicitudPendienteResponse>();

        foreach (var s in solicitudes)
        {
            string motivo = "";
            string area = "";
            string? placas = null;

            if (s.TipoRegistro == "Visitante")
            {
                var reg = await _db.RegistrosVisitantes
                    .Include(r => r.Motivo)
                    .Include(r => r.Area)
                    .FirstOrDefaultAsync(r => r.Id == s.RegistroId);

                motivo = reg?.Motivo?.Nombre ?? "";
                area = reg?.Area?.Nombre ?? "";
            }
            else if (s.TipoRegistro == "Proveedor")
            {
                var reg = await _db.RegistrosProveedores
                    .Include(r => r.Motivo)
                    .FirstOrDefaultAsync(r => r.Id == s.RegistroId);

                motivo = reg?.Motivo?.Nombre ?? "";
                placas = reg?.UnidadPlacas;
            }

            respuestas.Add(new SolicitudPendienteResponse(
                SolicitudId: s.Id,
                RegistroId: s.RegistroId,
                TipoRegistro: s.TipoRegistro,
                PersonaId: s.PersonaId,
                NombrePersona: s.Persona.Nombre,
                Empresa: s.Persona.Empresa,
                NumeroIdentificacion: s.Persona.NumeroIdentificacion,
                TipoID: s.Persona.TipoIdentificacion?.Nombre ?? "",
                Motivo: motivo,
                Area: area,
                FechaSolicitud: s.FechaSolicitud,
                Placas: placas
            ));
        }

        return respuestas.OrderBy(r => r.FechaSolicitud);
    }

    public async Task<SolicitudPendienteResponse?> ObtenerSolicitudPorIdAsync(int solicitudId)
    {
        // Se mantiene igual
        var s = await _db.SolicitudesPendientes
            .Include(x => x.Persona).ThenInclude(p => p.TipoIdentificacion)
            .FirstOrDefaultAsync(x => x.Id == solicitudId && x.Estado == "Pendiente");

        if (s == null) return null;

        string motivo = "";
        string area = "";
        string? placas = null;

        if (s.TipoRegistro == "Visitante")
        {
            var reg = await _db.RegistrosVisitantes
                .Include(r => r.Motivo)
                .Include(r => r.Area)
                .FirstOrDefaultAsync(r => r.Id == s.RegistroId);

            motivo = reg?.Motivo?.Nombre ?? "";
            area = reg?.Area?.Nombre ?? "";
        }
        else if (s.TipoRegistro == "Proveedor")
        {
            var reg = await _db.RegistrosProveedores
                .Include(r => r.Motivo)
                .FirstOrDefaultAsync(r => r.Id == s.RegistroId);

            motivo = reg?.Motivo?.Nombre ?? "";
            placas = reg?.UnidadPlacas;
        }

        return new SolicitudPendienteResponse(
            SolicitudId: s.Id,
            RegistroId: s.RegistroId,
            TipoRegistro: s.TipoRegistro,
            PersonaId: s.PersonaId,
            NombrePersona: s.Persona?.Nombre ?? "",
            Empresa: s.Persona?.Empresa,
            NumeroIdentificacion: s.Persona?.NumeroIdentificacion ?? "",
            TipoID: s.Persona?.TipoIdentificacion?.Nombre ?? "",
            Motivo: motivo,
            Area: area,
            FechaSolicitud: s.FechaSolicitud,
            Placas: placas
        );
    }

    public async Task<IEnumerable<AccesoActivoResponse>> ObtenerAccesosActivosAsync()
    {
        // Se mantiene igual
        var respuestas = new List<AccesoActivoResponse>();
        var ahoraServidor = DateTime.UtcNow;

        var visitantes = await _db.RegistrosVisitantes
            .Include(r => r.Persona)
            .Include(r => r.Area)
            .Include(r => r.Gafete)
            .Where(r => r.EstadoAcceso == "Aprobado" && r.FechaSalida == null)
            .ToListAsync();

        respuestas.AddRange(visitantes.Select(v => new AccesoActivoResponse(
            RegistroId: v.Id,
            TipoRegistro: "Visitante",
            NombrePersona: v.Persona.Nombre,
            Empresa: v.Persona.Empresa,
            NumeroGafete: v.Gafete?.Codigo ?? "",
            FechaEntrada: v.FechaEntrada,
            Area: v.Area.Nombre,
            MinutosLlevaDentro: (ahoraServidor - v.FechaEntrada).TotalMinutes
        )));

        var proveedores = await _db.RegistrosProveedores
            .Include(r => r.Persona)
            .Include(r => r.Gafete)
             .Where(r => r.EstadoAcceso == "Aprobado" && r.FechaSalida == null)
             .ToListAsync();

        respuestas.AddRange(proveedores.Select(p => new AccesoActivoResponse(
            RegistroId: p.Id,
            TipoRegistro: "Proveedor",
            NombrePersona: p.Persona.Nombre,
            Empresa: p.Persona.Empresa,
            NumeroGafete: p.Gafete?.Codigo ?? "",
            FechaEntrada: p.FechaEntrada,
            Area: "N/A",
            MinutosLlevaDentro: (ahoraServidor - p.FechaEntrada).TotalMinutes
        )));

        return respuestas.OrderByDescending(r => r.FechaEntrada);
    }

    public async Task<IEnumerable<AccesoActivoResponse>> ObtenerAccesosActivosZonaAsync()
    {
        // Se mantiene igual
        var respuestas = new List<AccesoActivoResponse>();
        var ahoraServidor = DateTime.UtcNow;

        var visitantes = await _db.RegistrosVisitantes
            .Include(r => r.Persona)
            .Include(r => r.Area)
            .Include(r => r.Gafete)
            .Where(r => r.EstadoAcceso == "Aprobado" && r.FechaSalida == null)
            .ToListAsync();

        respuestas.AddRange(visitantes.Select(v => new AccesoActivoResponse(
            RegistroId: v.Id,
            TipoRegistro: "Visitante",
            NombrePersona: v.Persona.Nombre,
            Empresa: v.Persona.Empresa,
            NumeroGafete: v.Gafete?.Codigo ?? "",
            FechaEntrada: v.FechaEntrada.Add(_offsetMexico),
            Area: v.Area.Nombre,
            MinutosLlevaDentro: (ahoraServidor - v.FechaEntrada).TotalMinutes
        )));

        var proveedores = await _db.RegistrosProveedores
            .Include(r => r.Persona)
            .Include(r => r.Gafete)
             .Where(r => r.EstadoAcceso == "Aprobado" && r.FechaSalida == null)
             .ToListAsync();

        respuestas.AddRange(proveedores.Select(p => new AccesoActivoResponse(
            RegistroId: p.Id,
            TipoRegistro: "Proveedor",
            NombrePersona: p.Persona.Nombre,
            Empresa: p.Persona.Empresa,
            NumeroGafete: p.Gafete?.Codigo ?? "",
            FechaEntrada: p.FechaEntrada.Add(_offsetMexico),
            Area: "N/A",
            MinutosLlevaDentro: (ahoraServidor - p.FechaEntrada).TotalMinutes
        )));

        return respuestas.OrderByDescending(r => r.FechaEntrada);
    }

    public async Task<bool> AprobarSolicitudAsync(AprobarSolicitudRequest request, int perfilId) // ── FIX: parámetro perfilId
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            var solicitud = await _db.SolicitudesPendientes.FindAsync(request.SolicitudId);
            if (solicitud == null || solicitud.Estado != "Pendiente")
                return false;

            var gafete = await _db.Gafetes.FirstOrDefaultAsync(g =>
                g.Id == request.GafeteId && g.Activo && g.Estado == "Libre");

            if (gafete == null)
                throw new InvalidOperationException("El gafete seleccionado no está disponible.");

            solicitud.Estado = "Aprobado";
            solicitud.PerfilId = perfilId; // ── FIX: Usamos el PerfilId recibido

            if (solicitud.TipoRegistro == "Visitante")
            {
                var registro = await _db.RegistrosVisitantes.FindAsync(solicitud.RegistroId);
                if (registro != null)
                {
                    registro.EstadoAcceso = "Aprobado";
                    registro.PerfilEntradaId = perfilId; // ── FIX
                    registro.GafeteId = request.GafeteId;
                }
            }
            else if (solicitud.TipoRegistro == "Proveedor")
            {
                var registro = await _db.RegistrosProveedores.FindAsync(solicitud.RegistroId);
                if (registro != null)
                {
                    registro.EstadoAcceso = "Aprobado";
                    registro.PerfilEntradaId = perfilId; // ── FIX
                    registro.GafeteId = request.GafeteId;
                }
            }

            // Cambiar estado del gafete a "En uso"
            gafete.Estado = "En uso";
            gafete.FechaModificacion = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            var perfil = await _db.Perfiles.FindAsync(perfilId); // ── FIX: Buscamos en Perfiles

            await _hub.Clients.All.SendAsync("SolicitudResuelta", new SolicitudResueltaEvent(
                SolicitudId: request.SolicitudId,
                Estado: "Aprobado",
                NombreGuardia: perfil?.NombreCompleto ?? "" // ── FIX: Enviamos el NombreCompleto del perfil, manteniendo el nombre de la propiedad
            ));

            return true;
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error al aprobar solicitud {SolicitudId}", request.SolicitudId);
            return false;
        }
    }

    public async Task<bool> RechazarSolicitudAsync(RechazarSolicitudRequest request, int perfilId) // ── FIX: parámetro perfilId
    {
        var solicitud = await _db.SolicitudesPendientes.FindAsync(request.SolicitudId);
        if (solicitud == null || solicitud.Estado != "Pendiente") return false;

        solicitud.Estado = "Rechazado";
        solicitud.PerfilId = perfilId; // ── FIX

        if (solicitud.TipoRegistro == "Visitante")
        {
            var registro = await _db.RegistrosVisitantes.FindAsync(solicitud.RegistroId);
            if (registro != null)
            {
                registro.EstadoAcceso = "Rechazado";
                registro.PerfilEntradaId = perfilId; // ── FIX
                registro.Observaciones = string.IsNullOrEmpty(registro.Observaciones)
                    ? request.Motivo
                    : $"{registro.Observaciones} | Rechazo: {request.Motivo}";
            }
        }
        else if (solicitud.TipoRegistro == "Proveedor")
        {
            var registro = await _db.RegistrosProveedores.FindAsync(solicitud.RegistroId);
            if (registro != null)
            {
                registro.EstadoAcceso = "Rechazado";
                registro.PerfilEntradaId = perfilId; // ── FIX
                registro.Observaciones = string.IsNullOrEmpty(registro.Observaciones)
                    ? request.Motivo
                    : $"{registro.Observaciones} | Rechazo: {request.Motivo}";
            }
        }

        await _db.SaveChangesAsync();

        var perfil = await _db.Perfiles.FindAsync(perfilId); // ── FIX: Buscamos en Perfiles

        await _hub.Clients.All.SendAsync("SolicitudResuelta", new SolicitudResueltaEvent(
            SolicitudId: request.SolicitudId,
            Estado: "Rechazado",
            NombreGuardia: perfil?.NombreCompleto ?? "" // ── FIX
        ));

        return true;
    }

    public async Task<bool> MarcarSalidaAsync(MarcarSalidaRequest request, int perfilSalidaId) // ── FIX: parámetro perfilSalidaId
    {
        if (request.TipoRegistro == "Visitante")
        {
            var registro = await _db.RegistrosVisitantes.FindAsync(request.RegistroId);
            if (registro == null || registro.FechaSalida != null) return false;

            registro.FechaSalida = DateTime.UtcNow;
            registro.PerfilSalidaId = perfilSalidaId; // ── FIX
        }
        else if (request.TipoRegistro == "Proveedor")
        {
            var registro = await _db.RegistrosProveedores.FindAsync(request.RegistroId);
            if (registro == null || registro.FechaSalida != null) return false;

            registro.FechaSalida = DateTime.UtcNow;
            registro.PerfilSalidaId = perfilSalidaId; // ── FIX
        }
        else
        {
            return false;
        }

        await _db.SaveChangesAsync();
        await _hub.Clients.All.SendAsync("SalidaRegistrada", request.RegistroId);
        return true;
    }

    //public async Task<bool> GuardarFcmTokenAsync(int perfilId, string fcmToken) // ── FIX
    //{
    //    var perfil = await _db.Perfiles.FindAsync(perfilId);
    //    if (perfil is null) return false;

    //    perfil.FcmToken = fcmToken;
    //    await _db.SaveChangesAsync();
    //    return true;
    //}

    private async Task ActualizarContadorAsync(int personaId)
    {
        var persona = await _db.Personas.FindAsync(personaId);
        if (persona is null) return;
        persona.TotalVisitas++;
        persona.FechaUltimaVisita = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    private async Task EnviarPushAGuardiasAsync(
    string titulo, string cuerpo, int solicitudId, string tipoRegistro)
    {
        // Obtener los SuperAdminUsuarioIds de todos los perfiles activos en este proyecto
        var superAdminIds = await _db.Perfiles
            .Where(p => p.Activo)
            .Select(p => p.SuperAdminUsuarioId)
            .ToListAsync();

        // Obtener sus FCM tokens desde SuperAdmin via la interfaz
        var tokens = await _tokenProvider.ObtenerTokensActivosAsync(superAdminIds);

        foreach (var token in tokens)
        {
            await _fcm.EnviarAsync(token, titulo, cuerpo, new Dictionary<string, string>
        {
            { "solicitudId", solicitudId.ToString() },
            { "tipoRegistro", tipoRegistro }
        });
        }
    }

    private async Task<Persona> ObtenerOCrearPersonaAsync(
        int tipoIdId, string numId, string nombre,
        string? empresa, string? telefono, string? email)
    {
        var persona = await _db.Personas
            .Include(p => p.TipoIdentificacion)
            .FirstOrDefaultAsync(p => p.NumeroIdentificacion == numId && p.Activo);

        if (persona is not null)
        {
            persona.Nombre = nombre;
            persona.Empresa = empresa ?? persona.Empresa;
            persona.Telefono = telefono ?? persona.Telefono;
            persona.Email = email ?? persona.Email;
            await _db.SaveChangesAsync();
            return persona;
        }

        persona = new Persona
        {
            TipoIdentificacionId = tipoIdId,
            NumeroIdentificacion = numId,
            Nombre = nombre,
            Empresa = empresa,
            Telefono = telefono,
            Email = email,
            Activo = true,
            FechaRegistro = DateTime.UtcNow,
        };
        _db.Personas.Add(persona);
        await _db.SaveChangesAsync();
        return persona;
    }

    public async Task<IEnumerable<GafeteDisponibleResponse>> ObtenerGafetesDisponiblesAsync()
    {
        return await _db.Gafetes
            .Where(g => g.Activo && g.Estado == "Libre")
            .Select(g => new GafeteDisponibleResponse(g.Id, g.Codigo))
            .ToListAsync();
    }
}