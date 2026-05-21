using System.ComponentModel.DataAnnotations;

namespace RCD.Web.GuardiaRelevo.Application.DTOs;

public class ConfiguracionAppResponse
{
    public int Id { get; set; }  // Siempre 1
    public string ZonaHoraria { get; set; } = string.Empty;
    public int OffsetUTCMinutos { get; set; }
    public string ModoActivo { get; set; } = string.Empty;   // "Produccion" | "Prueba"
    public bool SoloLunesViernes { get; set; }
    public int? GuardiaA_PerfilId { get; set; }
    public string? GuardiaA_Nombre { get; set; }      // Nombre completo del guardia A (nocturno)
    public int? GuardiaB_PerfilId { get; set; }
    public string? GuardiaB_Nombre { get; set; }      // Nombre completo del guardia B (diurno)
    public DateTime FechaModificacion { get; set; }
    public int? ModificadoPor { get; set; }
}

public class UpdateConfiguracionAppRequest
{
    [MaxLength(60)]
    public string? ZonaHoraria { get; set; }

    public int? OffsetUTCMinutos { get; set; }

    [MaxLength(20)]
    [RegularExpression("^(Produccion|Prueba)$", ErrorMessage = "ModoActivo debe ser 'Produccion' o 'Prueba'")]
    public string? ModoActivo { get; set; }

    public bool? SoloLunesViernes { get; set; }

    public int? GuardiaA_PerfilId { get; set; }
    public int? GuardiaB_PerfilId { get; set; }
}

public class InfoModoResponse
{
    public DateTime HoraUTC { get; set; }
    public DateTime HoraLocalTorreon { get; set; }
    public int OffsetUTCMinutos { get; set; }
    public string ModoActivo { get; set; } = string.Empty;
    public bool SoloLunesViernes { get; set; }
    public string GuardiaA_Nombre { get; set; } = string.Empty;
    public string GuardiaB_Nombre { get; set; } = string.Empty;

    public List<TurnoInfoModo> Turnos { get; set; } = [];
}

public class TurnoInfoModo
{
    public string Nombre { get; set; } = string.Empty;
    public string ProdSalInicio { get; set; } = string.Empty;
    public string ProdSalFin { get; set; } = string.Empty;
    public string ProdEntInicio { get; set; } = string.Empty;
    public string ProdEntFin { get; set; } = string.Empty;
    public string? PruebaSalInicio { get; set; }
    public string? PruebaSalFin { get; set; }
    public string? PruebaEntInicio { get; set; }
    public string? PruebaEntFin { get; set; }
}

