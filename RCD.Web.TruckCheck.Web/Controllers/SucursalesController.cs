using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RCD.Web.TruckCheck.Application.DTOs;
using RCD.Web.TruckCheck.Application.Interfaces;

namespace RCD.Web.TruckCheck.Web.Controllers
{
    [ApiController]
    [Route("api/web/truckcheck/[controller]")]
    [ApiExplorerSettings(GroupName = "web-truckcheck")]
    [Authorize]
    public class SucursalesController : ControllerBase
    {
        private readonly ISucursalService _sucursalService;

        public SucursalesController(ISucursalService sucursalService)
        {
            _sucursalService = sucursalService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<SucursalResponseDto>>> ObtenerTodas()
        {
            var sucursales = await _sucursalService.ObtenerTodasActivasAsync();
            return Ok(sucursales);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<SucursalResponseDto>> ObtenerPorId(int id)
        {
            var sucursal = await _sucursalService.ObtenerSucursalPorIdAsync(id);
            if (sucursal == null)
                return NotFound(new { mensaje = $"La sucursal con ID {id} no existe." });

            return Ok(sucursal);
        }

        [HttpPost]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<IActionResult> Crear([FromBody] CrearSucursalRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            int nuevaId = await _sucursalService.CrearSucursalAsync(request);
            return CreatedAtAction(nameof(ObtenerPorId), new { id = nuevaId }, new { id = nuevaId, mensaje = "Sucursal creada exitosamente." });
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<IActionResult> Actualizar(int id, [FromBody] ActualizarSucursalRequestDto request)
        {
            if (id != request.Id)
                return BadRequest(new { mensaje = "El ID de la URL no coincide con el cuerpo de la solicitud." });

            bool actualizado = await _sucursalService.ActualizarSucursalAsync(request);
            if (!actualizado)
                return NotFound(new { mensaje = "La sucursal no fue encontrada para su actualización." });

            return NoContent();
        }

        [HttpPatch("{id}/estado")]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<IActionResult> CambiarEstado(int id, [FromBody] ActualizarEstadoSucursalRequestDto request)
        {
            if (id != request.Id)
                return BadRequest(new { mensaje = "El ID de la URL no coincide con el cuerpo de la solicitud." });

            bool actualizado = await _sucursalService.ActualizarEstadoSucursalAsync(request);
            if (!actualizado)
                return NotFound(new { mensaje = "La sucursal no fue encontrada." });

            return NoContent();
        }
    }
}
