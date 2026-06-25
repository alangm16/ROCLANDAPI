using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RCD.TruckCheck.Application.DTOs;
using RCD.TruckCheck.Application.DTOs.ViewsDtos;
using RCD.TruckCheck.Application.Interfaces;

namespace RCD.TruckCheck.Web.Controllers.Web
{
    [ApiController]
    [Route("api/web/truckcheck/[controller]")]
    [ApiExplorerSettings(GroupName = "web-truckcheck")]
    [Authorize]
    public class MantenimientoController : ControllerBase
    {
        private readonly IMantenimientoService _mantenimientoService;

        public MantenimientoController(IMantenimientoService mantenimientoService)
        {
            _mantenimientoService = mantenimientoService;
        }

        // ─────────────────────────────────────────────────────────────
        // TIPOS DE MANTENIMIENTO (solo Gerente puede crear/actualizar)
        // ─────────────────────────────────────────────────────────────

        [HttpGet("tipos")]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<ActionResult<IEnumerable<TipoMantenimientoDto>>> GetTipos([FromQuery] bool soloActivos = true)
        {
            var tipos = await _mantenimientoService.GetTiposAsync(soloActivos);
            return Ok(tipos);
        }

        [HttpGet("tipos/{id}")]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<ActionResult<TipoMantenimientoDto>> GetTipoById(int id)
        {
            try
            {
                var tipo = await _mantenimientoService.GetTipoByIdAsync(id);
                return Ok(tipo);
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { mensaje = $"Tipo de mantenimiento con ID {id} no encontrado." });
            }
        }

        [HttpPost("tipos")]
        [Authorize(Roles = "Gerente")]
        public async Task<ActionResult<TipoMantenimientoDto>> CrearTipo([FromBody] CrearTipoMantenimientoDto dto)
        {
            try
            {
                var tipo = await _mantenimientoService.CrearTipoAsync(dto);
                return CreatedAtAction(nameof(GetTipoById), new { id = tipo.Id }, tipo);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        [HttpPut("tipos/{id}")]
        [Authorize(Roles = "Gerente")]
        public async Task<IActionResult> ActualizarTipo(int id, [FromBody] ActualizarTipoMantenimientoDto dto)
        {
            try
            {
                var tipo = await _mantenimientoService.ActualizarTipoAsync(id, dto);
                return Ok(tipo);
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { mensaje = $"Tipo de mantenimiento con ID {id} no encontrado." });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        // ─────────────────────────────────────────────────────────────
        // PROGRAMAS DE MANTENIMIENTO (solo Gerente puede crear/actualizar)
        // ─────────────────────────────────────────────────────────────

        [HttpGet("programas")]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<ActionResult<IEnumerable<ProgramaMantenimientoDto>>> GetProgramas([FromQuery] bool soloActivos = true)
        {
            var programas = await _mantenimientoService.GetProgramasAsync(soloActivos);
            return Ok(programas);
        }

        [HttpGet("programas/vehiculo/{idVehiculo}")]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<ActionResult<IEnumerable<ProgramaMantenimientoDto>>> GetProgramasByVehiculo(int idVehiculo)
        {
            var programas = await _mantenimientoService.GetProgramasByVehiculoAsync(idVehiculo);
            return Ok(programas);
        }

        [HttpGet("programas/{id}")]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<ActionResult<ProgramaMantenimientoDto>> GetProgramaById(int id)
        {
            try
            {
                var programa = await _mantenimientoService.GetProgramaByIdAsync(id);
                return Ok(programa);
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { mensaje = $"Programa de mantenimiento con ID {id} no encontrado." });
            }
        }

        [HttpPost("programas")]
        [Authorize(Roles = "Gerente")]
        public async Task<ActionResult<ProgramaMantenimientoDto>> CrearPrograma([FromBody] CrearProgramaMantenimientoDto dto)
        {
            try
            {
                var programa = await _mantenimientoService.CrearProgramaAsync(dto);
                return CreatedAtAction(nameof(GetProgramaById), new { id = programa.Id }, programa);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        [HttpPut("programas/{id}")]
        [Authorize(Roles = "Gerente")]
        public async Task<IActionResult> ActualizarPrograma(int id, [FromBody] ActualizarProgramaMantenimientoDto dto)
        {
            try
            {
                var programa = await _mantenimientoService.ActualizarProgramaAsync(id, dto);
                return Ok(programa);
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { mensaje = $"Programa de mantenimiento con ID {id} no encontrado." });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        // ─────────────────────────────────────────────────────────────
        // HISTORIAL DE MANTENIMIENTOS (Supervisor y Gerente)
        // ─────────────────────────────────────────────────────────────

        [HttpGet("historial")]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<ActionResult<IEnumerable<MantenimientoDto>>> GetHistorial([FromQuery] FiltroHistorialMantenimientoDto filtros)
        {
            var historial = await _mantenimientoService.GetHistorialAsync(filtros);
            return Ok(historial);
        }

        [HttpGet("historial/{id}")]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<ActionResult<MantenimientoDto>> GetMantenimientoById(int id)
        {
            try
            {
                var mantenimiento = await _mantenimientoService.GetMantenimientoByIdAsync(id);
                return Ok(mantenimiento);
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { mensaje = $"Mantenimiento con ID {id} no encontrado." });
            }
        }

        [HttpPost("mantenimientos")]
        [Authorize(Roles = "Gerente, Supervisor")] // Supervisor es quien normalmente registra
        public async Task<ActionResult<MantenimientoDto>> RegistrarMantenimiento([FromBody] CrearMantenimientoDto dto)
        {
            try
            {
                var mantenimiento = await _mantenimientoService.RegistrarMantenimientoAsync(dto);
                return CreatedAtAction(nameof(GetMantenimientoById), new { id = mantenimiento.Id }, mantenimiento);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { mensaje = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        [HttpPut("mantenimientos/{id}")]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<IActionResult> ActualizarMantenimiento(int id, [FromBody] ActualizarMantenimientoDto dto)
        {
            try
            {
                var mantenimiento = await _mantenimientoService.ActualizarMantenimientoAsync(id, dto);
                return Ok(mantenimiento);
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { mensaje = $"Mantenimiento con ID {id} no encontrado." });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        // ─────────────────────────────────────────────────────────────
        // VISTAS DE ANÁLISIS (lectura, Supervisor y Gerente)
        // ─────────────────────────────────────────────────────────────

        [HttpGet("viajes")]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<ActionResult<IEnumerable<TruckViajeDto>>> GetViajes(
            [FromQuery] int? idVehiculo,
            [FromQuery] DateTime? fechaDesde,
            [FromQuery] DateTime? fechaHasta)
        {
            var viajes = await _mantenimientoService.GetViajesAsync(idVehiculo, fechaDesde, fechaHasta);
            return Ok(viajes);
        }

        [HttpGet("rendimiento")]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<ActionResult<IEnumerable<TruckRendimientoDto>>> GetRendimiento([FromQuery] int? idVehiculo = null)
        {
            var rendimiento = await _mantenimientoService.GetRendimientoAsync(idVehiculo);
            return Ok(rendimiento);
        }

        [HttpGet("alertas-mantenimiento")]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<ActionResult<IEnumerable<TruckAlertaMantenimientoDto>>> GetAlertasMantenimiento(
            [FromQuery] int? idVehiculo = null,
            [FromQuery] string? estado = null)
        {
            var alertas = await _mantenimientoService.GetAlertasMantenimientoAsync(idVehiculo, estado);
            return Ok(alertas);
        }

        [HttpGet("alertas-km-anomalo")]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<ActionResult<IEnumerable<TruckAlertaKmAnomaloDto>>> GetAlertasKmAnomalo([FromQuery] int? idVehiculo = null)
        {
            var alertas = await _mantenimientoService.GetAlertasKmAnomaloAsync(idVehiculo);
            return Ok(alertas);
        }
    }
}