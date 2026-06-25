using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RCD.Shared.Kernel.Modularity;
using RCD.TruckCheck.Infrastructure;

namespace RCD.TruckCheck.Module;

public class TruckCheckModule : IRoclandModule
{
    // ── Identificación ────────────────────────────────────────────────────────
    public string Name => "TruckCheck";
    public string Version => "1.0.0";

    // ── Swagger docs propios del módulo ───────────────────────────────────────
    public IEnumerable<ModuleSwaggerDoc> SwaggerDocs =>
    [
        new("web-truckcheck",
            "Rocland API — Truck Check Web",
            "Módulo de checklist para camiones (plataforma web)"),

        new("mob-truckcheck",
            "Rocland API — Truck Check Mobile",
            "Módulo de checklist para camiones (app móvil)"),
    ];

    // ── Políticas de autorización propias del módulo ──────────────────────────
    public void ConfigureAuthorization(AuthorizationOptions options)
    {
        options.AddPolicy("TruckCheckWebPolicy", policy =>
            policy.RequireAuthenticatedUser()
                  .RequireRole("Gerente", "Supervisor", "Guardia")
                  .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme));

        options.AddPolicy("TruckCheckMobilePolicy", policy =>
            policy.RequireAuthenticatedUser()
                  .RequireRole("Guardia")
                  .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme));
    }

    // ── IoC ───────────────────────────────────────────────────────────────────
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers()
            .AddApplicationPart(typeof(RCD.TruckCheck.Web.Controllers.Web.AuthController).Assembly)
            .AddApplicationPart(typeof(RCD.TruckCheck.Web.Controllers.Mob.AuthController).Assembly);

        services.AddTruckCheckWebModule(configuration);
    }

    // ── Pipeline HTTP ─────────────────────────────────────────────────────────
    public void ConfigureApplication(IApplicationBuilder app) { }
}