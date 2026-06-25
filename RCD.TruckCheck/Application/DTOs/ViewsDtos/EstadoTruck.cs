namespace RCD.TruckCheck.Application.DTOs.ViewsDtos
{
    public class TruckPuedeEntrar
    {
        public int Id { get; set; }
        public string Placas { get; set; } = string.Empty;
        public int UltimoKilometraje { get; set; }
    }

    public class TruckPuedeSalir
    {
        public int Id { get; set; }
        public string Placas { get; set; } = string.Empty;
        public int UltimoKilometraje { get; set; }
    }
}
