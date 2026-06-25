using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RCD.AccesoControl.Infrastructure;
using RCD.AccesoControl.Infrastructure.Hubs;
using RCD.Shared.Kernel.Modularity;

namespace RCD.AccesoControl.Module;

public class AccesoControlModule : IRoclandModule
{
    // ── Identificación ────────────────────────────────────────────────────────
    public string Name => "AccesoControl";
    public string Version => "1.0.0";

    // ── Swagger docs propios del módulo ───────────────────────────────────────
    public IEnumerable<ModuleSwaggerDoc> SwaggerDocs =>
    [
        new("web-accesocontrol",
            "Rocland API — Acceso Control Web",
            "Módulo de control de accesos (plataforma web)"),

        new("mobile-accesocontrol",
            "Rocland API — Acceso Control Mobile",
            "Módulo de control de accesos (app móvil guardias)"),
    ];

    // ── Políticas de autorización propias del módulo ──────────────────────────
    public void ConfigureAuthorization(AuthorizationOptions options)
    {
        options.AddPolicy("AccesoControlWebPolicy", policy =>
            policy.RequireAuthenticatedUser()
                  .RequireRole("SuperAdmin", "Gerente", "Supervisor")
                  .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme));

        options.AddPolicy("AccesoControlMobilePolicy", policy =>
                    policy.RequireAuthenticatedUser()
                          .RequireClaim("nombreRol", "Guardia")  // desde SA
                          .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme));
    }

    // ── Extracción del token JWT para SignalR (accesohub) ─────────────────────
    public Task OnJwtMessageReceived(MessageReceivedContext context)
    {
        var accessToken = context.Request.Query["access_token"];
        var path = context.HttpContext.Request.Path;

        if (!string.IsNullOrEmpty(accessToken) &&
            path.Value?.Contains("accesohub", StringComparison.OrdinalIgnoreCase) == true)
        {
            context.Token = accessToken;
        }

        return Task.CompletedTask;
    }

    // ── IoC ───────────────────────────────────────────────────────────────────
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers()
            .AddApplicationPart(typeof(RCD.AccesoControl.Web.Controllers.Web.AdminController).Assembly)
            .AddApplicationPart(typeof(RCD.AccesoControl.Web.Controllers.Mob.AuthController).Assembly);

        services.AddAccesoControlWebModule(configuration);
    }

    // ── Pipeline HTTP ─────────────────────────────────────────────────────────
    public void ConfigureApplication(IApplicationBuilder app)
    {
        if (app is WebApplication webApp)
            webApp.MapHub<AccesoControlHub>("/accesohub");
    }
}