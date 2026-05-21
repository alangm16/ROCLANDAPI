using RCD.Web.GuardiaRelevo.Application.DTOs;

namespace RCD.Web.GuardiaRelevo.Application.Interfaces;

public interface IPerfilService
{
    // --- Perfil CRUD ---
    Task<PerfilResponse> GetByIdAsync(int id, CancellationToken ct = default);
    Task<PerfilResponse> GetBySuperAdminUsuarioIdAsync(int superAdminUsuarioId, CancellationToken ct = default);
    Task<IReadOnlyList<UsuarioSuperAdminAsignadoDto>> GetUsuariosAsignadosAProyectoAsync(CancellationToken ct = default);
    Task<IReadOnlyList<PerfilSummaryResponse>> GetActivosAsync(string? turno = null, CancellationToken ct = default);
    Task<PerfilResponse> CrearAsync(CrearPerfilRequest request, CancellationToken ct = default);
    Task<PerfilResponse> ActualizarAsync(int id, ActualizarPerfilRequest request, CancellationToken ct = default);
    Task DesactivarAsync(int id, CancellationToken ct = default);

    // --- Auth ---
    Task<PerfilContextoDto?> ObtenerPerfilContextoAsync(int superAdminUsuarioId);
}