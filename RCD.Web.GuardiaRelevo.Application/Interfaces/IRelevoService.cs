// IRelevoService.cs
using RCD.Web.GuardiaRelevo.Application.DTOs.Common;
using RCD.Web.GuardiaRelevo.Application.DTOs.Relevo;

namespace RCD.Web.GuardiaRelevo.Application.Interfaces;

public interface IRelevoService
{
    Task<RelevoDetalleResponse> GetDetalleAsync(int id, CancellationToken ct = default);
    Task<RelevoHoyResponse?> GetHoyAsync(int configTurnoId, CancellationToken ct = default);
    Task<PagedResult<RelevoListResponse>> GetPagedAsync(FiltrarRelevosRequest filtro, CancellationToken ct = default);
    Task<RelevoDetalleResponse> CrearAsync(CrearRelevoRequest request, CancellationToken ct = default);
    Task<RelevoDetalleResponse> ActualizarEstadoAsync(int id, ActualizarEstadoRelevoRequest request, CancellationToken ct = default);
    Task SincronizarEstadoAsync(int relevoId, CancellationToken ct = default);
    Task<RelevoDetalleResponse> AsegurarRelevoHoyAsync(int configTurnoId, CancellationToken ct = default);
    Task<RelevoActivoGuardiaResponse> ObtenerRelevoActivoParaGuardiaAsync(
    int perfilId,
    CancellationToken ct = default);
}