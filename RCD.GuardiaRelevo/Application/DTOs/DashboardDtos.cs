namespace RCD.GuardiaRelevo.Application.DTOs
{
    public class DashboardResumenDto
    {
        public int TotalChecklistsHoy { get; set; }
        public int TotalIncidenciasAbiertas { get; set; }
        public int TotalIncidenciasResueltas { get; set; }
        public int TotalChecklistsSalientes { get; set; }      // AMS + AVS
        public int TotalChecklistsEntrantes { get; set; }      // BME + BVE
        public double PorcentajeIncidenciasResueltas { get; set; }
    }

    public class ChecklistsPorDiaDto
    {
        public DateTime Fecha { get; set; }
        public int Cantidad { get; set; }
    }

    public class IncidenciasPorDiaDto
    {
        public DateTime Fecha { get; set; }
        public int Creadas { get; set; }
        public int Resueltas { get; set; }
    }
}