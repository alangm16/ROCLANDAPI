
namespace RCD.GuardiaRelevo.Application.DTOs
{
    public class IncidenciaDto
    {
        public int Id { get; set; }
        public DateTime FechaDeteccionLocal { get; set; }

        // Rondín saliente (quien dijo que todo estaba OK)
        public int IdChecklistSaliente { get; set; }
        public string TipoRondinSaliente { get; set; } = string.Empty;
        public string GuardiaSaliente { get; set; } = string.Empty;
        public DateTime FechaSaliente { get; set; }

        // Rondín entrante (quien detectó el problema)
        public int IdChecklistEntrante { get; set; }
        public string TipoRondinEntrante { get; set; } = string.Empty;
        public string GuardiaEntrante { get; set; } = string.Empty;
        public DateTime FechaEntrante { get; set; }

        // Punto en discrepancia
        public int IdPunto { get; set; }
        public string Categoria { get; set; } = string.Empty;
        public string Punto { get; set; } = string.Empty;
        public string? DescripcionPunto { get; set; }

        // Estado
        public bool Resuelta { get; set; }
        public DateTime? FechaResolucionLocal { get; set; }
    }
}
