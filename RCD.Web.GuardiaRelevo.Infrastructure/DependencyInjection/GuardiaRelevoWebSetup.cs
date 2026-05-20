using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Infrastructure.Data;
using RCD.Web.GuardiaRelevo.Infrastructure.Services;
namespace RCD.Web.GuardiaRelevo.Infrastructure;

public static class GuardiaRelevoSetup
{
    public static IServiceCollection AddGuardiaRelevoModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext
        services.AddDbContext<GuardiaRelevoDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("GuardiaRelevoDb"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_GuardiaRelevo")
            )
        );

        // Repositorios
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IChecklistPuntoService, ChecklistPuntoService>();
        services.AddScoped<IChecklistRespuestaService, ChecklistRespuestaService>();
        services.AddScoped<IConfigTurnoService, ConfigTurnoService>();
        services.AddScoped<IIncidenciaService, IncidenciaService>();
        services.AddScoped<IParticipanteService, ParticipanteService>();
        services.AddScoped<IPerfilService, PerfilService>();
        services.AddScoped<IRelevoService, RelevoService>();
        services.AddScoped<IAsignacionBaseService, AsignacionBaseService>();

        return services;
    }
}