using RCD.Web.GuardiaRelevo.Application.DTOs;

namespace RCD.Web.GuardiaRelevo.Application.Interfaces;

public interface IChecklistService
{
    // --- Puntos (ChecklistPunto) ---
    Task<ChecklistPuntoResponse> GetPuntoByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<ChecklistPuntoResponse>> GetPuntosActivosAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ChecklistPuntosPorCategoriaResponse>> GetPuntosAgrupadosPorCategoriaAsync(CancellationToken ct = default);
    Task<ChecklistPuntoResponse> CrearPuntoAsync(CrearChecklistPuntoRequest request, CancellationToken ct = default);
    Task<ChecklistPuntoResponse> ActualizarPuntoAsync(int id, ActualizarChecklistPuntoRequest request, CancellationToken ct = default);
    Task ReordenarPuntosAsync(ReordenarChecklistPuntosRequest request, CancellationToken ct = default);
    Task DesactivarPuntoAsync(int id, CancellationToken ct = default);

    // --- Respuestas (ChecklistRespuesta) ---
    Task<IReadOnlyList<ChecklistRespuestaResponse>> GetRespuestasPorParticipanteAsync(int participanteId, CancellationToken ct = default);
    Task<IReadOnlyList<DiscrepanciaRespuestaResponse>> GetDiscrepanciasPorRelevoAsync(int relevoId, CancellationToken ct = default);
    Task<ChecklistRespuestaResponse> GuardarRespuestaAsync(int participanteId, GuardarRespuestaRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<ChecklistRespuestaResponse>> GuardarRespuestasBatchAsync(int participanteId, GuardarRespuestasBatchRequest request, CancellationToken ct = default);
    Task GenerarIncidenciasPorDiscrepanciasAsync(int relevoId, CancellationToken ct = default);
}