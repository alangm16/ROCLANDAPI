using RCD.Web.GuardiaRelevo.Application.DTOs;

namespace RCD.Web.GuardiaRelevo.Application.Interfaces;

public interface IAuthService
{
    Task<PerfilContextoDto?> ObtenerPerfilContextoAsync(int superAdminUsuarioId);
}