using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RCD.Web.TruckCheck.Application.DTOs;
using RCD.Web.TruckCheck.Application.Interfaces;

namespace RCD.Mob.TruckCheck.Web.Controllers
{
    [ApiController]
    [Route("api/mob/truckcheck/[controller]")]
    [ApiExplorerSettings(GroupName = "mob-truckcheck")]
    [Authorize(Roles = "Guardia")] 
    public class GuardiasController : ControllerBase
    {
        private readonly IChecklistService _checklistService;

        public GuardiasController(IChecklistService checklistService)
        {
            _checklistService = checklistService;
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