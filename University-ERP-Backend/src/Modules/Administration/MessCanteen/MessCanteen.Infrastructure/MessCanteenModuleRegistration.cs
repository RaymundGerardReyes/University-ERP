namespace MessCanteen.Infrastructure;

using MessCanteen.Application.Abstractions;
using MessCanteen.Infrastructure.Persistence;
using MessCanteen.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

public static class MessCanteenModuleRegistration
{
    public static IServiceCollection AddMessCanteenModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        services.AddDbContext<MessCanteenDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "canteen")));

        return services.AddMessCanteenInfrastructure();
    }

    public static IServiceCollection AddMessCanteenInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IMessCanteenRepository, MessCanteenRepository>();
        return services;
    }
}
