using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RCD.TruckCheck.Application.Interfaces;
using RCD.TruckCheck.Infrastructure.Data;
using RCD.TruckCheck.Infrastructure.Services;

namespace RCD.TruckCheck.Infrastructure;

public static class TruckCheckWebSetup
{
    public static IServiceCollection AddTruckCheckWebModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext
        services.AddDbContext<TruckChecklistDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("TruckCheckDb"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory_TruckCheck")
            )
        );

        services.AddAuthorization(options =>
        {
            options.AddPolicy("TruckCheckMobilePolicy", policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim("nombreRol", "Guardia")  // desde SA
                      .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme));
        });

        services.AddScoped<IChecklistService, ChecklistService>();
        services.AddScoped<IChoferService, ChoferService>();
        services.AddScoped<ISucursalService, SucursalService>();
        services.AddScoped<IVehiculoService, VehiculoService>();

        return services;
    }
}