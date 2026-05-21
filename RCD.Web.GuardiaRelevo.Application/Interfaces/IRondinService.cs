using RCD.Web.GuardiaRelevo.Application.DTOs;

namespace RCD.Web.GuardiaRelevo.Application.Interfaces;

/// <summary>
/// Servicio que encapsula la lógica de los stored procedures para la operativa del rondín.
/// Utilizado por la aplicación móvil (MAUI).
/// </summary>
public interface IRondinService
{
    /// <summary>
    /// Inicia un rondín para el guardia actual. Determina automáticamente el turno y rol
    /// según la hora local de Torreón, el perfil y las asignaciones base vigentes.
    /// </summary>
    /// <param name="perfilId">ID del perfil del guardia que inicia sesión.</param>
    /// <returns>Resultado con el ParticipanteId y mensaje.</returns>
    Task<IniciarRondinResponse> IniciarRondinAutomaticoAsync(int perfilId, CancellationToken ct = default);

    /// <summary>
    /// Inicia un rondín con parámetros explícitos (útil para pruebas o casos especiales).
    /// Llama directamente al SP_ROCLAND_RELEVO_INICIAR_RONDIN.
    /// </summary>
    Task<IniciarRondinResponse> IniciarRondinConParametrosAsync(
        int configTurnoId,
        DateOnly fecha,
        string rol,          // "Saliente" o "Entrante"
        int perfilId,
        int? creadoPor = null,
        CancellationToken ct = default);

    /// <summary>
    /// Guarda la respuesta de un punto del checklist.
    /// Ejecuta SP_ROCLAND_RELEVO_INSERTAR_RESPUESTA (genera incidencia NoOk automáticamente).
    /// </summary>
    Task<GuardarRespuestaResponse> GuardarRespuestaAsync(
        int participanteId,
        int puntoId,
        bool respuesta,
        string? comentario = null,
        int? creadoPor = null,
        CancellationToken ct = default);

    /// <summary>
    /// Completa el rondín (marca como Completado, guarda firma y observaciones).
    /// Ejecuta SP_ROCLAND_RELEVO_COMPLETAR_RONDIN.
    /// Si ambos participantes terminan, cierra el relevo y genera discrepancias.
    /// </summary>
    Task<CompletarRondinResponse> CompletarRondinAsync(
        int participanteId,
        string? firmaBase64 = null,
        string? observaciones = null,
        int? modificadoPor = null,
        CancellationToken ct = default);

    /// <summary>
    /// Expira los rondines cuya ventana horaria ya pasó.
    /// Ejecuta SP_ROCLAND_RELEVO_EXPIRAR. Debe llamarse periódicamente (ej. cada 5 min).
    /// </summary>
    Task ExpirarRondinesVencidosAsync(CancellationToken ct = default);

    /// <summary>
    /// Resetea todos los relevos de una fecha específica (solo funciona en modo Prueba).
    /// Ejecuta SP_ROCLAND_RELEVO_RESET_DIA_PRUEBA.
    /// </summary>
    Task ResetearDiaPruebaAsync(DateOnly? fecha = null, CancellationToken ct = default);

    /// <summary>
    /// Resetea un relevo específico por su Id (solo modo Prueba).
    /// Ejecuta SP_ROCLAND_RELEVO_RESET_PRUEBA.
    /// </summary>
    Task ResetearRelevoPruebaAsync(int relevoId, CancellationToken ct = default);
}