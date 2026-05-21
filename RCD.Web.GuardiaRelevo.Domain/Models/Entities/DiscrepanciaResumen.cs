using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace RCD.Web.GuardiaRelevo.Domain.Models.Entities;

[Keyless]
public class DiscrepanciaResumen
{
    public int RelevoId { get; set; }
    public DateOnly Fecha { get; set; }
    public string Turno { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public string Punto { get; set; } = string.Empty;
    public bool RespSaliente { get; set; }
    public string? ComentSaliente { get; set; }
    public bool RespEntrante { get; set; }
    public string? ComentEntrante { get; set; }
    public string TipoOrigen { get; set; } = string.Empty;
    public string EstadoIncidencia { get; set; } = string.Empty;
    public int? IncidenciaId { get; set; }
}