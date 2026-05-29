
namespace RCD.Web.TruckCheck.Application.DTOs;

public class CrearChecklistDanioRequestDto
{
    public int IdZonaDanio { get; set; }

    public string? Notas { get; set; }
}

public class ActualizarChecklistDanioRequestDto
{
    public int Id { get; set; }
    public int IdZonaDanio { get; set; }
    public string? Notas { get; set; }
}

public class ChecklistDanioResponseDto
{
    public int Id { get; set; }
    public int IdChecklist { get; set; }
    public int IdZonaDanio { get; set; }
    public string NombreZona { get; set; } = string.Empty;

    public string? Notas { get; set; }
}