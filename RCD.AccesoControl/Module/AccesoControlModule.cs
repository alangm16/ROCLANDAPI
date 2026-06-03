using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RCD.Shared.Kernel.Modularity; 
using RCD.AccesoControl.Infrastructure; 
using RCD.AccesoControl.Infrastructure.Hubs;
namespace RCD.AccesoControl.Module;

public class AccesoControlModule : IRoclandModule
{
    // 1. Identificadores del módulo
    public string Name => "AccesoControl";
    public string Version => "1.0.0";

    // 2. Inyección de dependencias (IoC) centralizada
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        // A. Registrar los Controladores del módulo para que la API los descubra
        services.AddControllers()
            .AddApplicationPart(typeof(RCD.AccesoControl.Web.Controllers.Web.AdminController).Assembly);

        services.AddControllers()
            .AddApplicationPart(typeof(RCD.AccesoControl.Web.Controllers.Mob.AuthController).Assembly);

        // B. Delegar la inyección a tu capa de infraestructura
        // (Esto llama al método AddAccesoControlWebModule que ya tienes en AccesoControlWebSetup.cs)
        services.AddAccesoControlWebModule(configuration);

    }

    // 3. Configuración del Pipeline HTTP
    public void ConfigureApplication(IApplicationBuilder app)
    {

        if (app is WebApplication webApp)
        {
            webApp.MapHub<AccesoControlHub>("/accesohub");
        }
    }
}