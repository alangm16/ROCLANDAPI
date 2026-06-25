using RCD.GuardiaRelevo.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RCD.GuardiaRelevo.Application.Interfaces;
using RCD.GuardiaRelevo.Infrastructure.Services;

namespace RCD.GuardiaRelevo.Infrastructure.DependencyInjection
{
    public static class GuardiaRelevoSetup
    {
        public static IServiceCollection AddGuardiaRelevoModule(
        this IServiceCollection services,
        IConfiguration configuration)
        {
            // DbContext
            services.AddDbContext<GuardiaRelevoDbContext>((sp, options) =>
            {
                options.UseSqlServer(configuration.GetConnectionString("GuardiaRelevoDb"));
            });

            services.AddScoped<IChecklistService, ChecklistService>();
            services.AddScoped<IFotosService, FotosService>();
            services.AddScoped<IIncidenciasService, IncidenciasService>();
            services.AddScoped<IPuntosService, PuntosService>();
            services.AddScoped<IDashboardService, DashboardService>();

            return services;
        }
    }
}
