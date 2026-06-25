using System.ComponentModel.DataAnnotations;

namespace RCD.AccesoControl.Application.DTOs;

public record DashboardKpiDto(
    int DentroAhora,
    int AccesosHoy,
    int VisitantesHoy,
    int ProveedoresHoy,
    int ColaboradoresHoy,       // ← NUEVO
    double TiempoPromedio,
    int SolicitudesPendientes
);

public record FlujoPorHoraDto(
    int Hora,
    int Total
);

public record FlujoDiarioDto(
    string Fecha,
    int Visitantes,
    int Proveedores,
    int Colaboradores           // ← NUEVO
);

public record AreaVisitadaDto(
    string Area,
    int Total
);

public record HistorialAccesoDto(
    int Id,
    string Tipo,
    string Nombre,
    string? Empresa,
    string NumeroIdentificacion,
    string? Area,
    string Motivo,
    DateTime FechaEntrada,
    DateTime? FechaSalida,
    int? MinutosEstancia,
    string EstadoAcceso,
    string? CodigoGafete,
    string Guardia
);

public record PersonaPerfilDto(
    int Id,
    string Nombre,
    string TipoIdentificacion,
    string NumeroIdentificacion,
    string? Empresa,
    string? Telefono,
    string? Email,
    int TotalVisitas,
    DateTime FechaRegistro,
    DateTime? FechaUltimaVisita
);

public record CatalogoCreateDto(
    [Required(ErrorMessage = "El nombre es obligatorio")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Debe tener entre 2 y 100 caracteres")]
    string Nombre
);

public record AreaDto(int Id, string Nombre, bool Activo);

/// <summary>
/// Incluye TipoPersona para que el admin identifique a qué formulario pertenece cada motivo.
/// Los endpoints de catálogo para guardias filtran por TipoPersona en el servidor
/// y devuelven CatalogoDto (sin TipoPersona), así el frontend no necesita lógica de filtrado.
/// </summary>
public record MotivoDto(int Id, string Nombre, string TipoPersona, bool Activo); // ← TipoPersona agregado

public record TipoIdDto(int Id, string Nombre, bool Activo);

public record GuardiaListDto(
    int Id,
    string Nombre,
    string Usuario,
    string Rol,
    bool Activo,
    DateTime FechaCreacion
);

public record GuardiaUpdateDto(
    string? NumeroEmpleado,
    string? Turno   // Matutino | Vespertino | Nocturno | Mixto | null
);

/// <summary>
/// DTO para crear un motivo de visita desde el panel admin.
/// A diferencia de CatalogoCreateDto, requiere TipoPersona
/// porque los motivos deben estar clasificados por formulario.
/// </summary>
public record MotivoCreateDto(
    [Required(ErrorMessage = "El nombre es obligatorio")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Debe tener entre 2 y 100 caracteres")]
    string Nombre,

    [Required(ErrorMessage = "El tipo de persona es obligatorio")]
    [RegularExpression("^(Visitante|Proveedor|Colaborador)$",
        ErrorMessage = "TipoPersona debe ser Visitante, Proveedor o Colaborador")]
    string TipoPersona
);