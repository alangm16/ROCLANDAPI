
namespace RCD.TruckCheck.Application.DTOs;

public class CrearSucursalRequestDto
{
    public string Nombre { get; set; } = string.Empty;
}

public class ActualizarSucursalRequestDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public class  ActualizarEstadoSucursalRequestDto
{
    public int Id { get; set; }
    public bool Activo { get; set; }
}

public class SucursalResponseDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int? DistanciaCEDIS { get; set; }
    public bool Activo { get; set; }
}
