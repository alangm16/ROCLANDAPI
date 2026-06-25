namespace RCD.TruckCheck.Application.DTOs.ViewsDtos
{
    public class TruckAlertaMantenimientoDto
    {
        public int IdPrograma { get; set; }

        public int IdVehiculo { get; set; }
        public string Placas { get; set; } = null!;
        public string? Marca { get; set; }
        public string? Modelo { get; set; }
        public int UltimoKilometraje { get; set; }

        public string TipoMantenimiento { get; set; } = null!;

        public int? IntervaloKm { get; set; }
        public int? IntervaloDias { get; set; }


        public DateTime? FechaUltimoServicio { get; set; }
        public int? KmUltimoServicio { get; set; }


        public int? KmProximoServicio { get; set; }
        public DateTime? FechaProximoServicio { get; set; }


        public int? KmRestantes { get; set; }
        public int? DiasRestantes { get; set; }


        public string Estado { get; set; } = null!;      // OK | PROXIMO | VENCIDO | SIN HISTORIAL
        public int PrioridadAlerta { get; set; }         // 0–3
    }
}