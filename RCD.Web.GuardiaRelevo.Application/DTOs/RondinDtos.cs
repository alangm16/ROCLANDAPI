namespace RCD.Web.GuardiaRelevo.Application.DTOs;

public class IniciarRondinResponse
{
    public bool Exito { get; set; }
    public int CodigoRetorno { get; set; }  // 0 = éxito, otros códigos según SP
    public string Mensaje { get; set; } = string.Empty;
    public int? ParticipanteId { get; set; }
    public int? RelevoId { get; set; }
    public int? ConfigTurnoId { get; set; }
    public string? Rol { get; set; }
}

public class GuardarRespuestaResponse
{
    public bool Exito { get; set; }
    public int CodigoRetorno { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public int? RespuestaId { get; set; }      // Id de la respuesta guardada
}

public class CompletarRondinResponse
{
    public bool Exito { get; set; }
    public int CodigoRetorno { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public bool RelevoCompletado { get; set; }      // Si después de cerrar el relevo quedó Completado
    public int? IncidenciasGeneradas { get; set; }  // Número de discrepancias creadas (si aplica)
}