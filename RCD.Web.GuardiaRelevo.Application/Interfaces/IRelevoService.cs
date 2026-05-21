using RCD.Web.GuardiaRelevo.Application.DTOs;

namespace RCD.Web.GuardiaRelevo.Application.Interfaces;

public interface IRelevoService
{
    // --- Relevo ---
    Task<RelevoDetalleResponse> GetRelevoDetalleAsync(int id, CancellationToken ct = default);
    Task<RelevoHoyResponse?> GetRelevoHoyAsync(int configTurnoId, CancellationToken ct = default);
    Task<PagedResult<RelevoListResponse>> GetRelevosPagedAsync(FiltrarRelevosRequest filtro, CancellationToken ct = default);
    Task<RelevoDetalleResponse> CrearRelevoAsync(CrearRelevoRequest request, CancellationToken ct = default);
    Task<RelevoDetalleResponse> ActualizarEstadoRelevoAsync(int id, ActualizarEstadoRelevoRequest request, CancellationToken ct = default);
    Task SincronizarEstadoRelevoAsync(int relevoId, CancellationToken ct = default);
    Task<RelevoDetalleResponse> AsegurarRelevoHoyAsync(int configTurnoId, CancellationToken ct = default);
    Task<RelevoActivoGuardiaResponse> ObtenerRelevoActivoParaGuardiaAsync(int perfilId, CancellationToken ct = default);

    // --- Participante ---
    Task<ParticipanteResponse> GetParticipanteDetalleAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<ParticipanteResponse>> GetParticipantesPorRelevoAsync(int relevoId, CancellationToken ct = default);
    Task<ParticipanteResponse> AsignarParticipanteAsync(AsignarParticipanteRequest request, CancellationToken ct = default);
    Task<ParticipanteResponse> IniciarParticipanteAsync(int id, IniciarParticipanteRequest request, CancellationToken ct = default);
    Task<ParticipanteResponse> CerrarParticipanteAsync(int id, CerrarParticipanteRequest request, CancellationToken ct = default);
    Task ExpirarParticipanteAsync(int id, CancellationToken ct = default);
    Task<ParticipanteResponse> AsegurarOParticipanteAsync(int relevoId, int perfilId, string rol, CancellationToken ct = default);
}