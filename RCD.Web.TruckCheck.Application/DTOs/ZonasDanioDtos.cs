
namespace RCD.Web.TruckCheck.Application.DTOs;

public class  CrearZonaRequestDto
{
    public string Nombre { get; set; } = string.Empty;
}

public class ActualizarZonaRequestDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public class ActualizarEstadoZonaRequestDto
{
    public int Id { get; set; }
    public bool Activo { get; set; }
}

public class ZonaResponseDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }    
}