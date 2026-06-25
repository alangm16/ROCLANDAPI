using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RCD.GuardiaRelevo.Infrastructure.DependencyInjection;
using RCD.Shared.Kernel.Modularity;

namespace RCD.GuardiaRelevo.Module
{
    public class GuardiaRelevoModule : IRoclandModule
    {
        // ── Identificación ────────────────────────────────────────────────────
        public string Name => "GuardiaRelevo";
        public string Version => "1.0.0";

        // ── Swagger docs propios del módulo ───────────────────────────────────
        public IEnumerable<ModuleSwaggerDoc> SwaggerDocs =>
        [
            new("web-guardiarelevo",
                "Rocland API — Guardia Relevo Web",
                "Módulo de bitácora de relevo para guardias"),

            new("mobile-guardiarelevo",
                "Rocland API — Guardia Relevo Mobile",
                "Módulo de bitácora de relevo para guardias (app móvil)"),
        ];

        // ── Políticas de autorización propias del módulo ──────────────────────
        public void ConfigureAuthorization(AuthorizationOptions options)
        {
            options.AddPolicy("GuardiaRelevoPolicy", policy =>
                policy.RequireAuthenticatedUser()
                      .RequireRole("Guardia", "Supervisor", "Gerente")
                      .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme));
        }

        // ── IoC ───────────────────────────────────────────────────────────────
        public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
        {
            services.AddControllers()
                .AddApplicationPart(typeof(Web.Controllers.Mobile.AuthController).Assembly);

            services.AddGuardiaRelevoModule(configuration);
        }

        // ── Pipeline HTTP ─────────────────────────────────────────────────────
        public void ConfigureApplication(IApplicationBuilder app) { }
    }
}