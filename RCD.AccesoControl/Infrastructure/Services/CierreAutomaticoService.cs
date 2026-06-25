using Microsoft.EntityFrameworkCore;
using RCD.AccesoControl.Infrastructure.Data;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace RCD.AccesoControl.Infrastructure.Services;

public class CierreAutomaticoService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<CierreAutomaticoService> _logger;

    public CierreAutomaticoService(
        IServiceScopeFactory scopeFactory,
        IConfiguration config,
        ILogger<CierreAutomaticoService> logger)
    {
        _scopeFactory = scopeFactory;
        _config = config;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("CierreAutomaticoService iniciado.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await EjecutarCierreAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en CierreAutomaticoService.");
            }

            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }

    private async Task EjecutarCierreAsync()
    {
        var horas = _config.GetValue<int>("AppSettings:AutoCerrarSalidaHoras", 24);
        var umbral = DateTime.UtcNow.AddHours(-horas);
        var sufijo = $" [Salida automática por sistema a las {DateTime.UtcNow:HH:mm} UTC]";

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccesoControlWebDbContext>();

        // Visitantes
        var visitantes = await db.RegistrosVisitantes
            .Where(r => r.EstadoAcceso == "Aprobado"
                     && r.FechaSalida == null
                     && r.FechaEntrada <= umbral)
            .ToListAsync();

        foreach (var v in visitantes)
        {
            v.FechaSalida = v.FechaEntrada.AddHours(horas);
            v.EstadoAcceso = "Finalizado";
            v.Observaciones = (v.Observaciones ?? "") + sufijo;
        }

        // Proveedores
        var proveedores = await db.RegistrosProveedores
            .Where(r => r.EstadoAcceso == "Aprobado"
                     && r.FechaSalida == null
                     && r.FechaEntrada <= umbral)
            .ToListAsync();

        foreach (var p in proveedores)
        {
            p.FechaSalida = p.FechaEntrada.AddHours(horas);
            p.EstadoAcceso = "Finalizado";
            p.Observaciones = (p.Observaciones ?? "") + sufijo;
        }

        // Colaboradores
        var colaboradores = await db.RegistrosColaboradores
            .Where(r => r.EstadoAcceso == "Aprobado"
                     && r.FechaSalida == null
                     && r.FechaEntrada <= umbral)
            .ToListAsync();

        foreach (var c in colaboradores)
        {
            c.FechaSalida = c.FechaEntrada.AddHours(horas);
            c.EstadoAcceso = "Finalizado";
            c.Observaciones = (c.Observaciones ?? "") + sufijo;
        }

        // Solicitudes pendientes muy antiguas (> 2 horas)
        var umbralSolicitudes = DateTime.UtcNow.AddHours(-2);
        var solicitudesViejas = await db.SolicitudesPendientes
            .Where(s => s.Estado == "Pendiente"
                     && s.FechaSolicitud <= umbralSolicitudes)
            .ToListAsync();

        foreach (var s in solicitudesViejas)
            s.Estado = "Rechazado";

        var totalCerrados = visitantes.Count + proveedores.Count + colaboradores.Count;
        var totalSolicitudes = solicitudesViejas.Count;

        if (totalCerrados > 0 || totalSolicitudes > 0)
        {
            await db.SaveChangesAsync();
            _logger.LogInformation(
                "Cierre automático: {V}v + {P}p + {C}c accesos cerrados, {S} solicitudes expiradas.",
                visitantes.Count, proveedores.Count, colaboradores.Count, totalSolicitudes);
        }
    }
}