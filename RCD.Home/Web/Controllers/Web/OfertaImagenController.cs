using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RCD.Home.Application.DTOs;
using RCD.Home.Application.Interfaces;

namespace RCD.Home.Web.Controllers.Web
{
    [ApiController]
    [Route("api/web/home/[controller]")]
    [ApiExplorerSettings(GroupName = "web-home")]
    public class OfertaImagenController : ControllerBase
    {
        private readonly IOfertaImagenService _ofertaImagenService;

        public OfertaImagenController(IOfertaImagenService ofertaImagenService)
        {
            _ofertaImagenService = ofertaImagenService;
        }

        // ── Panel de marketing (requiere token) ─────────────────────────────

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetAll()
        {
            var imagenes = await _ofertaImagenService.GetAllAsync();
            return Ok(imagenes);
        }

        [HttpPost]
        [Authorize]
        [RequestSizeLimit(5 * 1024 * 1024)] // 5 MB, alineado al límite del storage service
        public async Task<IActionResult> Upload([FromForm] OfertaImagenUploadDto dto)
        {
            try
            {
                var imagen = await _ofertaImagenService.UploadAsync(dto);
                return Ok(imagen);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        [HttpDelete("{id:int}")]
        [Authorize]
        public async Task<IActionResult> Delete(int id)
        {
            await _ofertaImagenService.DeleteAsync(id);
            return Ok(new { success = true });
        }

        [HttpPut("reordenar")]
        [Authorize]
        public async Task<IActionResult> Reordenar([FromBody] OfertaImagenReordenDto dto)
        {
            await _ofertaImagenService.ReordenarAsync(dto);
            return Ok(new { success = true });
        }

        // ── Landing público (sin token) ─────────────────────────────────────

        [HttpGet("publico")]
        [AllowAnonymous]
        public async Task<IActionResult> GetActivas()
        {
            var imagenes = await _ofertaImagenService.GetActivasAsync();
            return Ok(imagenes);
        }

        [HttpPut("visibilidad")]
        [Authorize]
        public async Task<IActionResult> ActualizarVisibilidad([FromBody] OfertaImagenVisibilidadDto dto)
        {
            try
            {
                var imagen = await _ofertaImagenService.ActualizarVisibilidadAsync(dto);
                return Ok(imagen);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                var imagen = await _ofertaImagenService.GetByIdAsync(id);
                return Ok(imagen);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
        }

        [HttpPut ("datos")]
        [Authorize]
        public async Task<IActionResult> ActualizarDatos([FromBody] OfertaImagenUpdateDto dto)
        {
            try
            {
                var imagen = await _ofertaImagenService.UpdateDatosAsync(dto);
                return Ok(imagen);
            }
            catch (KeyNotFoundException ex )
            {
                return NotFound(new { mensaje = ex.Message });
            }
        }
    }
}