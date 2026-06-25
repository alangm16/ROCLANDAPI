using RCD.AccesoControl.Application.DTOs;

namespace RCD.AccesoControl.Application.Interfaces;

public interface ICatalogoService
{
    Task<IEnumerable<CatalogoDto>> ObtenerAreasAsync();
    Task<IEnumerable<CatalogoDto>> ObtenerTiposIdentificacionAsync();

    /// <summary>
    /// Devuelve los motivos de visita activos.
    /// Cuando se proporciona <paramref name="tipoPersona"/>, filtra por ese tipo
    /// para que cada formulario reciba solo sus motivos correspondientes.
    /// Valores válidos: "Visitante" | "Proveedor" | "Colaborador" | null (todos)
    /// </summary>
    Task<IEnumerable<CatalogoDto>> ObtenerMotivosVisitaAsync(string? tipoPersona = null); // ← parámetro nuevo
}