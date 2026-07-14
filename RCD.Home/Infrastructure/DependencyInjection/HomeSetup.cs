using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RCD.Home.Application.Interfaces;
using RCD.Home.Infrastructure.Options;
using RCD.Home.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using RCD.Home.Infrastructure.Data;

namespace RCD.Home.Infrastructure;

public static class HomeSetup
{
    public static IServiceCollection AddHomeWebModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<HomeDbContext>((sp, options) =>
        {
            options.UseSqlServer(configuration.GetConnectionString("HomeDb"));
        });

        services.AddHttpContextAccessor();

        services.Configure<MailjetOptions>(configuration.GetSection("Home:Mailjet"));
        services.AddHttpClient<IMailjetEmailService, MailjetEmailService>();
        services.AddScoped<IContactoService, ContactoService>();
        services.AddScoped<IImagenStorageService, ImagenStorageService>();
        services.AddScoped<IOfertaImagenService, OfertaImagenService>();

        return services;
    }
}