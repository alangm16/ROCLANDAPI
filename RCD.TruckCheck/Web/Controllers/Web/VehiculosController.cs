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
    public class VehiculosController : ControllerBase
    {
        private readonly IVehiculoService _vehiculoService;

        public VehiculosController(IVehiculoService vehiculoService)
        {
            _vehiculoService = vehiculoService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<VehiculoResponseDto>>> ObtenerTodos()
        {
            var vehiculos = await _vehiculoService.ObtenerTodosActivosAsync();
            return Ok(vehiculos);
        }

        [HttpGet("id{id}")]
        public async Task<ActionResult<VehiculoResponseDto>> ObtenerPorId(int id)
        {
            var vehiculo = await _vehiculoService.ObtenerVehiculoPorIdAsync(id);
            if (vehiculo == null)
                return NotFound(new { mensaje = $"El vehiculo con ID {id} no fue encontrado" });
            return Ok(vehiculo);
        }

        // POST: api/truckcheck/vehiculos
        [HttpPost]
        [Authorize(Roles = "Gerente, Supervisor")] // 🔒 Nivel 2: Restricción de Jerarquía
        public async Task<IActionResult> Crear([FromBody] CrearVehiculoRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState); // HTTP 400 si el DTO viene mal formado

            int nuevoId = await _vehiculoService.CrearVehiculoAsync(request);

            // Devuelve un HTTP 201 (Created) e indica dónde se puede consultar el nuevo recurso
            return CreatedAtAction(nameof(ObtenerPorId), new { id = nuevoId }, new { id = nuevoId, mensaje = "Vehículo creado exitosamente." });
        }

        // PUT: api/truckcheck/vehiculos/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<IActionResult> Actualizar(int id, [FromBody] ActualizarVehiculoRequestDto request)
        {
            // Validamos que el ID de la URL coincida con el ID del cuerpo (seguridad básica)
            if (id != request.Id)
                return BadRequest(new { mensaje = "El ID de la ruta no coincide con el ID del formulario." });

            bool actualizado = await _vehiculoService.ActualizarVehiculoAsync(request);

            if (!actualizado)
                return NotFound(new { mensaje = "Vehículo no encontrado." });

            return NoContent(); // HTTP 204: Todo salió bien, no hay datos extra que devolver
        }

        // PATCH: api/truckcheck/vehiculos/5/estado
        [HttpPatch("{id}/estado")]
        [Authorize(Roles = "Gerente, Supervisor")] // Solo los jefes pueden dar de baja
        public async Task<IActionResult> CambiarEstado(int id, [FromBody] ActualizarEstadoVehiculoRequestDto request)
        {
            if (id != request.Id)
                return BadRequest(new { mensaje = "El ID de la ruta no coincide con el cuerpo." });

            bool actualizado = await _vehiculoService.ActualizarEstadoVehiculoAsync(request);

            if (!actualizado)
                return NotFound(new { mensaje = "Vehículo no encontrado." });

            return NoContent(); // HTTP 204
        }

        [HttpGet("pueden-entrar")]
        [Authorize(Roles = "Supervisor, Gerente")]
        public async Task<ActionResult<IEnumerable<TruckPuedeEntrar>>> ObtenerTrucksPuedenEntrar()
        {
            var result = await _vehiculoService.ObtenerTrucksFueraAsync();
            return Ok(result);
        }

        [HttpGet("pueden-salir")]
        [Authorize(Roles = "Supervisor, Gerente")]
        public async Task<ActionResult<IEnumerable<TruckPuedeSalir>>> ObtenerTrucksPuedenSalir()
        {
            var result = await _vehiculoService.ObtenerTrucksDentroAsync();
            return Ok(result);
        }

    }
}