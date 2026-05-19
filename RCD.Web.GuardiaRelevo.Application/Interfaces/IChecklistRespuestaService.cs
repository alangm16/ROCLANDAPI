// IChecklistRespuestaService.cs
using RCD.Web.GuardiaRelevo.Application.DTOs.ChecklistRespuesta;

namespace RCD.Web.GuardiaRelevo.Application.Interfaces;

public interface IChecklistRespuestaService
{
    Task<IReadOnlyList<ChecklistRespuestaResponse>> GetPorParticipanteAsync(int participanteId, CancellationToken ct = default);
    Task<IReadOnlyList<DiscrepanciaRespuestaResponse>> GetDiscrepanciasAsync(int relevoId, CancellationToken ct = default);
    Task<ChecklistRespuestaResponse> GuardarAsync(int participanteId, GuardarRespuestaRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<ChecklistRespuestaResponse>> GuardarBatchAsync(
        int participanteId,
        GuardarRespuestasBatchRequest request,
        CancellationToken ct = default);
    Task GenerarIncidenciasAsync(int relevoId, CancellationToken ct = default);
}