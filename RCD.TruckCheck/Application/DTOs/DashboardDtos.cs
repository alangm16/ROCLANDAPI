namespace RCD.TruckCheck.Application.DTOs;

// KpiCamionesAfueraDto.cs
public class KpiCamionesAfueraDto
{
    public int TotalCamionesAfuera { get; set; }
}

// KpiSalidasHoyDto.cs
public class KpiSalidasHoyDto
{
    public int TotalSalidasHoy { get; set; }
}

// KpiPromedioMinutosFueraDto.cs
public class KpiPromedioMinutosFueraDto
{
    public double PromedioMinutosFuera { get; set; }
}

// CamionAfueraDto.cs
public class CamionAfueraDto
{
    public string Placas { get; set; } = string.Empty;
    public string NombreChofer { get; set; } = string.Empty;
    public int MinutosFuera { get; set; }       // calculado con DATEDIFF(minute, FechaHoraSalida, NOW)
    public string SucursalDestino { get; set; } = string.Empty; // nombre de la sucursal registrada en la salida
    public DateTime FechaSalida { get; set; }   // momento exacto de la salida
    public int UltimoKilometraje { get; set; }
    public int NivelCombustible  { get; set; }
}

// CamionDentroDto.cs
public class CamionDentroDto
{
    public string Placas { get; set; } = string.Empty;
    public string NombreChofer { get; set; } = string.Empty;
    public int MinutosDentro { get; set; }       // calculado con DATEDIFF(minute, FechaHoraSalida, NOW)
    public string SucursalOrigen { get; set; } = string.Empty; // nombre de la sucursal registrada en la salida
    public DateTime FechaEntrada { get; set; }   // momento exacto de la entrada
    public int UltimoKilometraje { get; set; }
    public int NivelCombustible { get; set; }
}

// SucursalFrecuenciaDto.cs
public class SucursalFrecuenciaDto
{
    public string Sucursal { get; set; } = string.Empty;
    public int TotalVisitas { get; set; }  // número de veces que aparece como IdSucursal en Entrada o Salida
}

// VehiculoFrecuenciaDto.cs
public class VehiculoFrecuenciaDto
{
    public string Placas { get; set; } = string.Empty;
    public int TotalSalidas { get; set; }
}

// FlujoHorarioDto.cs
public class FlujoHorarioDto
{
    public int Hora { get; set; }                // 0-23
    public int Entradas { get; set; }
    public int Salidas { get; set; }
}

// FlujoMensualDto.cs
public class FlujoMensualDto
{
    public int Anio { get; set; }
    public int Mes { get; set; }
    public int Entradas { get; set; }
    public int Salidas { get; set; }
}

public class ViajesCamionMensualDto
{
    public string Placas { get; set; } = string.Empty;
    public int TotalViajes { get; set; }      // Número de salidas en el año
    public double TotalHorasFuera { get; set; } // Suma de minutos fuera convertidos a horas
}

// DashboardResumenDto.cs
public class DashboardResumenDto
{
    public KpiCamionesAfueraDto KpiCamionesAfuera { get; set; } = new();
    public KpiSalidasHoyDto KpiSalidasHoy { get; set; } = new();
    public KpiPromedioMinutosFueraDto KpiPromedioMinutosFuera { get; set; } = new();
    public List<CamionAfueraDto> CamionesAfuera { get; set; } = new();
    public List<SucursalFrecuenciaDto> SucursalesMasVisitadas { get; set; } = new();
    public List<VehiculoFrecuenciaDto> CamionesMasActivos { get; set; } = new();
    public List<FlujoHorarioDto> FlujoPorHora { get; set; } = new();
    public List<FlujoMensualDto> FlujoMensual { get; set; } = new();
}