using RCD.TruckCheck.Application.DTOs;
using RCD.TruckCheck.Application.DTOs.ViewsDtos;

namespace RCD.TruckCheck.Application.Interfaces
{
    public interface IMantenimientoService
    {
        // ─────────────────────────────────────────────────────────────
        // TIPOS DE MANTENIMIENTO  (gerente)
        // ─────────────────────────────────────────────────────────────

        Task<IEnumerable<TipoMantenimientoDto>> GetTiposAsync(bool soloActivos = true);
        Task<TipoMantenimientoDto> GetTipoByIdAsync(int id);

        /// Valida que el nombre no esté duplicado.
        Task<TipoMantenimientoDto> CrearTipoAsync(CrearTipoMantenimientoDto dto);

        /// Bloquea desactivar si el tipo tiene programas activos asociados.
        Task<TipoMantenimientoDto> ActualizarTipoAsync(int id, ActualizarTipoMantenimientoDto dto);


        // ─────────────────────────────────────────────────────────────
        // PROGRAMAS DE MANTENIMIENTO  (gerente)
        // ─────────────────────────────────────────────────────────────

        Task<IEnumerable<ProgramaMantenimientoDto>> GetProgramasAsync(bool soloActivos = true);
        Task<IEnumerable<ProgramaMantenimientoDto>> GetProgramasByVehiculoAsync(int idVehiculo);
        Task<ProgramaMantenimientoDto> GetProgramaByIdAsync(int id);

        /// Valida: vehículo activo, tipo activo, combinación no duplicada,
        /// al menos un intervalo con valor.
        Task<ProgramaMantenimientoDto> CrearProgramaAsync(CrearProgramaMantenimientoDto dto);

        /// Al activar: valida que al menos un intervalo tenga valor.
        Task<ProgramaMantenimientoDto> ActualizarProgramaAsync(int id, ActualizarProgramaMantenimientoDto dto);


        // ─────────────────────────────────────────────────────────────
        // HISTORIAL DE MANTENIMIENTOS  (supervisor / gerente)
        // ─────────────────────────────────────────────────────────────

        /// Historial ordenado por FechaRealizacion DESC.
        Task<IEnumerable<MantenimientoDto>> GetHistorialAsync(FiltroHistorialMantenimientoDto filtros);
        Task<MantenimientoDto> GetMantenimientoByIdAsync(int id);

        /// Resuelve IdSupervisor desde ICurrentUserService.
        /// Valida que KmAlMomento no sea menor al UltimoKilometraje del vehículo.
        /// Valida que exista un programa activo para la combinación vehículo+tipo.
        Task<MantenimientoDto> RegistrarMantenimientoAsync(CrearMantenimientoDto dto);

        /// Permite corregir datos secundarios. No cambia vehículo ni tipo.
        Task<MantenimientoDto> ActualizarMantenimientoAsync(int id, ActualizarMantenimientoDto dto);

        Task<IEnumerable<TruckViajeDto>> GetViajesAsync(
            int? idVehiculo = null,
            DateTime? fechaDesde = null,
            DateTime? fechaHasta = null);

        Task<IEnumerable<TruckRendimientoDto>> GetRendimientoAsync(int? idVehiculo = null);

        /// Filtra por estado: OK | PROXIMO | VENCIDO | SIN HISTORIAL.
        /// Ordenado por PrioridadAlerta DESC.
        Task<IEnumerable<TruckAlertaMantenimientoDto>> GetAlertasMantenimientoAsync(
            int? idVehiculo = null,
            string? estado = null);

        Task<IEnumerable<TruckAlertaKmAnomaloDto>> GetAlertasKmAnomaloAsync(int? idVehiculo = null);
    }
}