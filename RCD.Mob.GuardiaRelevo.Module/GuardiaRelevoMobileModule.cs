using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RCD.Mob.GuardiaRelevo.Infrastructure.DependencyInjection;
using RCD.Mob.GuardiaRelevo.Web.Controllers;
using RCD.Shared.Kernel.Modularity;

namespace RCD.Mob.GuardiaRelevo.Infrastructure;

public class GuardiaRelevoMobileModule : IRoclandModule
{
    public string Name => "GuardiaRelevoMobile";
    public string Version => "1.0.0";

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        // Registrar los controllers de este módulo (Mobile)
        services.AddControllers()
            .AddApplicationPart(typeof(Web.Controllers.AuthController).Assembly);

        // Registrar política de autorización Mobile
        services.AddGuardiaRelevoMobileModule(configuration);
    }

    public void ConfigureApplication(IApplicationBuilder app)
    {
        // Usa el mismo Hub que el módulo Web: /accesohub
    }
}