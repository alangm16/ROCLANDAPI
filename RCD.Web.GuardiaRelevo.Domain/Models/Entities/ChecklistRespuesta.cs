namespace RCD.Web.GuardiaRelevo.Domain.Models.Entities;
public class ChecklistRespuesta
{
    public int Id { get; set; }
    public int ParticipanteId { get; set; }
    public int PuntoId { get; set; }

    /// <summary>true = OK | false = No OK</summary>
    public bool Respuesta { get; set; }

    public string? Comentario { get; set; }
    public DateTime FechaRespuesta { get; set; } = DateTime.UtcNow;

    // Navegación
    public Participante Participante { get; set; } = null!;
    public ChecklistPunto Punto { get; set; } = null!;
}