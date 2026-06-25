using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RCD.AccesoControl.Application.Interfaces;
using RCD.AccesoControl.Infrastructure.Data;
using RCD.AccesoControl.Infrastructure.Services;
using RCD.AccesoControl.Infrastructure.Settings;
using RCD.AccesoControl.Web.Services;

namespace RCD.AccesoControl.Infrastructure
{
    public static class AccesoControlWebSetup
    {
        public static IServiceCollection AddAccesoControlWebModule(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // 1. Interceptor de auditoría
            services.AddScoped<AccesoControlAuditInterceptor>();

            // 2. DbContext con el interceptor
            services.AddDbContext<AccesoControlWebDbContext>((sp, options) =>
            {
                var interceptor = sp.GetRequiredService<AccesoControlAuditInterceptor>();
                options.UseSqlServer(configuration.GetConnectionString("AccesoControlDb"))
                       .AddInterceptors(interceptor);
            });

            // 3. Servicios
            services.AddScoped<IAccesoService, AccesoService>();
            services.AddScoped<IAdminService, AdminService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<ICatalogoService, CatalogoService>();

            // 4. Background services
            services.AddHostedService<CierreAutomaticoService>();

            services.AddMemoryCache();

            return services;
        }
    }
}