namespace RCD.Web.TruckCheck.Application.DTOs.Common
{
    public class ResultadoPaginado<T>
    {
        // La lista real de datos (en este caso, los checklists)
        public IEnumerable<T> Items { get; set; } = new List<T>();

        // Metadatos para el frontend
        public int TotalRegistros { get; set; }
        public int PaginaActual { get; set; }
        public int RegistrosPorPagina { get; set; }

        // Propiedades calculadas automáticamente
        public int TotalPaginas => (int)Math.Ceiling((double)TotalRegistros / (RegistrosPorPagina > 0 ? RegistrosPorPagina : 1));
        public bool TienePaginaAnterior => PaginaActual > 1;
        public bool TienePaginaSiguiente => PaginaActual < TotalPaginas;
    }
}