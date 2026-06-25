namespace RCD.TruckCheck.Application.DTOs.ViewsDtos
{
    public class TruckRendimientoDto
    {
        public int IdVehiculo { get; set; }
        public string Placas { get; set; } = null!;
        public string? Marca { get; set; }
        public string? Modelo { get; set; }

        public int TotalViajes { get; set; }
        public int? KmTotales { get; set; }

        public double? PromKmPorViaje { get; set; }
        public double? PromLitrosPorViaje { get; set; }
        public double? PromKmPorLitro { get; set; }

        public double? PeorRendimiento { get; set; }
        public double? MejorRendimiento { get; set; }

        public double? PromDuracionMinutos { get; set; }
    }
}