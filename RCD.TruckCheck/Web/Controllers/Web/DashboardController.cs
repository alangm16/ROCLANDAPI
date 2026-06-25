using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RCD.TruckCheck.Application.DTOs;
using RCD.TruckCheck.Application.Interfaces;

namespace RCD.TruckCheck.Web.Controllers.Web;

[ApiController]
[Route("api/web/truckcheck/[controller]")]
[ApiExplorerSettings(GroupName = "web-truckcheck")]
[Authorize(Roles = "Gerente, Supervisor")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    /// Obtiene el resumen completo del dashboard (todos los KPIs y estadísticas).
    [HttpGet("resumen")]
    public async Task<ActionResult<DashboardResumenDto>> ObtenerResumen()
    {
        var resumen = await _dashboardService.ObtenerDashboardResumenAsync();
        return Ok(resumen);
    }

    /// KPI: Total de camiones actualmente fuera.
    [HttpGet("kpi/camiones-afuera")]
    public async Task<ActionResult<KpiCamionesAfueraDto>> ObtenerTotalCamionesAfuera()
    {
        var result = await _dashboardService.ObtenerTotalCamionesAfueraAsync();
        return Ok(result);
    }

    /// KPI: Total de salidas registradas hoy.
    [HttpGet("kpi/salidas-hoy")]
    public async Task<ActionResult<KpiSalidasHoyDto>> ObtenerTotalSalidasHoy()
    {
        var result = await _dashboardService.ObtenerTotalSalidasHoyAsync();
        return Ok(result);
    }

    /// KPI: Promedio de minutos que los camiones duran fuera (basado en entradas con salida previa).
    [HttpGet("kpi/promedio-minutos-fuera")]
    public async Task<ActionResult<KpiPromedioMinutosFueraDto>> ObtenerPromedioMinutosFuera()
    {
        var result = await _dashboardService.ObtenerPromedioMinutosFueraAsync();
        return Ok(result);
    }

    /// Lista detallada de camiones que actualmente están fuera (con chofer, tiempo, sucursal destino).
    [HttpGet("camiones-afuera")]
    public async Task<ActionResult<IEnumerable<CamionAfueraDto>>> ObtenerCamionesAfuera()
    {
        var result = await _dashboardService.ObtenerCamionesAfueraAsync();
        return Ok(result);
    }

    [HttpGet("camiones-dentro")]
    public async Task<ActionResult<IEnumerable<CamionDentroDto>>> ObtenerCamionesDentro()
    {
        var result = await _dashboardService.ObtenerCamionesDentroAsync();
        return Ok(result);
    }

    /// Estadística: Sucursales más visitadas (top N, por defecto 5).
    [HttpGet("sucursales-mas-visitadas")]
    public async Task<ActionResult<IEnumerable<SucursalFrecuenciaDto>>> ObtenerSucursalesMasVisitadas([FromQuery] int top = 5)
    {
        var result = await _dashboardService.ObtenerSucursalesMasVisitadasAsync(top);
        return Ok(result);
    }

    /// Estadística: Camiones que más salidas han realizado (top N, por defecto 5).
    [HttpGet("vehiculos-mas-activos")]
    public async Task<ActionResult<IEnumerable<VehiculoFrecuenciaDto>>> ObtenerVehiculosMasActivos([FromQuery] int top = 5)
    {
        var result = await _dashboardService.ObtenerVehiculosMasActivosAsync(top);
        return Ok(result);
    }

    /// Flujo de movimientos agregado por hora del día. Opcionalmente filtrar por fecha específica.
    [HttpGet("flujo-por-hora")]
    public async Task<ActionResult<IEnumerable<FlujoHorarioDto>>> ObtenerFlujoPorHora([FromQuery] DateTime? fecha = null)
    {
        var result = await _dashboardService.ObtenerFlujoPorHoraAsync(fecha);
        return Ok(result);
    }

    /// Flujo de movimientos agregado por mes. Opcionalmente filtrar por año.
    [HttpGet("flujo-mensual")]
    public async Task<ActionResult<IEnumerable<FlujoMensualDto>>> ObtenerFlujoMensual([FromQuery] int? anio = null)
    {
        var result = await _dashboardService.ObtenerFlujoMensualAsync(anio);
        return Ok(result);
    }

    [HttpGet("viajes-por-camion")]
    public async Task<IActionResult> GetViajesPorCamion([FromQuery] int anio)
    {
        var data = await _dashboardService.ObtenerViajesPorCamionAsync(anio);
        return Ok(data);
    }
}