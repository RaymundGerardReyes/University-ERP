namespace Transport.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Transport.Application.Abstractions;
using Transport.Infrastructure.Persistence;
using Transport.Infrastructure.Repositories;

public static class TransportModuleRegistration
{
    public static IServiceCollection AddTransportModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        services.AddDbContext<TransportDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "transport")));

        return services.AddTransportInfrastructure();
    }

    public static IServiceCollection AddTransportInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IBusRouteRepository, BusRouteRepository>();
        return services;
    }
}
