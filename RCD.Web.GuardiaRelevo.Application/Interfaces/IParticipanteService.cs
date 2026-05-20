// IParticipanteService.cs
using RCD.Web.GuardiaRelevo.Application.DTOs.Participante;

namespace RCD.Web.GuardiaRelevo.Application.Interfaces;

public interface IParticipanteService
{
    Task<ParticipanteResponse> GetDetalleAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<ParticipanteResponse>> GetPorRelevoAsync(int relevoId, CancellationToken ct = default);
    Task<ParticipanteResponse> AsignarAsync(AsignarParticipanteRequest request, CancellationToken ct = default);
    Task<ParticipanteResponse> IniciarAsync(int id, IniciarParticipanteRequest request, CancellationToken ct = default);
    Task<ParticipanteResponse> CerrarAsync(int id, CerrarParticipanteRequest request, CancellationToken ct = default);
    Task ExpirarAsync(int id, CancellationToken ct = default);
    // Agregar en la interfaz existente
    Task<ParticipanteResponse> AsegurarOParticipanteAsync(int relevoId, int perfilId, string rol, CancellationToken ct = default);
}