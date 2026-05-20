using RCD.Web.GuardiaRelevo.Application.DTOs.AsignacionBase;

namespace RCD.Web.GuardiaRelevo.Application.Interfaces;

public interface IAsignacionBaseService
{
    Task<AsignacionBaseResponse> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<AsignacionBaseSummaryResponse>> GetVigentesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<AsignacionBaseResponse>> GetPorTurnoAsync(int configTurnoId, CancellationToken ct = default);
    Task<AsignacionBaseResponse> CrearAsync(CrearAsignacionBaseRequest request, int? creadoPor = null, CancellationToken ct = default);
    Task<AsignacionBaseResponse> ActualizarAsync(int id, ActualizarAsignacionBaseRequest request, CancellationToken ct = default);
    Task DesactivarAsync(int id, CancellationToken ct = default);
}