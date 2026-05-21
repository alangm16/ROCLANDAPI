using RCD.Web.GuardiaRelevo.Application.DTOs;

namespace RCD.Web.GuardiaRelevo.Application.Interfaces;

public interface ITurnoConfiguracionService
{
    // --- ConfigTurno ---
    Task<ConfigTurnoResponse> GetConfigTurnoByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<ConfigTurnoSummaryResponse>> GetConfigTurnosActivosAsync(CancellationToken ct = default);
    Task<ConfigTurnoResponse> CrearConfigTurnoAsync(CrearConfigTurnoRequest request, CancellationToken ct = default);
    Task<ConfigTurnoResponse> ActualizarConfigTurnoAsync(int id, ActualizarConfigTurnoRequest request, CancellationToken ct = default);
    Task DesactivarConfigTurnoAsync(int id, CancellationToken ct = default);

    // --- AsignacionBase ---
    Task<AsignacionBaseResponse> GetAsignacionBaseByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<AsignacionBaseSummaryResponse>> GetAsignacionesVigentesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<AsignacionBaseResponse>> GetAsignacionesPorTurnoAsync(int configTurnoId, CancellationToken ct = default);
    Task<AsignacionBaseResponse> CrearAsignacionBaseAsync(CrearAsignacionBaseRequest request, int? creadoPor = null, CancellationToken ct = default);
    Task<AsignacionBaseResponse> ActualizarAsignacionBaseAsync(int id, ActualizarAsignacionBaseRequest request, CancellationToken ct = default);
    Task DesactivarAsignacionBaseAsync(int id, CancellationToken ct = default);
}