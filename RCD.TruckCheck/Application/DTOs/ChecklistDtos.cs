using DocumentFormat.OpenXml.Office.CoverPageProps;

namespace RCD.TruckCheck.Application.DTOs;

public class CrearChecklistRequestDto
{
    public DateTime? FechaHora { get; set; }

    public string TipoRegistro { get; set; } = string.Empty;
    public int IdSucursal { get; set; }
    public int IdVehiculo { get; set; }
    public string NombreChofer { get; set; } = string.Empty;

    public bool Candados { get; set; }
    public bool Licencia { get; set; }
    public bool SinDaniosNuevos { get; set; }
    public bool LlantasBienEstado { get; set; }
    public bool LucesFuncionando { get; set; }
    public bool SinFugasVisibles { get; set; }
    public int Kilometraje { get; set; }
    public int nivelCombustible {  get; set; }

    public string? Observacion { get; set; } = string.Empty;
    public List<CrearChecklistDanioRequestDto> DaniosReportados { get; set; } = new();
}

public class  ChecklistHistorialResponseDto
{
    public int Id { get; set; }
    public DateTime FechaHoraLocal { get; set; }
    public string TipoRegistro { get; set; } = string.Empty;

    public string Sucursal { get; set; } = string.Empty;
    public string Placas { get; set; } = string.Empty;
    public string NombreChofer { get; set; } = string.Empty;
    public string Guardia { get; set; } = string.Empty;
}

public class ChecklistDetalleResponseDto : ChecklistHistorialResponseDto
{
    public bool Candados { get; set; }
    public bool Licencia { get; set; }
    public bool SinDaniosNuevos { get; set; }
    public bool LlantasBienEstado { get; set; }
    public bool LucesFuncionando { get; set; }
    public bool SinFugasVisibles { get; set; }
    public int Kilometraje { get; set; }
    public int nivelCombustible { get; set; }
    public string? Observacion { get; set; } = string.Empty;
    public DateTime FechaCreacion { get; set; }
    public List<ChecklistDanioResponseDto> DaniosReportados { get; set; } = new();
}

public class FiltroChecklistRequestDto
{
    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public string? TipoRegistro { get; set; }
    public int? IdSucursal { get; set; }
    public string? PlacasVehiculo { get; set; }
    public int? IdVehiculo { get; set; }
    public int? IdChofer { get; set; }
    public string? NombreChofer { get; set; }
    public int? IdGuardia { get; set; }

    public int Pagina { get; set; } = 1;
    public int RegistrosPorPagina { get; set; } = 10;
}

public class CatalogosMobileResponseDto
{
    public List<SucursalResponseDto> Sucursales { get; set; }
    public List<ChoferResponseDto> Choferes { get; set; }
    public List<ZonaResponseDto> ZonasDanio { get; set; }
}