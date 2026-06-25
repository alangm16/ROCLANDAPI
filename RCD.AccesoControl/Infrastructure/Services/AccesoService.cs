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
        IFcmService fcm,
        IPublisher publisher,
        IPerfilFcmTokenProvider tokenProvider)
    {
        _db = db;
        _hub = hub;
        _logger = logger;
        _fcm = fcm;
        _publisher = publisher;
        _tokenProvider = tokenProvider;
    }

    // ──────────────────── BUSCAR PERSONA ──────────────────────────────

    public async Task<PersonaBusquedaResponse?> BuscarPersonaAsync(string numId)
    {
        var query = _db.Personas
            .Where(p => p.Activo && p.NumeroIdentificacion == numId)
            .Select(p => new PersonaBusquedaResponse
            {
                Id = p.Id,
                Nombre = p.Nombre,
                TipoId = p.TipoIdentificacion != null ? p.TipoIdentificacion.Nombre : "",
                TipoIdentificacionId = p.TipoIdentificacionId,
                NumeroIdentificacion = p.NumeroIdentificacion,
                Empresa = p.Empresa,
                Telefono = p.Telefono,
                Email = p.Email,
                TotalVisitas = p.TotalVisitas,
                FechaUltimaVisita = p.FechaUltimaVisita,
                TieneFoto = p.FotoINE != null && p.FotoINE.Length > 0
            });

        return await query.FirstOrDefaultAsync();
    }

    // ──────────────────── REGISTROS ────────────────────────────────────

    public async Task<VisitanteResponse> RegistrarVisitanteAsync(
        CrearVisitanteRequest req, int perfilEntradaId, string ip)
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
            PerfilEntradaId = perfilEntradaId,
            EstadoAcceso = "Pendiente",
            ConsentimientoFirmado = req.ConsentimientoFirmado,
            Observaciones = req.Observaciones,
            IPSolicitud = ip,
            FechaCreacion = DateTime.UtcNow,
        };

        _db.RegistrosVisitantes.Add(registro);
        await _db.SaveChangesAsync();

        var solicitud = new SolicitudPendiente
        {
            TipoRegistro = "Visitante",
            RegistroId = registro.Id,
            PersonaId = persona.Id,
            FechaSolicitud = DateTime.UtcNow,
            Estado = "Pendiente",
            PerfilId = perfilEntradaId
        };
        _db.SolicitudesPendientes.Add(solicitud);
        await _db.SaveChangesAsync();

        await ActualizarContadorAsync(persona.Id);

        var area = await _db.Areas.FindAsync(req.AreaId);
        var motivo = await _db.MotivosVisita.FindAsync(req.MotivoId);

        bool tieneFoto = persona.FotoINE != null && persona.FotoINE.Length > 0;

        await _hub.Clients.All.SendAsync("NuevaSolicitud", new NuevaSolicitudEvent(
            SolicitudId: solicitud.Id,
            RegistroId: registro.Id,
            PersonaId: persona.Id,
            TipoRegistro: "Visitante",
            NombrePersona: persona.Nombre,
            Empresa: persona.Empresa,
            NumeroIdentificacion: persona.NumeroIdentificacion,
            TipoID: persona.TipoIdentificacion?.Nombre ?? "",
            Motivo: motivo?.Nombre ?? "",
            Area: area?.Nombre ?? "",
            FechaSolicitud: registro.FechaEntrada,
            TieneFoto: tieneFoto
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
            persona.TotalVisitas,
            tieneFoto);
    }

    public async Task<ProveedorResponse> RegistrarProveedorAsync(
        CrearProveedorRequest req, int perfilEntradaId, string ip)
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
            PerfilEntradaId = perfilEntradaId,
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
            PerfilId = perfilEntradaId
        };
        _db.SolicitudesPendientes.Add(solicitud);
        await _db.SaveChangesAsync();

        await ActualizarContadorAsync(persona.Id);

        var motivo = await _db.MotivosVisita.FindAsync(req.MotivoId);

        bool tieneFoto = persona.FotoINE != null && persona.FotoINE.Length > 0;

        await _hub.Clients.All.SendAsync("NuevaSolicitud", new NuevaSolicitudEvent(
            SolicitudId: solicitud.Id,
            RegistroId: registro.Id,
            PersonaId: persona.Id,
            TipoRegistro: "Proveedor",
            NombrePersona: persona.Nombre,
            Empresa: persona.Empresa,
            NumeroIdentificacion: persona.NumeroIdentificacion,
            TipoID: persona.TipoIdentificacion?.Nombre ?? "",
            Motivo: motivo?.Nombre ?? "",
            Area: null,
            FechaSolicitud: registro.FechaEntrada,
            TieneFoto: tieneFoto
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
            persona.TotalVisitas,
            tieneFoto);
    }

    // ─── NUEVO: REGISTRO DE COLABORADOR ────────────────────────────────

    public async Task<ColaboradorResponse> RegistrarColaboradorAsync(
        CrearColaboradorRequest req, int perfilEntradaId, string ip)
    {
        // 1. Obtener o crear persona (sin empresa, porque la empresa contratista va en el registro)
        var persona = await ObtenerOCrearPersonaAsync(
            req.TipoIdentificacionId,
            req.NumeroIdentificacion,
            req.Nombre,
            null,               // Empresa se queda en null (la empresa contratista está en el registro)
            req.Telefono,
            req.Email);

        // 2. Crear registro de colaborador
        var registro = new RegistroColaborador
        {
            PersonaId = persona.Id,
            MotivoId = req.MotivoId,
            EmpresaContratista = req.EmpresaContratista,
            UnidadPlacas = req.UnidadPlacas,
            FechaEntrada = DateTime.UtcNow,
            PerfilEntradaId = perfilEntradaId,
            EstadoAcceso = "Pendiente",
            ConsentimientoFirmado = req.ConsentimientoFirmado,
            Observaciones = req.Observaciones,
            IPSolicitud = ip,
            FechaCreacion = DateTime.UtcNow,
        };

        _db.RegistrosColaboradores.Add(registro);
        await _db.SaveChangesAsync();

        // 3. Crear solicitud pendiente
        var solicitud = new SolicitudPendiente
        {
            TipoRegistro = "Colaborador",
            RegistroId = registro.Id,
            PersonaId = persona.Id,
            FechaSolicitud = DateTime.UtcNow,
            Estado = "Pendiente",
            PerfilId = perfilEntradaId
        };
        _db.SolicitudesPendientes.Add(solicitud);
        await _db.SaveChangesAsync();

        // 4. Actualizar contador de visitas de la persona
        await ActualizarContadorAsync(persona.Id);

        // 5. Obtener motivo para notificaciones
        var motivo = await _db.MotivosVisita.FindAsync(req.MotivoId);

        bool tieneFoto = persona.FotoINE != null && persona.FotoINE.Length > 0;

        // 6. Notificar por SignalR
        await _hub.Clients.All.SendAsync("NuevaSolicitud", new NuevaSolicitudEvent(
            SolicitudId: solicitud.Id,
            RegistroId: registro.Id,
            PersonaId: persona.Id,
            TipoRegistro: "Colaborador",
            NombrePersona: persona.Nombre,
            Empresa: req.EmpresaContratista,        // mostramos la contratista
            NumeroIdentificacion: persona.NumeroIdentificacion,
            TipoID: persona.TipoIdentificacion?.Nombre ?? "",
            Motivo: motivo?.Nombre ?? "",
            Area: null,                             // colaboradores no tienen área específica
            FechaSolicitud: registro.FechaEntrada,
            TieneFoto: tieneFoto
        ));

        // 7. Notificación push a guardias
        await EnviarPushAGuardiasAsync(
            titulo: "Nueva solicitud — Colaborador",
            cuerpo: $"{persona.Nombre} · {req.EmpresaContratista ?? "Sin contratista"}",
            solicitudId: solicitud.Id,
            tipoRegistro: "Colaborador");

        _logger.LogInformation(
            "Colaborador registrado: PersonaId={PersonaId}, RegistroId={RegistroId}",
            persona.Id, registro.Id);

        // 8. Publicar evento (opcional, si existe un evento para colaborador)
        // await _publisher.Publish(new ColaboradorRegistradoEvent(...));

        return new ColaboradorResponse(
            RegistroId: registro.Id,
            PersonaId: persona.Id,
            Nombre: persona.Nombre,
            EmpresaContratista: req.EmpresaContratista,
            Motivo: motivo?.Nombre ?? "",
            EstadoAcceso: registro.EstadoAcceso,
            FechaEntrada: registro.FechaEntrada,
            EsRecurrente: persona.TotalVisitas > 0,
            TotalVisitasPrevias: persona.TotalVisitas,
            TieneFoto: tieneFoto
        );
    }

    // ──────────────────── SOLICITUDES PENDIENTES ──────────────────────

    public async Task<IEnumerable<SolicitudPendienteResponse>> ObtenerSolicitudesPendientesAsync()
    {
        var solicitudes = await _db.SolicitudesPendientes
            .Where(s => s.Estado == "Pendiente")
            .Select(s => new
            {
                s.Id,
                s.TipoRegistro,
                s.RegistroId,
                s.PersonaId,
                s.FechaSolicitud,
                PersonaNombre = s.Persona.Nombre,
                PersonaEmpresa = s.Persona.Empresa,
                PersonaNumeroId = s.Persona.NumeroIdentificacion,
                TipoIdentificacionNombre = s.Persona.TipoIdentificacion != null
                                            ? s.Persona.TipoIdentificacion.Nombre : "",
                TieneFoto = s.Persona.FotoINE != null
            })
            .ToListAsync();

        var respuestas = new List<SolicitudPendienteResponse>();

        foreach (var s in solicitudes)
        {
            string motivo = "";
            string area = "";
            string? placas = null;
            string? empresaMostrar = s.PersonaEmpresa; // por defecto la de la persona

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
            else if (s.TipoRegistro == "Colaborador")
            {
                var reg = await _db.RegistrosColaboradores
                    .Include(r => r.Motivo)
                    .FirstOrDefaultAsync(r => r.Id == s.RegistroId);

                motivo = reg?.Motivo?.Nombre ?? "";
                placas = reg?.UnidadPlacas;
                // Para colaboradores mostramos la empresa contratista en lugar de la de la persona
                empresaMostrar = reg?.EmpresaContratista ?? s.PersonaEmpresa;
            }

            respuestas.Add(new SolicitudPendienteResponse(
                SolicitudId: s.Id,
                RegistroId: s.RegistroId,
                TipoRegistro: s.TipoRegistro,
                PersonaId: s.PersonaId,
                NombrePersona: s.PersonaNombre,
                Empresa: empresaMostrar,
                NumeroIdentificacion: s.PersonaNumeroId,
                TipoID: s.TipoIdentificacionNombre,
                Motivo: motivo,
                Area: area,
                FechaSolicitud: s.FechaSolicitud,
                Placas: placas,
                TieneFoto: s.TieneFoto
            ));
        }

        return respuestas.OrderBy(r => r.FechaSolicitud);
    }

    public async Task<SolicitudPendienteResponse?> ObtenerSolicitudPorIdAsync(int solicitudId)
    {
        var solicitud = await _db.SolicitudesPendientes
            .Where(s => s.Id == solicitudId && s.Estado == "Pendiente")
            .Select(s => new
            {
                s.Id,
                s.TipoRegistro,
                s.RegistroId,
                s.PersonaId,
                s.FechaSolicitud,
                PersonaNombre = s.Persona.Nombre,
                PersonaEmpresa = s.Persona.Empresa,
                PersonaNumeroId = s.Persona.NumeroIdentificacion,
                TipoIdentificacionNombre = s.Persona.TipoIdentificacion != null
                                            ? s.Persona.TipoIdentificacion.Nombre : "",
                TieneFoto = s.Persona.FotoINE != null
            })
            .FirstOrDefaultAsync();

        if (solicitud == null) return null;

        string motivo = "";
        string area = "";
        string? placas = null;
        string? empresaMostrar = solicitud.PersonaEmpresa;

        if (solicitud.TipoRegistro == "Visitante")
        {
            var reg = await _db.RegistrosVisitantes
                .Include(r => r.Motivo)
                .Include(r => r.Area)
                .FirstOrDefaultAsync(r => r.Id == solicitud.RegistroId);

            motivo = reg?.Motivo?.Nombre ?? "";
            area = reg?.Area?.Nombre ?? "";
        }
        else if (solicitud.TipoRegistro == "Proveedor")
        {
            var reg = await _db.RegistrosProveedores
                .Include(r => r.Motivo)
                .FirstOrDefaultAsync(r => r.Id == solicitud.RegistroId);

            motivo = reg?.Motivo?.Nombre ?? "";
            placas = reg?.UnidadPlacas;
        }
        else if (solicitud.TipoRegistro == "Colaborador")
        {
            var reg = await _db.RegistrosColaboradores
                .Include(r => r.Motivo)
                .FirstOrDefaultAsync(r => r.Id == solicitud.RegistroId);

            motivo = reg?.Motivo?.Nombre ?? "";
            placas = reg?.UnidadPlacas;
            empresaMostrar = reg?.EmpresaContratista ?? solicitud.PersonaEmpresa;
        }

        return new SolicitudPendienteResponse(
            SolicitudId: solicitud.Id,
            RegistroId: solicitud.RegistroId,
            TipoRegistro: solicitud.TipoRegistro,
            PersonaId: solicitud.PersonaId,
            NombrePersona: solicitud.PersonaNombre,
            Empresa: empresaMostrar,
            NumeroIdentificacion: solicitud.PersonaNumeroId,
            TipoID: solicitud.TipoIdentificacionNombre,
            Motivo: motivo,
            Area: area,
            FechaSolicitud: solicitud.FechaSolicitud,
            Placas: placas,
            TieneFoto: solicitud.TieneFoto
        );
    }

    // ──────────────────── ACCESOS ACTIVOS ─────────────────────────────

    public async Task<IEnumerable<AccesosActivosResponse>> ObtenerAccesosActivosAsync()
    {
        var respuestas = new List<AccesosActivosResponse>();
        var ahoraServidor = DateTime.UtcNow;

        // Visitantes
        var visitantes = await _db.RegistrosVisitantes
            .Include(r => r.Persona)
            .Include(r => r.Area)
            .Include(r => r.Gafete)
            .Where(r => r.EstadoAcceso == "Aprobado" && r.FechaSalida == null)
            .ToListAsync();

        respuestas.AddRange(visitantes.Select(v => new AccesosActivosResponse(
            RegistroId: v.Id,
            TipoRegistro: "Visitante",
            NombrePersona: v.Persona.Nombre,
            Empresa: v.Persona.Empresa,
            NumeroGafete: v.Gafete?.Codigo ?? "",
            FechaEntrada: v.FechaEntrada,
            Area: v.Area.Nombre,
            MinutosLlevaDentro: (ahoraServidor - v.FechaEntrada).TotalMinutes
        )));

        // Proveedores
        var proveedores = await _db.RegistrosProveedores
            .Include(r => r.Persona)
            .Include(r => r.Gafete)
            .Where(r => r.EstadoAcceso == "Aprobado" && r.FechaSalida == null)
            .ToListAsync();

        respuestas.AddRange(proveedores.Select(p => new AccesosActivosResponse(
            RegistroId: p.Id,
            TipoRegistro: "Proveedor",
            NombrePersona: p.Persona.Nombre,
            Empresa: p.Persona.Empresa,
            NumeroGafete: p.Gafete?.Codigo ?? "",
            FechaEntrada: p.FechaEntrada,
            Area: "N/A",
            MinutosLlevaDentro: (ahoraServidor - p.FechaEntrada).TotalMinutes
        )));

        // Colaboradores
        var colaboradores = await _db.RegistrosColaboradores
            .Include(r => r.Persona)
            .Include(r => r.Gafete)
            .Where(r => r.EstadoAcceso == "Aprobado" && r.FechaSalida == null)
            .ToListAsync();

        respuestas.AddRange(colaboradores.Select(c => new AccesosActivosResponse(
            RegistroId: c.Id,
            TipoRegistro: "Colaborador",
            NombrePersona: c.Persona.Nombre,
            Empresa: c.EmpresaContratista ?? c.Persona.Empresa, // priorizamos contratista
            NumeroGafete: c.Gafete?.Codigo ?? "",
            FechaEntrada: c.FechaEntrada,
            Area: "N/A",
            MinutosLlevaDentro: (ahoraServidor - c.FechaEntrada).TotalMinutes
        )));

        return respuestas.OrderByDescending(r => r.FechaEntrada);
    }

    private static string ObtenerCategoriaVisual(string? codigoGafete)
    {
        if (string.IsNullOrWhiteSpace(codigoGafete))
            return "externo";

        if (codigoGafete.StartsWith("M"))
            return "mantenimiento";

        if (codigoGafete.StartsWith("E"))
            return "estibadores";

        return "externo"; // G001–G020
    }

    public async Task<IEnumerable<AccesoActivoResponse>> ObtenerAccesosActivosZonaAsync()
    {
        var respuestas = new List<AccesoActivoResponse>();
        var ahoraServidor = DateTime.UtcNow;

        // Visitantes
        var visitantes = await _db.RegistrosVisitantes
            .Include(r => r.Persona)
            .Include(r => r.Area)
            .Include(r => r.Gafete)
            .Where(r => r.EstadoAcceso == "Aprobado" && r.FechaSalida == null)
            .ToListAsync();

        respuestas.AddRange(visitantes.Select(v =>
        {
            var codigo = v.Gafete?.Codigo ?? "";
            return new AccesoActivoResponse(
                RegistroId: v.Id,
                TipoRegistro: "Visitante",
                CategoriaVisual: ObtenerCategoriaVisual(codigo),
                NombrePersona: v.Persona.Nombre,
                Empresa: v.Persona.Empresa,
                NumeroGafete: codigo,
                FechaEntrada: v.FechaEntrada.Add(_offsetMexico),
                Area: v.Area.Nombre,
                MinutosLlevaDentro: (ahoraServidor - v.FechaEntrada).TotalMinutes
            );
        }));

        // Proveedores
        var proveedores = await _db.RegistrosProveedores
            .Include(r => r.Persona)
            .Include(r => r.Gafete)
            .Where(r => r.EstadoAcceso == "Aprobado" && r.FechaSalida == null)
            .ToListAsync();

        respuestas.AddRange(proveedores.Select(p =>
        {
            var codigo = p.Gafete?.Codigo ?? "";
            return new AccesoActivoResponse(
                RegistroId: p.Id,
                TipoRegistro: "Proveedor",
                CategoriaVisual: ObtenerCategoriaVisual(codigo),
                NombrePersona: p.Persona.Nombre,
                Empresa: p.Persona.Empresa,
                NumeroGafete: codigo,
                FechaEntrada: p.FechaEntrada.Add(_offsetMexico),
                Area: "N/A",
                MinutosLlevaDentro: (ahoraServidor - p.FechaEntrada).TotalMinutes
            );
        }));

        // Colaboradores
        var colaboradores = await _db.RegistrosColaboradores
            .Include(r => r.Persona)
            .Include(r => r.Gafete)
            .Where(r => r.EstadoAcceso == "Aprobado" && r.FechaSalida == null)
            .ToListAsync();

        respuestas.AddRange(colaboradores.Select(c =>
        {
            var codigo = c.Gafete?.Codigo ?? "";
            return new AccesoActivoResponse(
                RegistroId: c.Id,
                TipoRegistro: "Colaborador",
                CategoriaVisual: ObtenerCategoriaVisual(codigo),
                NombrePersona: c.Persona.Nombre,
                Empresa: c.EmpresaContratista ?? c.Persona.Empresa,
                NumeroGafete: codigo,
                FechaEntrada: c.FechaEntrada.Add(_offsetMexico),
                Area: "N/A",
                MinutosLlevaDentro: (ahoraServidor - c.FechaEntrada).TotalMinutes
            );
        }));

        return respuestas.OrderByDescending(r => r.FechaEntrada);
    }

    // ──────────────────── APROBAR / RECHAZAR ──────────────────────────

    public async Task<bool> AprobarSolicitudAsync(AprobarSolicitudRequest request, int perfilId)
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
            solicitud.PerfilId = perfilId;

            if (solicitud.TipoRegistro == "Visitante")
            {
                var registro = await _db.RegistrosVisitantes.FindAsync(solicitud.RegistroId);
                if (registro != null)
                {
                    registro.EstadoAcceso = "Aprobado";
                    registro.PerfilEntradaId = perfilId;
                    registro.GafeteId = request.GafeteId;
                }
            }
            else if (solicitud.TipoRegistro == "Proveedor")
            {
                var registro = await _db.RegistrosProveedores.FindAsync(solicitud.RegistroId);
                if (registro != null)
                {
                    registro.EstadoAcceso = "Aprobado";
                    registro.PerfilEntradaId = perfilId;
                    registro.GafeteId = request.GafeteId;
                }
            }
            else if (solicitud.TipoRegistro == "Colaborador")
            {
                var registro = await _db.RegistrosColaboradores.FindAsync(solicitud.RegistroId);
                if (registro != null)
                {
                    registro.EstadoAcceso = "Aprobado";
                    registro.PerfilEntradaId = perfilId;
                    registro.GafeteId = request.GafeteId;
                }
            }

            gafete.Estado = "En uso";
            gafete.FechaModificacion = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            var perfil = await _db.Perfiles.FindAsync(perfilId);

            await _hub.Clients.All.SendAsync("SolicitudResuelta", new SolicitudResueltaEvent(
                SolicitudId: request.SolicitudId,
                Estado: "Aprobado",
                NombreGuardia: perfil?.NombreCompleto ?? ""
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

    public async Task<bool> RechazarSolicitudAsync(RechazarSolicitudRequest request, int perfilId)
    {
        var solicitud = await _db.SolicitudesPendientes.FindAsync(request.SolicitudId);
        if (solicitud == null || solicitud.Estado != "Pendiente") return false;

        solicitud.Estado = "Rechazado";
        solicitud.PerfilId = perfilId;

        if (solicitud.TipoRegistro == "Visitante")
        {
            var registro = await _db.RegistrosVisitantes.FindAsync(solicitud.RegistroId);
            if (registro != null)
            {
                registro.EstadoAcceso = "Rechazado";
                registro.PerfilEntradaId = perfilId;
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
                registro.PerfilEntradaId = perfilId;
                registro.Observaciones = string.IsNullOrEmpty(registro.Observaciones)
                    ? request.Motivo
                    : $"{registro.Observaciones} | Rechazo: {request.Motivo}";
            }
        }
        else if (solicitud.TipoRegistro == "Colaborador")
        {
            var registro = await _db.RegistrosColaboradores.FindAsync(solicitud.RegistroId);
            if (registro != null)
            {
                registro.EstadoAcceso = "Rechazado";
                registro.PerfilEntradaId = perfilId;
                registro.Observaciones = string.IsNullOrEmpty(registro.Observaciones)
                    ? request.Motivo
                    : $"{registro.Observaciones} | Rechazo: {request.Motivo}";
            }
        }

        await _db.SaveChangesAsync();

        var perfil = await _db.Perfiles.FindAsync(perfilId);

        await _hub.Clients.All.SendAsync("SolicitudResuelta", new SolicitudResueltaEvent(
            SolicitudId: request.SolicitudId,
            Estado: "Rechazado",
            NombreGuardia: perfil?.NombreCompleto ?? ""
        ));

        return true;
    }

    // ──────────────────── MARCAR SALIDA ───────────────────────────────

    public async Task<bool> MarcarSalidaAsync(MarcarSalidaRequest request, int perfilSalidaId)
    {
        if (request.TipoRegistro == "Visitante")
        {
            var registro = await _db.RegistrosVisitantes.FindAsync(request.RegistroId);
            if (registro == null || registro.FechaSalida != null) return false;

            registro.FechaSalida = DateTime.UtcNow;
            registro.PerfilSalidaId = perfilSalidaId;
        }
        else if (request.TipoRegistro == "Proveedor")
        {
            var registro = await _db.RegistrosProveedores.FindAsync(request.RegistroId);
            if (registro == null || registro.FechaSalida != null) return false;

            registro.FechaSalida = DateTime.UtcNow;
            registro.PerfilSalidaId = perfilSalidaId;
        }
        else if (request.TipoRegistro == "Colaborador")
        {
            var registro = await _db.RegistrosColaboradores.FindAsync(request.RegistroId);
            if (registro == null || registro.FechaSalida != null) return false;

            registro.FechaSalida = DateTime.UtcNow;
            registro.PerfilSalidaId = perfilSalidaId;
        }
        else
        {
            return false;
        }

        await _db.SaveChangesAsync();
        await _hub.Clients.All.SendAsync("SalidaRegistrada", request.RegistroId);
        return true;
    }

    // ──────────────────── HELPERS PRIVADOS ────────────────────────────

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
        var superAdminIds = await _db.Perfiles
            .Where(p => p.Activo)
            .Select(p => p.SuperAdminUsuarioId)
            .ToListAsync();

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

    // ──────────────────── GAFETES DISPONIBLES ─────────────────────────

    public async Task<IEnumerable<GafeteDisponibleResponse>> ObtenerGafetesDisponiblesAsync()
    {
        return await _db.Gafetes
            .Where(g => g.Activo && g.Estado == "Libre")
            .Select(g => new GafeteDisponibleResponse(g.Id, g.Codigo))
            .ToListAsync();
    }

    // ──────────────────── FOTOS ────────────────────────────────────────

    public async Task<bool> ActualizarFotoPersonaAsync(int personaId, byte[] foto, string contentType)
    {
        var persona = await _db.Personas.FindAsync(personaId);
        if (persona == null) return false;

        persona.FotoINE = foto;
        persona.FotoINEContentType = contentType;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<byte[]?> ObtenerFotoPersonaAsync(int personaId)
    {
        var foto = await _db.Personas
            .Where(p => p.Id == personaId)
            .Select(p => p.FotoINE)
            .FirstOrDefaultAsync();

        return foto;
    }

    public async Task<Persona?> ObtenerPersonaConContentTypeAsync(int personaId)
    {
        return await _db.Personas
            .Where(p => p.Id == personaId)
            .Select(p => new Persona { FotoINEContentType = p.FotoINEContentType })
            .FirstOrDefaultAsync();
    }
}