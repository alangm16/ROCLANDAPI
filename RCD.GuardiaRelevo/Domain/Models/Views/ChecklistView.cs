
namespace RCD.GuardiaRelevo.Domain.Models.Views
{
    public class ChecklistView
    {
        public int Id { get; set; }
        public DateTime FechaHoraLocal {  get; set; }
        public string TipoRondin { get; set; } = string.Empty;
        public string DescripcionRondin { get; set; } = string.Empty;
        public int IdGuardia { get; set; }
        public string Guardia { get; set; } = string.Empty;
        public bool TodoOK { get; set; }
        public string Observacion { get; set; } = string.Empty;
        public bool TieneFirma { get; set; }
        public byte[]? Firma { get; set; }
        public DateTime FechaHora {  get; set; }
    }
}
