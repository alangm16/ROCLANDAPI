using RCD.AccesoControl.Application.DTOs;

public interface IAuthService
{
    Task<PerfilContextoDto?> ObtenerPerfilContextoAsync(int superAdminUsuarioId);
}