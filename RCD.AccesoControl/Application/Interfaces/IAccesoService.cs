using RCD.AccesoControl.Application.DTOs;
using RCD.AccesoControl.Domain.Models.Entities;

namespace RCD.AccesoControl.Application.Interfaces;

public interface IAccesoService
{
    Task<PersonaBusquedaResponse?> BuscarPersonaAsync(string numId);

    Task<VisitanteResponse> RegistrarVisitanteAsync(CrearVisitanteRequest req, int perfilEntradaId, string ip);
    Task<ProveedorResponse> RegistrarProveedorAsync(CrearProveedorRequest req, int perfilEntradaId, string ip);
    Task<ColaboradorResponse> RegistrarColaboradorAsync(CrearColaboradorRequest req, int perfilEntradaId, string ip); // ← NUEVO

    Task<IEnumerable<SolicitudPendienteResponse>> ObtenerSolicitudesPendientesAsync();
    Task<SolicitudPendienteResponse?> ObtenerSolicitudPorIdAsync(int solicitudId);

    Task<IEnumerable<AccesosActivosResponse>> ObtenerAccesosActivosAsync();
    Task<IEnumerable<AccesoActivoResponse>> ObtenerAccesosActivosZonaAsync();

    Task<bool> AprobarSolicitudAsync(AprobarSolicitudRequest request, int perfilId);
    Task<bool> RechazarSolicitudAsync(RechazarSolicitudRequest request, int perfilId);

    /// <summary>
    /// Registra la salida de un acceso activo.
    /// TipoRegistro válidos: "Visitante" | "Proveedor" | "Colaborador"
    /// </summary>
    Task<bool> MarcarSalidaAsync(MarcarSalidaRequest request, int perfilSalidaId);

    Task<IEnumerable<GafeteDisponibleResponse>> ObtenerGafetesDisponiblesAsync();

    /// <summary>
    /// Actualiza la foto de identificación de una persona.
    /// </summary>
    /// <param name="personaId">ID de la persona</param>
    /// <param name="foto">Array de bytes de la imagen</param>
    /// <param name="contentType">Tipo MIME (ej. image/jpeg)</param>
    /// <returns>True si se actualizó correctamente, false si la persona no existe</returns>
    Task<bool> ActualizarFotoPersonaAsync(int personaId, byte[] foto, string contentType);
    Task<byte[]?> ObtenerFotoPersonaAsync(int personaId);
    Task<Persona?> ObtenerPersonaConContentTypeAsync(int personaId);
}