// IConfigTurnoService.cs
using RCD.Web.GuardiaRelevo.Application.DTOs.ConfigTurno;

namespace RCD.Web.GuardiaRelevo.Application.Interfaces;

public interface IConfigTurnoService
{
    Task<ConfigTurnoResponse> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<ConfigTurnoSummaryResponse>> GetActivosAsync(CancellationToken ct = default);
    Task<ConfigTurnoResponse> CrearAsync(CrearConfigTurnoRequest request, CancellationToken ct = default);
    Task<ConfigTurnoResponse> ActualizarAsync(int id, ActualizarConfigTurnoRequest request, CancellationToken ct = default);
    Task DesactivarAsync(int id, CancellationToken ct = default);
}