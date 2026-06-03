using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RCD.Shared.Kernel.Modularity; 
using RCD.TruckCheck.Infrastructure;

namespace RCD.TruckCheck.Module;

public class TruckCheckModule : IRoclandModule
{
    // 1. Identificadores del módulo
    public string Name => "TruckChecK";
    public string Version => "1.0.0";

    // 2. Inyección de dependencias (IoC) centralizada
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {

        // A. Registrar los Controladores del módulo para que la API los descubra
        services.AddControllers()
            .AddApplicationPart(typeof(RCD.TruckCheck.Web.Controllers.Web.AuthController).Assembly);

        services.AddControllers()
            .AddApplicationPart(typeof(RCD.TruckCheck.Web.Controllers.Mob.AuthController).Assembly);

        // B. Delegar la inyección a tu capa de infraestructura
        services.AddTruckCheckWebModule(configuration);

    }

    // 3. Configuración del Pipeline HTTP
    public void ConfigureApplication(IApplicationBuilder app)
    {

    }
}