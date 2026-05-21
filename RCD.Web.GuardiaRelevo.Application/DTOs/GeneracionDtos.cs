namespace RCD.Web.GuardiaRelevo.Application.DTOs;

public class GeneracionDtos
{
    public DateOnly FechaProcesada { get; set; }
    public bool EsDiaHabil { get; set; }
    public string Modo { get; set; } = string.Empty;
    public int RelevosCreados { get; set; }
    public List<string> Mensajes { get; set; } = [];
    public bool OmitidoPorFinDeSemana { get; set; }
}