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
    public class ChoferesController : ControllerBase
    {
        private readonly IChoferService _choferService;

        public ChoferesController(IChoferService choferService)
        {
            _choferService = choferService;
        }

        // GET: api/truckcheck/choferes
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ChoferResponseDto>>> ObtenerTodos()
        {
            // Abierto a cualquier usuario autenticado (incluido el Guardia) 
            // para poder cargar el catálogo o autocompletado en la app móvil.
            var choferes = await _choferService.ObtenerTodosActivosAsync();
            return Ok(choferes); // HTTP 200
        }

        // GET: api/truckcheck/choferes/5
        [HttpGet("{id}")]
        public async Task<ActionResult<ChoferResponseDto>> ObtenerPorId(int id)
        {
            var chofer = await _choferService.ObtenerChoferPorIdAsync(id);

            if (chofer == null)
                return NotFound(new { mensaje = $"El chofer con ID {id} no existe." }); // HTTP 404

            return Ok(chofer); // HTTP 200
        }

        // POST: api/truckcheck/choferes
        [HttpPost]
        [Authorize(Roles = "Gerente, Supervisor")] // 🔒 Nivel 2: Solo perfiles administrativos
        public async Task<IActionResult> Crear([FromBody] CrearChoferRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState); // HTTP 400

            int nuevoId = await _choferService.CrearChoferAsync(request);

            // HTTP 201: Creado exitosamente
            return CreatedAtAction(nameof(ObtenerPorId), new { id = nuevoId }, new { id = nuevoId, mensaje = "Chofer creado exitosamente." });
        }

        // PUT: api/truckcheck/choferes/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Gerente, Supervisor")]
        public async Task<IActionResult> Actualizar(int id, [FromBody] ActualizarChoferRequestDto request)
        {
            if (id != request.Id)
                return BadRequest(new { mensaje = "El ID de la URL no coincide con el cuerpo de la solicitud." });

            bool actualizado = await _choferService.ActualizarChoferAsync(request);

            if (!actualizado)
                return NotFound(new { mensaje = "El chofer no fue encontrado para su actualización." });

            return NoContent(); // HTTP 204: Operación exitosa sin contenido de retorno
        }

        // PATCH: api/truckcheck/choferes/5/estado
        [HttpPatch("{id}/estado")]
        [Authorize(Roles = "Gerente, Supervisor")] // Solo los jefes pueden dar de baja a un chofer
        public async Task<IActionResult> CambiarEstado(int id, [FromBody] ActualizarEstadoChoferRequestDto request)
        {
            if (id != request.Id)
                return BadRequest(new { mensaje = "El ID de la URL no coincide con el cuerpo de la solicitud." });

            bool actualizado = await _choferService.ActualizarEstadoChoferAsync(request);

            if (!actualizado)
                return NotFound(new { mensaje = "El chofer no fue encontrado." });

            return NoContent(); // HTTP 204
        }
    }
}