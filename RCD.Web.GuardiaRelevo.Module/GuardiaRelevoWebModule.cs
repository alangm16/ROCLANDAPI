using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RCD.Web.GuardiaRelevo.Infrastructure;
using RCD.Web.GuardiaRelevo.Web.Controllers;
using RCD.Shared.Kernel.Modularity;

namespace RCD.Web.GuardiaRelevo.Module;

public class GuardiaRelevoWebModule : IRoclandModule
{
    public string Name => "GuardiaRelevoWeb";
    public string Version => "1.0.0";

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        // Registrar controllers del módulo
        services.AddControllers()
            .AddApplicationPart(typeof(PerfilController).Assembly);

        // Registrar infraestructura del módulo
        services.AddGuardiaRelevoModule(configuration);
        //services.AddScoped<IAuthService, AuthService>();
    }

    public void ConfigureApplication(IApplicationBuilder app)
    {
        // Sin hubs SignalR ni middlewares específicos por ahora
    }
}