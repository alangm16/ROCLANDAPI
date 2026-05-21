using RCD.Web.GuardiaRelevo.Application.DTOs;

namespace RCD.Web.GuardiaRelevo.Application.Interfaces;

/// <summary>
/// Servicio para la generación automática de relevos (turnos del día).
/// Ejecuta SP_ROCLAND_RELEVO_GENERAR_DIA.
/// </summary>
public interface IGeneracionRelevoService
{
    /// <summary>
    /// Genera los relevos y participantes para la fecha indicada (o hoy si es null).
    /// Respeta la configuración de modo producción/prueba y días hábiles.
    /// </summary>
    Task<GeneracionDtos> GenerarRelevosDiaAsync(DateOnly? fecha = null, CancellationToken ct = default);
}