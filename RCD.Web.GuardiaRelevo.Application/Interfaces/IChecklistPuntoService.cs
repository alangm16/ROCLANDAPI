// IChecklistPuntoService.cs
using RCD.Web.GuardiaRelevo.Application.DTOs.ChecklistPunto;

namespace RCD.Web.GuardiaRelevo.Application.Interfaces;

public interface IChecklistPuntoService
{
    Task<ChecklistPuntoResponse> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<ChecklistPuntoResponse>> GetActivosAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ChecklistPuntosPorCategoriaResponse>> GetAgrupadosPorCategoriaAsync(CancellationToken ct = default);
    Task<ChecklistPuntoResponse> CrearAsync(CrearChecklistPuntoRequest request, CancellationToken ct = default);
    Task<ChecklistPuntoResponse> ActualizarAsync(int id, ActualizarChecklistPuntoRequest request, CancellationToken ct = default);
    Task ReordenarAsync(ReordenarChecklistPuntosRequest request, CancellationToken ct = default);
    Task DesactivarAsync(int id, CancellationToken ct = default);
}