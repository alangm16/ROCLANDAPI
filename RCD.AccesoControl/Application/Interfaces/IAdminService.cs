using RCD.AccesoControl.Application.DTOs;

namespace RCD.AccesoControl.Application.Interfaces;

public interface IAdminService
{
    // ── KPIs y métricas ───────────────────────────────────────────────────────
    Task<DashboardKpiDto> ObtenerKpisAsync();
    Task<IEnumerable<FlujoPorHoraDto>> ObtenerFlujoPorHoraHoyAsync();
    Task<IEnumerable<FlujoDiarioDto>> ObtenerFlujoDiarioMesAsync(int anio, int mes);
    Task<IEnumerable<AreaVisitadaDto>> ObtenerAreasMasVisitadasAsync(int dias = 30);

    // ── Historial ─────────────────────────────────────────────────────────────
    // tipo: "Visitante" | "Proveedor" | "Colaborador" | null (todos)
    Task<(IEnumerable<HistorialAccesoDto> Items, int Total)> ObtenerHistorialAsync(
        string? busqueda, string? tipo, DateTime? desde, DateTime? hasta, int pagina, int porPagina);

    // ── Personas ──────────────────────────────────────────────────────────────
    Task<(IEnumerable<PersonaPerfilDto> Items, int Total)> ObtenerPersonasPaginadasAsync(
        string? busqueda,
        int pagina,
        int porPagina,
        string? orden = null  // "frecuencia" | "fecha" | "alfabetico" | "ultimavisita"
    );
    Task<PersonaPerfilDto?> ObtenerPerfilPersonaAsync(int id);
    Task<IEnumerable<HistorialAccesoDto>> ObtenerHistorialPersonaAsync(int personaId);

    // ── Catálogos ─────────────────────────────────────────────────────────────
    Task<bool> CrearAreaAsync(CatalogoCreateDto dto);
    Task<bool> ToggleAreaAsync(int id);

    /// <summary>
    /// Crea un motivo de visita. Requiere TipoPersona ("Visitante" | "Proveedor" | "Colaborador")
    /// para que los formularios puedan filtrar solo sus motivos correspondientes.
    /// </summary>
    Task<bool> CrearMotivoAsync(MotivoCreateDto dto);          // ← usa MotivoCreateDto, no CatalogoCreateDto
    Task<bool> ToggleMotivoAsync(int id);

    Task<bool> CrearTipoIdAsync(CatalogoCreateDto dto);
    Task<bool> ToggleTipoIdAsync(int id);

    Task<IEnumerable<AreaDto>> GetAreasAsync();
    Task<IEnumerable<MotivoDto>> GetMotivosAsync();             // Devuelve todos con TipoPersona — para admin
    Task<IEnumerable<TipoIdDto>> GetTiposIdAsync();

    // ── Guardias (Operadores) ─────────────────────────────────────────────────
    Task<(IEnumerable<GuardiaListDto> Items, int Total)> ObtenerGuardiasAsync(
        string? busqueda, int pagina, int porPagina);
    Task<bool> ActualizarGuardiaAsync(int id, GuardiaUpdateDto dto);

    // ── Perfiles (Usuarios del sistema) ──────────────────────────────────────
    Task<List<UsuarioSinPerfilDto>> ObtenerUsuariosSinPerfilAsync();
    Task<bool> CrearPerfilAsync(CrearPerfilRequest request);
    Task<bool> ActualizarEstadoPerfilAsync(int perfilId, bool activo);

    // ── Exportaciones ─────────────────────────────────────────────────────────
    Task<byte[]> ExportarExcelHoyAsync();
    Task<byte[]> ExportarPdfHoyAsync();
}