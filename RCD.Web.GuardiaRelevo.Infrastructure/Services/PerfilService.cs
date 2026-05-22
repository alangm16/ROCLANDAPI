// Infrastructure/Services/PerfilService.cs
using Microsoft.EntityFrameworkCore;
using RCD.Web.GuardiaRelevo.Application.DTOs;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Domain.Models.Entities;
using RCD.Web.GuardiaRelevo.Infrastructure.Data;

namespace RCD.Web.GuardiaRelevo.Infrastructure.Services;

public class PerfilService : IPerfilService
{
    private readonly GuardiaRelevoDbContext _context;
    private readonly ITorreonDateTimeProvider _dateTimeProvider;

    public PerfilService(GuardiaRelevoDbContext context, ITorreonDateTimeProvider dateTimeProvider)
    {
        _context = context;
        _dateTimeProvider = dateTimeProvider;
    }

    // --- Perfil CRUD ---
    public async Task<PerfilResponse> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var perfil = await _context.Perfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Perfil con Id {id} no encontrado.");
        return MapToResponse(perfil);
    }

    public async Task<PerfilResponse> GetBySuperAdminUsuarioIdAsync(int superAdminUsuarioId, CancellationToken ct = default)
    {
        var perfil = await _context.Perfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.SuperAdminUsuarioId == superAdminUsuarioId && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Perfil para SuperAdminUsuarioId {superAdminUsuarioId} no encontrado.");
        return MapToResponse(perfil);
    }

    public async Task<IReadOnlyList<UsuarioSuperAdminAsignadoDto>> GetUsuariosAsignadosAProyectoAsync(CancellationToken ct = default)
    {
        const string sql = @"
        SELECT 
            u.Id AS SuperAdminUsuarioId,
            u.NombreCompleto,
            u.Username,
            u.Email,
            r.Nombre AS RolProyecto,
            CAST(
                CASE WHEN p.Id IS NOT NULL THEN 1 ELSE 0 END 
            AS BIT) AS TienePerfilLocal,
            p.Id AS PerfilLocalId
        FROM TBL_ROCLAND_SUPERADMIN_USUARIOS u
        INNER JOIN TBL_ROCLAND_SUPERADMIN_PROYECTO_USUARIO_ROL pur 
            ON pur.UsuarioId = u.Id AND pur.Activo = 1
        INNER JOIN TBL_ROCLAND_SUPERADMIN_PROYECTOS proy 
            ON proy.Id = pur.ProyectoId 
           AND proy.Codigo = 'guardia-relevo' 
           AND proy.Activo = 1
        INNER JOIN TBL_ROCLAND_SUPERADMIN_ROLES r 
            ON r.Id = pur.RolId AND r.Activo = 1
        LEFT JOIN TBL_ROCLAND_RELEVO_PERFILES p 
            ON p.SuperAdminUsuarioId = u.Id AND p.Activo = 1
        WHERE u.Activo = 1
        ORDER BY u.NombreCompleto;
    ";

        var result = await _context.Database
            .SqlQueryRaw<UsuarioSuperAdminAsignadoDto>(sql)
            .ToListAsync(ct);

        return result;
    }

    public async Task<IReadOnlyList<PerfilSummaryResponse>> GetActivosAsync(string? turno = null, CancellationToken ct = default)
    {
        var query = _context.Perfiles.AsNoTracking().Where(p => p.Activo);
        if (!string.IsNullOrEmpty(turno))
            query = query.Where(p => p.Turno == turno);
        var perfiles = await query.OrderBy(p => p.NombreCompleto).ToListAsync(ct);
        return perfiles.Select(MapToSummary).ToList();
    }

    public async Task<PerfilResponse> CrearAsync(CrearPerfilRequest request, CancellationToken ct = default)
    {
        var existe = await _context.Perfiles.AnyAsync(p => p.SuperAdminUsuarioId == request.SuperAdminUsuarioId && p.Activo, ct);
        if (existe)
            throw new InvalidOperationException($"Ya existe un perfil activo para el usuario {request.SuperAdminUsuarioId}.");

        var perfil = new Perfil
        {
            SuperAdminUsuarioId = request.SuperAdminUsuarioId,
            NombreCompleto = request.NombreCompleto,
            NumeroEmpleado = request.NumeroEmpleado,
            Turno = request.Turno,
            Activo = true
        };
        _context.Perfiles.Add(perfil);
        await _context.SaveChangesAsync(ct);
        return MapToResponse(perfil);
    }

    public async Task<PerfilResponse> ActualizarAsync(int id, ActualizarPerfilRequest request, CancellationToken ct = default)
    {
        var perfil = await _context.Perfiles.FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Perfil con Id {id} no encontrado.");
        perfil.NombreCompleto = request.NombreCompleto;
        perfil.NumeroEmpleado = request.NumeroEmpleado;
        perfil.Turno = request.Turno;
        await _context.SaveChangesAsync(ct);
        return MapToResponse(perfil);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var perfil = await _context.Perfiles.FirstOrDefaultAsync(p => p.Id == id && p.Activo, ct)
            ?? throw new KeyNotFoundException($"Perfil con Id {id} no encontrado.");
        // Verificar si tiene participaciones activas hoy
        var hoy = _dateTimeProvider.TodayLocal;
        var tieneActividad = await _context.Participantes
            .AnyAsync(p => p.PerfilId == id && p.Activo && p.Relevo.Fecha == hoy && p.Estado != "Completado", ct);
        if (tieneActividad)
            throw new InvalidOperationException("No se puede desactivar el perfil porque tiene turnos pendientes o en curso hoy.");
        perfil.Activo = false;
        await _context.SaveChangesAsync(ct);
    }

    // --- Auth ---
    public async Task<PerfilContextoDto?> ObtenerPerfilContextoAsync(int superAdminUsuarioId)
    {
        // Buscar perfil local
        var perfil = await _context.Perfiles
            .FirstOrDefaultAsync(p => p.SuperAdminUsuarioId == superAdminUsuarioId);
        // Validar usuario en SuperAdmin
        var usuarioSA = await _context.Database
            .SqlQueryRaw<UsuarioSuperAdminDto>(
                @"SELECT Id, NombreCompleto, Activo FROM TBL_ROCLAND_SUPERADMIN_USUARIOS WHERE Id = {0}",
                superAdminUsuarioId)
            .FirstOrDefaultAsync();
        if (usuarioSA == null || !usuarioSA.Activo)
            return null;

        // Verificar rol Guardia en proyecto 'guardia-relevo'
        var esGuardia = await _context.Database
            .SqlQueryRaw<int>(
                @"SELECT COUNT(1) AS Value
                  FROM TBL_ROCLAND_SUPERADMIN_PROYECTO_USUARIO_ROL pur
                  INNER JOIN TBL_ROCLAND_SUPERADMIN_PROYECTOS p ON pur.ProyectoId = p.Id
                  INNER JOIN TBL_ROCLAND_SUPERADMIN_ROLES r ON pur.RolId = r.Id
                  WHERE pur.UsuarioId = {0}
                    AND p.Codigo = 'guardia-relevo'
                    AND r.Nombre = 'Guardia'
                    AND pur.Activo = 1 AND p.Activo = 1 AND r.Activo = 1",
                superAdminUsuarioId)
            .FirstOrDefaultAsync();
        if (esGuardia == 0)
            return null;

        if (perfil != null)
        {
            if (!perfil.Activo) return null;
            if (perfil.NombreCompleto != usuarioSA.NombreCompleto)
            {
                perfil.NombreCompleto = usuarioSA.NombreCompleto;
                perfil.FechaModificacion = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }
            return new PerfilContextoDto(
                perfil.Id, perfil.SuperAdminUsuarioId, perfil.NombreCompleto,
                string.Empty, 0, perfil.Turno, perfil.NumeroEmpleado);
        }

        // Crear perfil automáticamente
        var nuevoPerfil = new Perfil
        {
            SuperAdminUsuarioId = superAdminUsuarioId,
            NombreCompleto = usuarioSA.NombreCompleto,
            Activo = true,
            FechaCreacion = DateTime.UtcNow
        };
        _context.Perfiles.Add(nuevoPerfil);
        await _context.SaveChangesAsync();
        return new PerfilContextoDto(
            nuevoPerfil.Id, nuevoPerfil.SuperAdminUsuarioId, nuevoPerfil.NombreCompleto,
            string.Empty, 0, null, null);
    }

    // Mapeos privados
    private static PerfilResponse MapToResponse(Perfil p) => new()
    {
        Id = p.Id,
        SuperAdminUsuarioId = p.SuperAdminUsuarioId,
        NombreCompleto = p.NombreCompleto,
        NumeroEmpleado = p.NumeroEmpleado,
        Turno = p.Turno,
        Activo = p.Activo,
        FechaCreacion = p.FechaCreacion,
        CreadoPor = p.CreadoPor,
        FechaModificacion = p.FechaModificacion,
        ModificadoPor = p.ModificadoPor
    };
    private static PerfilSummaryResponse MapToSummary(Perfil p) => new()
    {
        Id = p.Id,
        NombreCompleto = p.NombreCompleto,
        NumeroEmpleado = p.NumeroEmpleado,
        Turno = p.Turno,
        Activo = p.Activo
    };
    private class UsuarioSuperAdminDto { public int Id { get; set; } public string NombreCompleto { get; set; } = ""; public bool Activo { get; set; } }
}