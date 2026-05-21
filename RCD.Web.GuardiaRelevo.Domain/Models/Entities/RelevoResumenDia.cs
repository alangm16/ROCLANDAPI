using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace RCD.Web.GuardiaRelevo.Domain.Models.Entities;

[Keyless]
public class RelevoResumenDia
{
    public int RelevoId { get; set; }
    public DateOnly Fecha { get; set; }
    public string Turno { get; set; } = string.Empty;
    public string EstadoRelevo { get; set; } = string.Empty;
    public string? Saliente { get; set; }
    public string? EstadoSaliente { get; set; }
    public DateTime? InicioSaliente { get; set; }
    public DateTime? FinSaliente { get; set; }
    public int OkSaliente { get; set; }
    public int NoOkSaliente { get; set; }
    public string? Entrante { get; set; }
    public string? EstadoEntrante { get; set; }
    public DateTime? InicioEntrante { get; set; }
    public DateTime? FinEntrante { get; set; }
    public int OkEntrante { get; set; }
    public int NoOkEntrante { get; set; }
    public int IncidenciasAbiertas { get; set; }
    public int IncidenciasResueltas { get; set; }
}