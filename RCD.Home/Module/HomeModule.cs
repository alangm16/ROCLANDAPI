using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using RCD.Shared.Kernel.Modularity;
using RCD.Home.Infrastructure;

namespace RCD.Home.Module;

public class HomeModule : IRoclandModule
{
    // ── Identificación ────────────────────────────────────────────────────────
    public string Name => "Home";
    public string Version => "1.0.0";

    // ── Swagger docs propios del módulo ───────────────────────────────────────
    public IEnumerable<ModuleSwaggerDoc> SwaggerDocs =>
    [
        new("web-home",
            "Rocland API — Home Web",
            "Módulo para Home (plataforma web)"),
    ];

    // ── IoC ───────────────────────────────────────────────────────────────────
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers()
            .AddApplicationPart(typeof(RCD.Home.Web.Controllers.Web.ContactoController).Assembly);

        services.AddHomeWebModule(configuration);
    }

    // ── Pipeline HTTP ─────────────────────────────────────────────────────────
    public void ConfigureApplication(IApplicationBuilder app)
    {
        var configuration = app.ApplicationServices.GetRequiredService<IConfiguration>();

        var rutaFisica = configuration["Home:Imagenes:RutaFisica"]
            ?? @"C:\AppData\LandingImages\Ofertas";

        var urlPublica = configuration["Home:Imagenes:UrlPublica"]
            ?? "/media/ofertas";

        if (!Directory.Exists(rutaFisica))
            Directory.CreateDirectory(rutaFisica);

        // Solo estos 3 tipos se sirven; cualquier otra extensión en la carpeta
        // (aunque no debería existir ninguna) se ignora por completo.
        var proveedorTipos = new FileExtensionContentTypeProvider();
        proveedorTipos.Mappings.Clear();
        proveedorTipos.Mappings[".jpg"] = "image/jpeg";
        proveedorTipos.Mappings[".jpeg"] = "image/jpeg";
        proveedorTipos.Mappings[".png"] = "image/png";
        proveedorTipos.Mappings[".webp"] = "image/webp";

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(rutaFisica),
            RequestPath = urlPublica,
            ContentTypeProvider = proveedorTipos,
            ServeUnknownFileTypes = false, // si no está en la whitelist, 404 — nunca se sirve "por si acaso"
            HttpsCompression = Microsoft.AspNetCore.Http.Features.HttpsCompressionMode.Compress
        });
    }
}