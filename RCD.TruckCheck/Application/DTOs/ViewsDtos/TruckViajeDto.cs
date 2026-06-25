namespace RCD.TruckCheck.Application.DTOs.ViewsDtos
{
    public class TruckViajeDto
    {
        public int IdVehiculo { get; set; }
        public string Placas { get; set; } = null!;
        public string? Marca { get; set; }
        public string? Modelo { get; set; }
        public int CapacidadTanque { get; set; }

        public int IdSalida { get; set; }
        public DateTime FechaSalida { get; set; }
        public int KmSalida { get; set; }
        public int NivelSalida { get; set; }

        public int IdSucursalOrigen { get; set; }
        public string? SucursalOrigen { get; set; }

        public string NombreChofer { get; set; } = null!;
        public int IdChofer { get; set; }

        public int IdEntrada { get; set; }
        public DateTime FechaEntrada { get; set; }
        public int KmEntrada { get; set; }
        public int NivelEntrada { get; set; }

        public int IdSucursalDestino { get; set; }
        public string? SucursalDestino { get; set; }

        /* ===========================
           Campos calculados
           =========================== */

        public int DuracionMinutos { get; set; }
        public int? KmRecorridos { get; set; }
        public double? LitrosConsumidos { get; set; }
        public double? KmPorLitro { get; set; }
    }
}