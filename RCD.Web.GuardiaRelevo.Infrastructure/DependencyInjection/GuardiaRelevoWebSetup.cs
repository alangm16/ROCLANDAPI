using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RCD.Web.GuardiaRelevo.Application.Interfaces;
using RCD.Web.GuardiaRelevo.Infrastructure.Data;
using RCD.Web.GuardiaRelevo.Infrastructure.Services;
using RCD.Web.GuardiaRelevo.Infrastructure.Time;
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

        services.AddScoped<IAppConfigService, AppConfigService>();
        services.AddScoped<IChecklistService, ChecklistService>();
        services.AddScoped<IGeneracionRelevoService, GeneracionRelevoService>();
        services.AddScoped<IIncidenciaService, IncidenciaService>();
        services.AddScoped<IPerfilService, PerfilService>();
        services.AddScoped<IRelevoService, RelevoService>();
        services.AddScoped<IRondinService, RondinService>();
        services.AddScoped<ITurnoConfiguracionService, TurnoConfiguracionService>();
        services.AddScoped<ITorreonDateTimeProvider, TorreonDateTimeProvider>();

        return services;
    }
}