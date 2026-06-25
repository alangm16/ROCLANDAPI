using System.ComponentModel.DataAnnotations;

namespace RCD.AccesoControl.Application.DTOs;

public record CrearColaboradorRequest(
    // ── Datos de la persona ───────────────────────────────────────────────────
    [Required, StringLength(150, MinimumLength = 2)] string Nombre,
    [Range(1, int.MaxValue)] int TipoIdentificacionId,
    [Required, StringLength(60, MinimumLength = 3)] string NumeroIdentificacion,
    [StringLength(20)] string? Telefono,
    [EmailAddress, StringLength(100)] string? Email,

    // ── Datos del acceso ──────────────────────────────────────────────────────

    /// <summary>
    /// Empresa outsourcing o contratista que envía al colaborador.
    /// Ej: "Grúas del Norte S.A.", "CleanPro Mantenimiento".
    /// </summary>
    [StringLength(150)] string? EmpresaContratista,

    [Range(1, int.MaxValue)] int MotivoId,         // Solo motivos con TipoPersona = "Colaborador"
    [StringLength(30)] string? UnidadPlacas,        // Vehículo si aplica
    bool ConsentimientoFirmado,
    [StringLength(500)] string? Observaciones
);

public record ColaboradorResponse(
    int RegistroId,
    int PersonaId,
    string Nombre,
    string? EmpresaContratista,
    string Motivo,
    string EstadoAcceso,
    DateTime FechaEntrada,
    bool EsRecurrente,
    int TotalVisitasPrevias,
    bool TieneFoto
);