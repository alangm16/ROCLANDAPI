using DocumentFormat.OpenXml.Office.PowerPoint.Y2021.M06.Main;
using Microsoft.EntityFrameworkCore;
using RCD.TruckCheck.Application.DTOs;
using RCD.TruckCheck.Application.Interfaces;
using RCD.TruckCheck.Infrastructure.Data;

namespace RCD.TruckCheck.Infrastructure.Services;

public class DashboardService : IDashboardService
{
    private readonly TruckChecklistDbContext _context;

    public DashboardService(TruckChecklistDbContext context)
    {
        _context = context;
    }

    public async Task<KpiCamionesAfueraDto> ObtenerTotalCamionesAfueraAsync()
    {
        var total = await _context.Checklists
            .Where(c =>
                c.TipoRegistro == "Salida" &&
                c.FechaHora ==
                    _context.Checklists
                        .Where(c2 => c2.IdVehiculo == c.IdVehiculo)
                        .Max(c2 => c2.FechaHora)
            )
            .CountAsync();

        return new KpiCamionesAfueraDto
        {
            TotalCamionesAfuera = total
        };
    }

    public async Task<KpiSalidasHoyDto> ObtenerTotalSalidasHoyAsync()
    {
        var hoyLocal = DateTime.Today;
        var total = await _context.Checklists
            .Where(c => c.TipoRegistro == "Salida" && c.FechaHora.Date == hoyLocal)
            .CountAsync();
        return new KpiSalidasHoyDto { TotalSalidasHoy = total };
    }

    public async Task<KpiPromedioMinutosFueraDto> ObtenerPromedioMinutosFueraAsync()
    {
        var entradas = await _context.Checklists
            .Where(c => c.TipoRegistro == "Entrada")
            .ToListAsync();

        var minutosFueraList = new List<double>();

        foreach (var entrada in entradas)
        {
            var salidaPrevia = await _context.Checklists
                .Where(c => c.IdVehiculo == entrada.IdVehiculo &&
                            c.TipoRegistro == "Salida" &&
                            c.FechaHora < entrada.FechaHora)
                .OrderByDescending(c => c.FechaHora)
                .FirstOrDefaultAsync();

            if (salidaPrevia != null)
            {
                var minutos = (entrada.FechaHora - salidaPrevia.FechaHora).TotalMinutes;
                minutosFueraList.Add(minutos);
            }
        }

        double promedio = minutosFueraList.Any() ? minutosFueraList.Average() : 0;
        return new KpiPromedioMinutosFueraDto { PromedioMinutosFuera = (int)promedio };
    }

    public async Task<IEnumerable<CamionAfueraDto>> ObtenerCamionesAfueraAsync()
    {
        var ahora = DateTime.Now;

        var camionesAfuera = await _context.Checklists
            .Where(c => c.TipoRegistro == "Salida")
            .Where(c => c.FechaHora ==
                _context.Checklists
                    .Where(c2 => c2.IdVehiculo == c.IdVehiculo)
                    .Max(c2 => c2.FechaHora))
            .Select(c => new CamionAfueraDto
            {
                Placas = c.Vehiculo.Placas,
                NombreChofer = c.NombreChofer,
                SucursalDestino = c.Sucursal.Nombre,
                FechaSalida = c.FechaHora,
                MinutosFuera = (int)(ahora - c.FechaHora).TotalMinutes,
                UltimoKilometraje = c.Kilometraje,
                NivelCombustible = c.NivelCombustible
            })
            .ToListAsync();

        return camionesAfuera;
    }

    public async Task<IEnumerable<CamionDentroDto>> ObtenerCamionesDentroAsync()
    {
        var ahora = DateTime.Now;

        var camionesDentro = await _context.Checklists
            .Where(c => c.TipoRegistro == "Entrada")
            .Where(c => c.FechaHora ==
                _context.Checklists
                    .Where(c2 => c2.IdVehiculo == c.IdVehiculo)
                    .Max(c2 => c2.FechaHora))
            .Select(c => new CamionDentroDto
            {
                Placas = c.Vehiculo.Placas,
                NombreChofer = c.NombreChofer,
                SucursalOrigen = c.Sucursal.Nombre,
                FechaEntrada = c.FechaHora,
                MinutosDentro = (int)(ahora - c.FechaHora).TotalMinutes,
                UltimoKilometraje = c.Kilometraje,
                NivelCombustible = c.NivelCombustible
            })
            .ToListAsync();

        return camionesDentro;
    }

    public async Task<IEnumerable<SucursalFrecuenciaDto>> ObtenerSucursalesMasVisitadasAsync(int top = 5)
    {
        var sucursales = await _context.Checklists
            .GroupBy(c => c.IdSucursal)
            .Select(g => new SucursalFrecuenciaDto
            {
                Sucursal = g.First().Sucursal.Nombre,
                TotalVisitas = g.Count()
            })
            .OrderByDescending(s => s.TotalVisitas)
            .Take(top)
            .ToListAsync();

        return sucursales;
    }

    public async Task<IEnumerable<VehiculoFrecuenciaDto>> ObtenerVehiculosMasActivosAsync(int top = 5)
    {
        var vehiculos = await _context.Checklists
            .Where(c => c.TipoRegistro == "Salida")
            .GroupBy(c => c.IdVehiculo)
            .Select(g => new VehiculoFrecuenciaDto
            {
                Placas = g.First().Vehiculo.Placas,
                TotalSalidas = g.Count()
            })
            .OrderByDescending(v => v.TotalSalidas)
            .Take(top)
            .ToListAsync();

        return vehiculos;
    }

    public async Task<IEnumerable<FlujoHorarioDto>> ObtenerFlujoPorHoraAsync(DateTime? fecha = null)
    {
        var query = _context.Checklists.AsQueryable();
        if (fecha.HasValue)
            query = query.Where(c => c.FechaHora.Date == fecha.Value.Date);

        var flujo = await query
            .GroupBy(c => c.FechaHora.Hour)
            .Select(g => new FlujoHorarioDto
            {
                Hora = g.Key,
                Entradas = g.Count(x => x.TipoRegistro == "Entrada"),
                Salidas = g.Count(x => x.TipoRegistro == "Salida")
            })
            .OrderBy(f => f.Hora)
            .ToListAsync();

        return flujo;
    }

    public async Task<IEnumerable<FlujoMensualDto>> ObtenerFlujoMensualAsync(int? anio = null)
    {
        var query = _context.Checklists.AsQueryable();
        if (anio.HasValue)
            query = query.Where(c => c.FechaHora.Year == anio.Value);

        var flujo = await query
            .GroupBy(c => new { c.FechaHora.Year, c.FechaHora.Month })
            .Select(g => new FlujoMensualDto
            {
                Anio = g.Key.Year,
                Mes = g.Key.Month,
                Entradas = g.Count(x => x.TipoRegistro == "Entrada"),
                Salidas = g.Count(x => x.TipoRegistro == "Salida")
            })
            .OrderBy(f => f.Anio).ThenBy(f => f.Mes)
            .ToListAsync();

        return flujo;
    }

    public async Task<IEnumerable<ViajesCamionMensualDto>> ObtenerViajesPorCamionAsync(int anio)
    {
        // Obtenemos las salidas del año, agrupadas por vehículo
        var salidasPorCamion = await _context.Checklists
            .Where(c => c.TipoRegistro == "Salida" && c.FechaHora.Year == anio)
            .GroupBy(c => c.IdVehiculo)
            .Select(g => new
            {
                IdVehiculo = g.Key,
                TotalViajes = g.Count()
            })
            .ToListAsync();

        // Obtenemos las horas fuera a partir de las entradas del mismo año (minutos fuera)
        // Nota: MinutosAfuera no está almacenado directamente en Checklist, se calcula en vista.
        // Podemos calcularlo directamente con una subconsulta similar a ObtenerPromedioMinutosFueraAsync
        var entradasConMinutos = await _context.Checklists
            .Where(c => c.TipoRegistro == "Entrada" && c.FechaHora.Year == anio)
            .Select(c => new
            {
                c.IdVehiculo,
                MinutosFuera = _context.Checklists
                    .Where(s => s.IdVehiculo == c.IdVehiculo && s.TipoRegistro == "Salida" && s.FechaHora < c.FechaHora)
                    .OrderByDescending(s => s.FechaHora)
                    .Select(s => EF.Functions.DateDiffMinute(s.FechaHora, c.FechaHora))
                    .FirstOrDefault()
            })
            .ToListAsync();

        var horasPorCamion = entradasConMinutos
            .GroupBy(x => x.IdVehiculo)
            .Select(g => new
            {
                IdVehiculo = g.Key,
                TotalMinutos = g.Sum(x => x.MinutosFuera > 0 ? x.MinutosFuera : 0)
            })
            .ToDictionary(x => x.IdVehiculo, x => x.TotalMinutos / 60.0); // convertir a horas

        // Combinar resultados
        var resultado = new List<ViajesCamionMensualDto>();
        foreach (var item in salidasPorCamion)
        {
            var vehiculo = await _context.Vehiculos.FindAsync(item.IdVehiculo);
            if (vehiculo != null)
            {
                resultado.Add(new ViajesCamionMensualDto
                {
                    Placas = vehiculo.Placas,
                    TotalViajes = item.TotalViajes,
                    TotalHorasFuera = horasPorCamion.GetValueOrDefault(item.IdVehiculo, 0)
                });
            }
        }

        return resultado.OrderByDescending(x => x.TotalViajes).Take(10);
    }

    public async Task<DashboardResumenDto> ObtenerDashboardResumenAsync()
    {
        var resumen = new DashboardResumenDto
        {
            KpiCamionesAfuera = await ObtenerTotalCamionesAfueraAsync(),
            KpiSalidasHoy = await ObtenerTotalSalidasHoyAsync(),
            KpiPromedioMinutosFuera = await ObtenerPromedioMinutosFueraAsync(),
            CamionesAfuera = (await ObtenerCamionesAfueraAsync()).ToList(),
            SucursalesMasVisitadas = (await ObtenerSucursalesMasVisitadasAsync(5)).ToList(),
            CamionesMasActivos = (await ObtenerVehiculosMasActivosAsync(5)).ToList(),
            FlujoPorHora = (await ObtenerFlujoPorHoraAsync()).ToList(),
            FlujoMensual = (await ObtenerFlujoMensualAsync()).ToList()
        };

        return resumen;
    }
}