using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RCD.Web.GuardiaRelevo.Application.DTOs;
using RCD.Web.GuardiaRelevo.Application.Interfaces;

namespace RCD.Mob.GuardiaRelevo.Web.Controllers;

[ApiController]
[Route("api/mob/guardiarelevo/[controller]")]
[ApiExplorerSettings(GroupName = "mobile-guardiarelevo")]
[Authorize(Policy = "GuardiaRelevoMobilePolicy")]
public class ChecklistController : ControllerBase
{
    private readonly IChecklistService _checklistService;
    private readonly ILogger<ChecklistController> _logger;

    public ChecklistController(IChecklistService checklistService, ILogger<ChecklistController> logger)
    {
        _checklistService = checklistService;
        _logger = logger;
    }

    // ── GET /checklist/puntos ────────────────────────────────────────────────
    [HttpGet("puntos")]
    public async Task<IActionResult> GetPuntosAgrupados(CancellationToken ct)
    {
        var puntos = await _checklistService.GetPuntosAgrupadosPorCategoriaAsync(ct);
        return Ok(puntos);
    }

    // ── GET /checklist/respuestas/{participanteId} ───────────────────────────
    [HttpGet("respuestas/{participanteId:int}")]
    public async Task<IActionResult> GetRespuestasPorParticipante(int participanteId, CancellationToken ct)
    {
        var respuestas = await _checklistService.GetRespuestasPorParticipanteAsync(participanteId, ct);
        return Ok(respuestas);
    }

    // ── GET /checklist/discrepancias/{relevoId} ──────────────────────────────
    [HttpGet("discrepancias/{relevoId:int}")]
    public async Task<IActionResult> GetDiscrepancias(int relevoId, CancellationToken ct)
    {
        var discrepancias = await _checklistService.GetDiscrepanciasPorRelevoAsync(relevoId, ct);
        return Ok(discrepancias);
    }
}