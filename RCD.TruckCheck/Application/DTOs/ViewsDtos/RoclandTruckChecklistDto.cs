namespace RCD.TruckCheck.Application.DTOs.ViewsDtos
{
    public class RoclandTruckChecklistDto
    {
        public int Id { get; set; }
        public DateTime FechaHoraLocal {  get; set; }
        public string TipoRegistro { get; set; } = string.Empty;
        public int IdSucursal { get; set; }
        public string Sucursal { get; set; } = string.Empty;
        public int IdVehiculo { get; set; }
        public string Placas { get; set; } = string.Empty;
        public bool Candados { get; set; }
        public bool Licencia { get; set; }
        public bool SinDaniosNuevos { get; set; }
        public bool LlantasBienEstado { get; set; }
        public bool LucesFuncionando { get; set; }
        public bool SinFugasVisibles { get; set; }
        public int Kilometraje { get; set; }
        public int NivelCombustible { get; set; }

        public string NombreChofer { get; set; } = string.Empty;
        public int IdGuardia { get; set; }
        public string Guardia { get; set; } = string.Empty;
        public string Observacion { get; set; } = string.Empty;
        public DateTime? FechaUltimaSalida { get; set; }
        public int? MinutosAfuera { get; set; }
        public DateTime FechaCreacion { get; set; }
    }
}
