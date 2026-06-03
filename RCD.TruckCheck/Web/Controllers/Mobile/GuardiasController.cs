using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RCD.TruckCheck.Application.DTOs;
using RCD.TruckCheck.Application.Interfaces;
using RCD.TruckCheck.Application.DTOs.ViewsDtos;
using System.Runtime.CompilerServices;

namespace RCD.TruckCheck.Web.Controllers.Mob
{
    [ApiController]
    [Route("api/mob/truckcheck/[controller]")]
    [ApiExplorerSettings(GroupName = "mob-truckcheck")]
    [Authorize(Roles = "Guardia")] 
    public class GuardiasController : ControllerBase
    {
        private readonly IChecklistService _checklistService;
        private readonly IVehiculoService _vehiculoService;

        public GuardiasController(IChecklistService checklistService, IVehiculoService vehiculoService)
        {
            _checklistService = checklistService;
            _vehiculoService = vehiculoService;
        }

        /// <summary>
        /// Descarga todos los catálogos necesarios para llenar los Pickers y armar 
        /// el diagrama de daños interactivo en la app móvil.
        /// </summary>
        [HttpGet("catalogos")]
        public async Task<ActionResult<CatalogosMobileResponseDto>> ObtenerCatalogosOperativos()
        {
            var respuesta = await _checklistService.ObtenerCatalogosParaMovilAsync();

            return Ok(respuesta);
        }

        [HttpGet("vehiculosDentro")]
        public async Task<ActionResult<List<TruckPuedeSalir>>> ObtenerVehiculosDentro()
        {
            var respuesta = await _vehiculoService.ObtenerTrucksDentroAsync();
            return Ok(respuesta);
        }

        [HttpGet("vehiculosFuera")]
        public async Task<ActionResult<List<TruckPuedeSalir>>> ObtenerVehiculosFuera()
        {
            var respuesta = await _vehiculoService.ObtenerTrucksFueraAsync();
            return Ok(respuesta);
        }

        /// <summary>
        /// Recibe el formulario completo del guardia (incluyendo la lista de daños) 
        /// y lo envía a la base de datos.
        /// </summary>
        [HttpPost("checklist")]
        public async Task<IActionResult> RegistrarMovimiento([FromBody] CrearChecklistRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            int nuevoId = await _checklistService.CrearChecklistAsync(request);

            return Ok(new
            {
                id = nuevoId,
                mensaje = $"El movimiento de {request.TipoRegistro} fue registrado correctamente."
            });
        }
    }
}