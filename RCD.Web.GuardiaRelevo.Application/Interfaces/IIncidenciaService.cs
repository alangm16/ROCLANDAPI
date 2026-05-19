// IIncidenciaService.cs
using RCD.Web.GuardiaRelevo.Application.DTOs.Common;
using RCD.Web.GuardiaRelevo.Application.DTOs.Incidencia;

namespace RCD.Web.GuardiaRelevo.Application.Interfaces;

public interface IIncidenciaService
{
    Task<IncidenciaResponse> GetDetalleAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<IncidenciaResponse>> GetPorRelevoAsync(int relevoId, CancellationToken ct = default);
    Task<PagedResult<IncidenciaListResponse>> GetPagedAsync(FiltrarIncidenciasRequest filtro, CancellationToken ct = default);
    Task<IncidenciaResponse> CrearAsync(CrearIncidenciaRequest request, CancellationToken ct = default);
    Task<IncidenciaResponse> ActualizarAsync(int id, ActualizarIncidenciaRequest request, CancellationToken ct = default);
    Task<IncidenciaResponse> ResolverAsync(int id, ResolverIncidenciaRequest request, CancellationToken ct = default);
}