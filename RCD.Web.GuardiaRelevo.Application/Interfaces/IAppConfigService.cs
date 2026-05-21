using RCD.Web.GuardiaRelevo.Application.DTOs;

namespace RCD.Web.GuardiaRelevo.Application.Interfaces;

/// <summary>
/// Servicio para la configuración global del módulo de relevo.
/// Corresponde a la tabla TBL_ROCLAND_RELEVO_CONFIG_APP y al SP_INFO_MODO.
/// </summary>
public interface IAppConfigService
{
    /// <summary>Obtiene la configuración actual (única fila, Id = 1).</summary>
    Task<ConfiguracionAppResponse> GetConfiguracionAsync(CancellationToken ct = default);

    /// <summary>Actualiza la configuración. Solo se puede modificar la fila Id=1.</summary>
    Task<ConfiguracionAppResponse> UpdateConfiguracionAsync(UpdateConfiguracionAppRequest request, CancellationToken ct = default);

    /// <summary>Obtiene un diagnóstico rápido del sistema (modo, offset, guardias, ventanas horarias).</summary>
    Task<InfoModoResponse> GetInfoModoAsync(CancellationToken ct = default);
}