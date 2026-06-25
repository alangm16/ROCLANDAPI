using RCD.AccesoControl.Domain.Models.Entities;

namespace RCD.AccesoControl.Domain.Models.Entities;

public class MotivoVisita
{
    public int Id { get; set; }
    public string Nombre { get; set; } = null!;

    /// <summary>
    /// Filtra qué formulario muestra este motivo.
    /// Valores válidos: "Visitante" | "Proveedor" | "Colaborador"
    /// </summary>
    public string TipoPersona { get; set; } = null!;

    public bool Activo { get; set; } = true;

    public ICollection<RegistroVisitante> RegistrosVisitantes { get; set; } = [];
    public ICollection<RegistroProveedor> RegistrosProveedores { get; set; } = [];
    public ICollection<RegistroColaborador> RegistrosColaboradores { get; set; } = [];
}