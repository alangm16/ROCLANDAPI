using RCD.GuardiaRelevo.Infrastructure.DependencyInjection;
using RCD.GuardiaRelevo.Web.Controllers.Mobile;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RCD.Shared.Kernel.Modularity;

namespace RCD.GuardiaRelevo.Module
{
    public class GuardiaRelevoModule : IRoclandModule
    {
        // 1. Identificadores del módulo
        public string Name => "GuardiaRelevo";
        public string Version => "1.0.0";

        // 2. Inyección de dependencias (IoC) centralizada
        public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
        {
            // A. Registrar los Controladores del módulo para que la API los descubra
            services.AddControllers()
                .AddApplicationPart(typeof(Web.Controllers.Mobile.AuthController).Assembly);

            // B. Delegar la inyección a tu capa de infraestructura
            services.AddGuardiaRelevoModule(configuration);

        }

        // 3. Configuración del Pipeline HTTP
        public void ConfigureApplication(IApplicationBuilder app)
        {

        }
    }
}
