using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RCD.Web.GuardiaRelevo.Web.Responses;
using RCD.Shared.Kernel.Interfaces;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Application.DTOs;

namespace RCD.Web.GuardiaRelevo.Web.Controllers;

[ApiController]
[Route("api/guardia-relevo/[controller]")]
[ApiExplorerSettings(GroupName = "web-guardiarelevo")]
[Authorize(Roles = "Gerente, Supervisor")]
public class AppConfigController : ControllerBase
{
    private readonly IAppConfigService _service;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<AppConfigController> _logger;

    public AppConfigController(
        IAppConfigService service,
        ICurrentUserService currentUser,
        ILogger<AppConfigController> logger)
    {
        _service = service;
        _currentUser = currentUser;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<ConfiguracionAppResponse>>> GetConfiguracion(CancellationToken ct)
    {
        try
        {
            var result = await _service.GetConfiguracionAsync(ct);
            return Ok(ApiResponse<ConfiguracionAppResponse>.Ok(result));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error obteniendo configuración de la app");
            return StatusCode(500, ApiResponse<ConfiguracionAppResponse>.Error("Error interno."));
        }
    }

    [HttpPut]
    [Authorize(Roles = "Gerente")]
    public async Task<ActionResult<ApiResponse<ConfiguracionAppResponse>>> UpdateConfiguracion(
        [FromBody] UpdateConfiguracionAppRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<ConfiguracionAppResponse>.Error("Datos inválidos", ModelStateErrors()));

        try
        {
            var result = await _service.UpdateConfiguracionAsync(request, ct);
            return Ok(ApiResponse<ConfiguracionAppResponse>.Ok(result));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error actualizando configuración de la app");
            return StatusCode(500, ApiResponse<ConfiguracionAppResponse>.Error("Error interno."));
        }
    }

    [HttpGet("info-modo")]
    public async Task<ActionResult<ApiResponse<InfoModoResponse>>> GetInfoModo(CancellationToken ct)
    {
        try
        {
            var result = await _service.GetInfoModoAsync(ct);
            return Ok(ApiResponse<InfoModoResponse>.Ok(result));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error obteniendo InfoModo");
            return StatusCode(500, ApiResponse<InfoModoResponse>.Error("Error interno."));
        }
    }

    private List<string> ModelStateErrors() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
}