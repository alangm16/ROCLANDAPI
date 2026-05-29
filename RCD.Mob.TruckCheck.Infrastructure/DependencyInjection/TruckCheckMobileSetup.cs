using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace RCD.Mob.TruckCheck.Infrastructure.DependencyInjection;

public static class TruckCheckMobileSetup
{
    public static IServiceCollection AddTruckCheckMobileModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Política exclusiva para app móvil de guardias.
        // Exige token JWT válido y que el claim "nombreRol" sea "Guardia".
        services.AddAuthorization(options =>
        {
            options.AddPolicy("TruckCheckMobilePolicy", policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim("nombreRol", "Guardia")  // desde SA
                      .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme));
        });

        return services;
    }
}
