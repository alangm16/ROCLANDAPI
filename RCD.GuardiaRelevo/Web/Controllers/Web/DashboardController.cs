using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RCD.GuardiaRelevo.Application.DTOs;
using RCD.GuardiaRelevo.Application.Interfaces;

namespace RCD.GuardiaRelevo.Web.Controllers.Web
{
    [ApiController]
    [Route("api/web/guardia-relevo/[controller]")]
    [ApiExplorerSettings(GroupName = "web-guardia-relevo")]
    [Authorize(Roles = "Gerente, Supervisor")]
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet("resumen")]
        public async Task<ActionResult<DashboardResumenDto>> GetResumen()
        {
            var resumen = await _dashboardService.GetResumenAsync();
            return Ok(resumen);
        }

        [HttpGet("checklists-por-dia")]
        public async Task<ActionResult<List<ChecklistsPorDiaDto>>> GetChecklistsPorDia([FromQuery] int dias = 7)
        {
            var data = await _dashboardService.GetChecklistsPorDiaAsync(dias);
            return Ok(data);
        }

        [HttpGet("incidencias-por-estado")]
        public async Task<ActionResult<Dictionary<string, int>>> GetIncidenciasPorEstado()
        {
            var data = await _dashboardService.GetIncidenciasPorEstadoAsync();
            return Ok(data);
        }

        [HttpGet("incidencias-por-dia")]
        public async Task<ActionResult<List<IncidenciasPorDiaDto>>> GetIncidenciasPorDia([FromQuery] int dias = 30)
        {
            var data = await _dashboardService.GetIncidenciasPorDiaAsync(dias);
            return Ok(data);
        }
    }
}