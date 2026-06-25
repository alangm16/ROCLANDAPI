
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RCD.GuardiaRelevo.Application.DTOs;
using RCD.GuardiaRelevo.Application.Interfaces;
using RCD.Shared.Kernel.Exceptions;

namespace RCD.Mob.GuardiaRelevo.Web.Controllers
{
    [ApiController]
    [Route("api/mob/guardiarelevo")]
    [ApiExplorerSettings(GroupName = "mob-guardiarelevo")]
    [Authorize(Roles = "Guardia")]
    public class GuardiasController : ControllerBase
    {
        private readonly IPuntosService _puntosService;
        private readonly IChecklistService _checklistService;
        private readonly IIncidenciasService _incidenciasService;
        private readonly IFotosService _fotosService;

        public GuardiasController(
            IPuntosService puntosService,
            IChecklistService checklistService,
            IIncidenciasService incidenciasService,
            IFotosService fotosService)
        {
            _puntosService = puntosService;
            _checklistService = checklistService;
            _incidenciasService = incidenciasService;
            _fotosService = fotosService;
        }

        // ──────────────────────────────────────────────
        // PUNTOS
        // ──────────────────────────────────────────────

        /// <summary>
        /// Devuelve todos los puntos activos ordenados por Orden.
        /// La app los agrupa por categoría para llenar el formulario del rondín.
        /// </summary>
        [HttpGet("puntos/activos")]
        public async Task<ActionResult<List<PuntoDto>>> GetPuntosActivos()
        {
            var puntos = await _puntosService.GetActivosAsync();
            return Ok(puntos);
        }

        // ──────────────────────────────────────────────
        // CHECKLIST
        // ──────────────────────────────────────────────

        /// <summary>
        /// Guarda un nuevo rondín (entrante o saliente).
        /// El guardia se obtiene automáticamente del token.
        /// </summary>
        [HttpPost("checklist")]
        public async Task<ActionResult<GuardarChecklistResponseDto>> GuardarRondin([FromBody] GuardarChecklistDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var resultado = await _checklistService.GuardarAsync(dto);
            return Ok(resultado);
        }

        /// <summary>
        /// Historial de rondines.
        /// Si no se pasa idGuardia, retorna todos (útil para supervisores).
        /// </summary>
        [HttpGet("checklist/historial")]
        public async Task<ActionResult<List<ChecklistResumenDto>>> GetHistorial(
            [FromQuery] int? idGuardia,
            [FromQuery] DateTime? desde,
            [FromQuery] DateTime? hasta)
        {
            var historial = await _checklistService.GetHistorialAsync(idGuardia, desde, hasta);
            return Ok(historial);
        }

        /// <summary>
        /// Detalle completo de un rondín (cabecera + puntos).
        /// </summary>
        [HttpGet("checklist/{id}")]
        public async Task<ActionResult<ChecklistDetalleDto>> GetDetalle(int id)
        {
            try
            {
                var detalle = await _checklistService.GetDetalleAsync(id);
                return Ok(detalle);
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
        }

        // ──────────────────────────────────────────────
        // INCIDENCIAS
        // ──────────────────────────────────────────────

        /// <summary>
        /// Lista de incidencias.
        /// Por defecto muestra solo las no resueltas (resuelta=false).
        /// </summary>
        [HttpGet("incidencias")]
        public async Task<ActionResult<List<IncidenciaDto>>> GetIncidencias([FromQuery] bool? resuelta = false)
        {
            var incidencias = await _incidenciasService.GetAsync(resuelta);
            return Ok(incidencias);
        }

        /// <summary>
        /// Marca una incidencia como resuelta.
        /// </summary>
        [HttpPost("incidencias/{id}/resolver")]
        public async Task<IActionResult> ResolverIncidencia(int id)
        {
            try
            {
                await _incidenciasService.ResolverAsync(id);
                return Ok(new { mensaje = $"Incidencia {id} resuelta correctamente." });
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        // ──────────────────────────────────────────────
        // FOTOS
        // ──────────────────────────────────────────────

        /// <summary>
        /// Adjunta una foto a un checklist existente.
        /// </summary>
        [HttpPost("fotos")]
        public async Task<ActionResult<object>> AgregarFoto([FromBody] AgregarFotoDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                int idFoto = await _fotosService.AgregarAsync(dto);
                return Ok(new { idFoto, mensaje = "Foto guardada correctamente." });
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
        }

        /// <summary>
        /// Obtiene una foto por su Id y la devuelve como archivo de imagen.
        /// </summary>
        [HttpGet("fotos/{id}")]
        public async Task<IActionResult> GetFoto(int id)
        {
            try
            {
                var (foto, mimeType) = await _fotosService.GetAsync(id);
                return File(foto, mimeType);
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
        }

        [HttpGet("checklist/estado-dia")]
        public async Task<IActionResult> GetEstadoDia([FromQuery] string? fechaLocal = null)
        {
            DateOnly fecha;

            if (string.IsNullOrWhiteSpace(fechaLocal) ||
                !DateOnly.TryParseExact(fechaLocal, "yyyy-MM-dd",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out fecha))
            {
                // Fallback: fecha local del servidor (UTC-6)
                fecha = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(
                    DateTime.UtcNow,
                    TimeZoneInfo.FindSystemTimeZoneById("Central Standard Time")));
                // En Linux el id puede ser "America/Mexico_City" — ajusta si es necesario.
            }

            var resultado = await _checklistService.GetEstadoDiaAsync(fecha);
            return Ok(resultado);
        }
    }
}