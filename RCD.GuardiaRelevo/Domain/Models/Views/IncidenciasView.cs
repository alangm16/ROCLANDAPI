
namespace RCD.GuardiaRelevo.Domain.Models.Views
{
    public class IncidenciasView
    {
        public int Id { get; set; }
        public DateTime FechaDeteccionLocal { get; set; }

        public int IdChecklistSaliente { get; set; }
        public string TipoRondinSaliente { get; set; } = string.Empty;
        public string GuardiaSaliente { get; set; } = string.Empty;
        public DateTime FechaSaliente { get; set; }

        public int IdChecklistEntrante { get; set; }
        public string TipoRondinEntrante { get; set; } = string.Empty;
        public string GuardiaEntrante { get; set; } = string.Empty;
        public DateTime FechaEntrante { get; set; }

        public int IdPunto { get; set; }
        public string Categoria { get; set; } = string.Empty;
        public string Punto { get; set; } = string.Empty;
        public string DescripcionPunto { get; set; } = string.Empty;

        public bool Resuelta { get; set; }
        public DateTime? FechaResolucionLocal { get; set; }
    }
}
