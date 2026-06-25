namespace RCD.TruckCheck.Application.DTOs;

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
    public int UltimoKilometraje { get; set; }
    public string? Marca {  get; set; } = string.Empty;
    public string? Modelo {  get; set; } = string.Empty;
    public int? CapacidadTanque { get; set; }
    public bool Activo { get; set; }
}