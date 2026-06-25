namespace RCD.TruckCheck.Application.DTOs.ViewsDtos
{
    public class TruckAlertaKmAnomaloDto
    {
        public int IdVehiculo { get; set; }
        public string Placas { get; set; } = null!;
        public string? Marca { get; set; }
        public string? Modelo { get; set; }

        public int IdSalida { get; set; }
        public DateTime FechaSalida { get; set; }
        public DateTime FechaEntrada { get; set; }

        public int KmRecorridos { get; set; }

        public string NombreChofer { get; set; } = null!;
        public string? SucursalOrigen { get; set; }
        public string? SucursalDestino { get; set; }

        public double PromKmHistorico { get; set; }
        public double DesvEstKm { get; set; }
        public int TotalViajes { get; set; }

        public double Zscore { get; set; }
        public double UmbralAlerta { get; set; }
    }
}