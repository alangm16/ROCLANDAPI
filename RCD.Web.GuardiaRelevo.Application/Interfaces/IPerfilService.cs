// IPerfilService.cs
using RCD.Web.GuardiaRelevo.Application.DTOs.Perfil;

namespace RCD.Web.GuardiaRelevo.Application.Interfaces;

public interface IPerfilService
{
    Task<PerfilResponse> GetByIdAsync(int id, CancellationToken ct = default);
    Task<PerfilResponse> GetBySuperAdminUsuarioIdAsync(int superAdminUsuarioId, CancellationToken ct = default);
    Task<IReadOnlyList<PerfilSummaryResponse>> GetActivosAsync(string? turno = null, CancellationToken ct = default);
    Task<PerfilResponse> CrearAsync(CrearPerfilRequest request, CancellationToken ct = default);
    Task<PerfilResponse> ActualizarAsync(int id, ActualizarPerfilRequest request, CancellationToken ct = default);
    Task DesactivarAsync(int id, CancellationToken ct = default);
}