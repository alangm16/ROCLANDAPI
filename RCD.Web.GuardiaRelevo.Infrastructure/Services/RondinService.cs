// Infrastructure/Services/RondinService.cs
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RCD.Web.GuardiaRelevo.Application.DTOs;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Infrastructure.Data;
using System.Data;

namespace RCD.Web.GuardiaRelevo.Infrastructure.Services;

public class RondinService : IRondinService
{
    private readonly GuardiaRelevoDbContext _context;
    private readonly ITorreonDateTimeProvider _dateTimeProvider;

    public RondinService(GuardiaRelevoDbContext context, ITorreonDateTimeProvider dateTimeProvider)
    {
        _context = context;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<IniciarRondinResponse> IniciarRondinAutomaticoAsync(int perfilId, CancellationToken ct = default)
    {
        // Obtener configuración global (modo, offset, etc.)
        var config = await _context.ConfiguracionApp.AsNoTracking().FirstAsync(c => c.Id == 1, ct);

        // Hora local actual
        var ahora = _dateTimeProvider.NowLocal;
        var horaActual = TimeOnly.FromDateTime(ahora);
        var fecha = DateOnly.FromDateTime(ahora);

        // Turnos activos
        var turnos = await _context.ConfigTurnos.Where(t => t.Activo).ToListAsync(ct);

        // Determinar turno activo según el modo (producción o prueba)
        var turnoActivo = turnos.FirstOrDefault(t =>
        {
            if (config.ModoActivo == "Prueba")
            {
                // Usar horas de prueba si existen; si no, las reales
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
        {
            return new IniciarRondinResponse
            {
                Exito = false,
                CodigoRetorno = 4,
                Mensaje = $"La hora {horaActual:HH:mm} no coincide con ninguna ventana de relevo (modo {config.ModoActivo})."
            };
        }

        // Buscar asignación vigente del perfil para este turno
        var asignacion = await _context.AsignacionesBase
            .FirstOrDefaultAsync(a => a.ConfigTurnoId == turnoActivo.Id && a.PerfilId == perfilId && a.Activo
                && a.FechaVigenciaDesde <= fecha && (a.FechaVigenciaHasta == null || a.FechaVigenciaHasta >= fecha), ct);

        if (asignacion == null)
        {
            return new IniciarRondinResponse
            {
                Exito = false,
                CodigoRetorno = 2,
                Mensaje = $"El guardia no tiene asignación vigente para el turno {turnoActivo.Nombre}."
            };
        }

        // Delegar la ejecución al método parametrizado
        return await IniciarRondinConParametrosAsync(turnoActivo.Id, fecha, asignacion.Rol, perfilId, creadoPor: perfilId, ct);
    }

    public async Task<IniciarRondinResponse> IniciarRondinConParametrosAsync(
    int configTurnoId,
    DateOnly fecha,
    string rol,
    int perfilId,
    int? creadoPor = null,
    CancellationToken ct = default)
    {
        var parameters = new[]
        {
        new SqlParameter("@ConfigTurnoId", configTurnoId),
        new SqlParameter("@Fecha", fecha.ToDateTime(TimeOnly.MinValue)),
        new SqlParameter("@Rol", rol),
        new SqlParameter("@PerfilId", perfilId),
        new SqlParameter("@CreadoPor", (object?)creadoPor ?? DBNull.Value),
        new SqlParameter("@ParticipanteId", SqlDbType.Int) { Direction = ParameterDirection.Output },
        new SqlParameter("@Mensaje", SqlDbType.NVarChar, 200) { Direction = ParameterDirection.Output }
    };

        await _context.Database.ExecuteSqlRawAsync(
            "EXEC SP_ROCLAND_RELEVO_INICIAR_RONDIN @ConfigTurnoId, @Fecha, @Rol, @PerfilId, @CreadoPor, @ParticipanteId OUTPUT, @Mensaje OUTPUT",
            parameters, ct);

        var participanteId = parameters[5].Value as int?;   // índice del OUTPUT ParticipantId
        var mensaje = parameters[6].Value as string ?? "";

        bool exito = participanteId.HasValue;   // el SP asigna el Id solo si tuvo éxito

        return new IniciarRondinResponse
        {
            Exito = exito,
            CodigoRetorno = exito ? 0 : 1,
            Mensaje = mensaje,
            ParticipanteId = participanteId,
            ConfigTurnoId = configTurnoId,
            Rol = rol,
            RelevoId = null   // se puede obtener después si se necesita
        };
    }

    public async Task<GuardarRespuestaResponse> GuardarRespuestaAsync(
    int participanteId,
    int puntoId,
    bool respuesta,
    string? comentario = null,
    int? creadoPor = null,
    CancellationToken ct = default)
    {
        var returnCodeParam = new SqlParameter
        {
            ParameterName = "@ReturnCode",
            SqlDbType = SqlDbType.Int,
            Direction = ParameterDirection.ReturnValue
        };

        var mensajeParam = new SqlParameter("@Mensaje", SqlDbType.NVarChar, 200)
        {
            Direction = ParameterDirection.Output
        };

        var parameters = new[]
        {
        new SqlParameter("@ParticipanteId", participanteId),
        new SqlParameter("@PuntoId", puntoId),
        new SqlParameter("@Respuesta", respuesta),
        new SqlParameter("@Comentario", (object?)comentario ?? DBNull.Value),
        new SqlParameter("@CreadoPor", (object?)creadoPor ?? DBNull.Value),
        mensajeParam,
        returnCodeParam
    };

        await _context.Database.ExecuteSqlRawAsync(@"
        DECLARE @ReturnCode INT;

        EXEC @ReturnCode = SP_ROCLAND_RELEVO_INSERTAR_RESPUESTA
            @ParticipanteId,
            @PuntoId,
            @Respuesta,
            @Comentario,
            @CreadoPor,
            @Mensaje OUTPUT;

        SELECT @ReturnCode;
    ", parameters, ct);

        var codigo = (int)returnCodeParam.Value;
        var mensaje = mensajeParam.Value as string ?? string.Empty;

        return new GuardarRespuestaResponse
        {
            Exito = codigo == 0,
            CodigoRetorno = codigo,
            Mensaje = mensaje,
            RespuestaId = null
        };
    }

    public async Task<CompletarRondinResponse> CompletarRondinAsync(
        int participanteId,
        string? firmaBase64 = null,
        string? observaciones = null,
        int? modificadoPor = null,
        CancellationToken ct = default)
        {
            var mensajeParam = new SqlParameter("@Mensaje", SqlDbType.NVarChar, 200)
            {
                Direction = ParameterDirection.Output
            };

            var parameters = new[]
            {
            new SqlParameter("@ParticipanteId", participanteId),
            new SqlParameter("@FirmaBase64", (object?)firmaBase64 ?? DBNull.Value),
            new SqlParameter("@Observaciones", (object?)observaciones ?? DBNull.Value),
            new SqlParameter("@ModificadoPor", (object?)modificadoPor ?? DBNull.Value),
            mensajeParam
        };

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC SP_ROCLAND_RELEVO_COMPLETAR_RONDIN " +
                "@ParticipanteId, @FirmaBase64, @Observaciones, @ModificadoPor, @Mensaje OUTPUT",
                parameters,
                ct);

            var mensaje = mensajeParam.Value?.ToString() ?? string.Empty;

            return new CompletarRondinResponse
            {
                Exito = mensaje.Contains("exitosamente", StringComparison.OrdinalIgnoreCase),
                CodigoRetorno = 0, // simbólico
                Mensaje = mensaje,
                RelevoCompletado = true,
                IncidenciasGeneradas = null
            };
    }

    public async Task ExpirarRondinesVencidosAsync(CancellationToken ct = default)
    {
        await _context.Database.ExecuteSqlRawAsync("EXEC SP_ROCLAND_RELEVO_EXPIRAR", ct);
    }

    public async Task ResetearDiaPruebaAsync(DateOnly? fecha = null, CancellationToken ct = default)
    {
        var fechaTarget = fecha ?? _dateTimeProvider.TodayLocal;
        await _context.Database.ExecuteSqlRawAsync("EXEC SP_ROCLAND_RELEVO_RESET_DIA_PRUEBA @p0", fechaTarget.ToDateTime(TimeOnly.MinValue), ct);
    }

    public async Task ResetearRelevoPruebaAsync(int relevoId, CancellationToken ct = default)
    {
        await _context.Database.ExecuteSqlRawAsync("EXEC SP_ROCLAND_RELEVO_RESET_PRUEBA @p0", relevoId, ct);
    }
}