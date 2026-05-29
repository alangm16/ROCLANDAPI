namespace RCD.Web.TruckCheck.Application.DTOs;

public class CrearVehiculoRequestDto
{
    public string Placas { get; set; } = string.Empty;
}

public class ActualizarVehiculoRequestDto
{
    public int Id { get; set; }
    public string Placas { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public class ActualizarEstadoVehiculoRequestDto
{
    public int Id { get; set; }
    public bool Activo { get; set; }
}

public class VehiculoResponseDto
{
    public int Id { get; set; }
    public string Placas { get; set; } = string.Empty;
    public bool Activo { get; set; }
}