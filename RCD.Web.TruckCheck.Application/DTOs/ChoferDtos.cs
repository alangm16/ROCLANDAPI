namespace RCD.Web.TruckCheck.Application.DTOs;

public class CrearChoferRequestDto
{
    public string Nombre { get; set; } = string.Empty;
}

public class ActualizarChoferRequestDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public class ActualizarEstadoChoferRequestDto
{
    public int Id { get; set; }
    public bool Activo { get; set; }
}

public class ChoferResponseDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
}