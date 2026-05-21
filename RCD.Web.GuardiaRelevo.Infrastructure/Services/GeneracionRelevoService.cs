// Infrastructure/Services/GeneracionRelevoService.cs
using Microsoft.EntityFrameworkCore;
using RCD.Web.GuardiaRelevo.Application.DTOs;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Infrastructure.Data;

namespace RCD.Web.GuardiaRelevo.Infrastructure.Services;

public class GeneracionRelevoService : IGeneracionRelevoService
{
    private readonly GuardiaRelevoDbContext _context;
    private readonly ITorreonDateTimeProvider _dateTimeProvider;

    public GeneracionRelevoService(GuardiaRelevoDbContext context, ITorreonDateTimeProvider dateTimeProvider)
    {
        _context = context;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<GeneracionDtos> GenerarRelevosDiaAsync(DateOnly? fecha = null, CancellationToken ct = default)
    {
        var fechaTarget = fecha ?? _dateTimeProvider.TodayLocal;
        var result = new GeneracionDtos { FechaProcesada = fechaTarget, Mensajes = new List<string>() };

        // Ejecutar el stored procedure SP_ROCLAND_RELEVO_GENERAR_DIA
        // El SP no retorna un recordset, pero podemos capturar mensajes con PRINT.
        // En SQL Server, se puede usar OUTPUT o capturar con "SET NOCOUNT OFF" y leer el mensaje.
        // Por simplicidad, lo ejecutamos y asumimos éxito si no hay error.
        try
        {
            await _context.Database.ExecuteSqlRawAsync("EXEC SP_ROCLAND_RELEVO_GENERAR_DIA @p0", fechaTarget.ToDateTime(TimeOnly.MinValue), ct);
            result.Mensajes.Add($"Relevos generados para {fechaTarget:yyyy-MM-dd}");
            result.RelevosCreados = 1; // No podemos saber cuántos exactamente, pero el SP crea los que faltan.
            // Podríamos consultar cuántos relevos existen para esa fecha después de ejecutar.
            var conteo = await _context.Relevos.CountAsync(r => r.Fecha == fechaTarget, ct);
            result.RelevosCreados = conteo;
        }
        catch (Exception ex)
        {
            result.Mensajes.Add($"Error al generar relevos: {ex.Message}");
        }

        // Determinar si es día hábil según la configuración
        var config = await _context.ConfiguracionApp.AsNoTracking().FirstAsync(c => c.Id == 1, ct);
        if (config.ModoActivo == "Produccion" && config.SoloLunesViernes)
        {
            var diaSemana = fechaTarget.DayOfWeek;
            result.EsDiaHabil = diaSemana != DayOfWeek.Saturday && diaSemana != DayOfWeek.Sunday;
            if (!result.EsDiaHabil)
                result.OmitidoPorFinDeSemana = true;
        }
        else
        {
            result.EsDiaHabil = true;
        }
        result.Modo = config.ModoActivo;
        return result;
    }
}