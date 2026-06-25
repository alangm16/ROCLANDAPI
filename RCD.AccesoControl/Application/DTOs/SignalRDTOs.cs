namespace RCD.AccesoControl.Application.DTOs;

public record NuevaSolicitudEvent(
    int SolicitudId,
    int RegistroId,
    int PersonaId,
    string TipoRegistro,
    string NombrePersona,
    string? Empresa,
    string NumeroIdentificacion,
    string TipoID,
    string Motivo,
    string? Area,
    DateTime FechaSolicitud,

    bool TieneFoto
);

public record SolicitudResueltaEvent(
    int SolicitudId,
    string Estado,         // "Aprobado" | "Rechazado"
    string NombreGuardia
);