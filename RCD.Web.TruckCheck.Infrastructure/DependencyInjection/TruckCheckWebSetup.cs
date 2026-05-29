using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RCD.Web.TruckCheck.Application.Interfaces;
using RCD.Web.TruckCheck.Infrastructure.Services;
using RCD.Web.TruckCheck.Infrastructure.Data;

namespace RCD.Web.TruckCheck.Infrastructure;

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

        services.AddScoped<IChecklistService, ChecklistService>();
        services.AddScoped<IChoferService, ChoferService>();
        services.AddScoped<ISucursalService, SucursalService>();
        services.AddScoped<IVehiculoService, VehiculoService>();

        return services;
    }
}