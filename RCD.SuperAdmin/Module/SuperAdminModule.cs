using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RCD.Shared.Kernel.Modularity;
using RCD.SuperAdmin.Infrastructure.DependencyInjection;

namespace RCD.SuperAdmin.Module
{
    public class SuperAdminModule : IRoclandModule
    {
        // ── Identificación ────────────────────────────────────────────────────
        public string Name => "SuperAdmin";
        public string Version => "1.0.0";

        // ── Swagger docs propios del módulo ───────────────────────────────────
        public IEnumerable<ModuleSwaggerDoc> SwaggerDocs =>
        [
            new("superadmin",
                "Rocland API — Super Admin",
                "Módulo de administración general"),
        ];

        // ── Políticas de autorización propias del módulo ──────────────────────
        public void ConfigureAuthorization(AuthorizationOptions options)
        {
            options.AddPolicy("SuperAdminPolicy", policy =>
                policy.RequireAuthenticatedUser()
                      .RequireRole("SuperAdmin", "Admin")
                      .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme));
        }

        // ── IoC ───────────────────────────────────────────────────────────────
        public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
        {
            services.AddControllers()
                .AddApplicationPart(typeof(RCD.SuperAdmin.Web.Controllers.AuthController).Assembly);

            services.AddSuperAdminInfrastructure(configuration);
        }

        // ── Pipeline HTTP ─────────────────────────────────────────────────────
        public void ConfigureApplication(IApplicationBuilder app) { }
    }
}