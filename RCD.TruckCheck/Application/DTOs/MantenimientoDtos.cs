namespace RCD.TruckCheck.Application.DTOs;

public class CrearTipoMantenimientoDto
{
    public string Nombre { get; set; } = string.Empty;
}

public class ActualizarTipoMantenimientoDto
{
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public class CrearProgramaMantenimientoDto
{
    public int IdVehiculo { get; set; }
    public int IdTipoMantenimiento { get; set; }
    public int? IntervaloKm { get; set; }
    public int? IntervaloDias { get; set; }
}

public class ActualizarProgramaMantenimientoDto
{
    public int? IntervaloKm { get; set; }
    public int? IntervaloDias { get; set; }
    public bool Activo { get; set; }
}

public class CrearMantenimientoDto
{
    public int IdVehiculo { get; set; }
    public int IdTipoMantenimiento { get; set; }
    public DateTime FechaRealizacion { get; set; }
    public int KmAlMomento { get; set; }

    public decimal? Costo { get; set; }
    public string? Taller { get; set; }
    public string? Observaciones { get; set; }
}

public class ActualizarMantenimientoDto
{
    public DateTime FechaRealizacion { get; set; }
    public int KmAlMomento { get; set; }
    public decimal? Costo { get; set; }
    public string? Taller { get; set; }
    public string? Observaciones { get; set; }
}

public class FiltroHistorialMantenimientoDto
{
    public int? IdVehiculo { get; set; }
    public int? IdTipoMantenimiento { get; set; }
    public DateTime? FechaDesde { get; set; }
    public DateTime? FechaHasta { get; set; }
    public string? Taller { get; set; }
}

public class TipoMantenimientoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public class ProgramaMantenimientoDto
{
    public int Id { get; set; }

    public int IdVehiculo { get; set; }
    public string Placas { get; set; } = string.Empty;

    public int IdTipoMantenimiento { get; set; }
    public string TipoMantenimiento { get; set; } = string.Empty;

    public int? IntervaloKm { get; set; }
    public int? IntervaloDias { get; set; }
    public bool Activo { get; set; }
}

public class MantenimientoDto
{
    public int Id { get; set; }

    public int IdVehiculo { get; set; }
    public string Placas { get; set; } = string.Empty;

    public int IdTipoMantenimiento { get; set; }
    public string TipoMantenimiento { get; set; } = string.Empty;

    public DateTime FechaRealizacion { get; set; }
    public int KmAlMomento { get; set; }

    public decimal? Costo { get; set; }
    public string? Taller { get; set; }
    public string? Observaciones { get; set; }

    public int IdSupervisor { get; set; }
    public string NombreSupervisor { get; set; } = string.Empty;

    public DateTime FechaCreacion { get; set; }
}

/// <summary>
/// Representa a un usuario de SuperAdmin con acceso al proyecto TruckCheck.
/// Usado en dropdowns de registro de mantenimiento y reportes.
/// </summary>
public class SupervisorDto
{
    public int Id { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
}