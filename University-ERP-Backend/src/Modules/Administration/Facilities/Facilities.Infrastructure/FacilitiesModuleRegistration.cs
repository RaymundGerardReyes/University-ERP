namespace Facilities.Infrastructure;

using Contracts.PublicApiContracts.Governance;
using Facilities.Application.Abstractions;
using Facilities.Infrastructure.Persistence;
using Facilities.Infrastructure.Repositories;
using Facilities.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

public static class FacilitiesModuleRegistration
{
    public static IServiceCollection AddFacilitiesModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        services.AddDbContext<FacilitiesDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "facilities")));

        return services.AddFacilitiesInfrastructure();
    }

    public static IServiceCollection AddFacilitiesInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IFacilityReservationRepository, FacilityReservationRepository>();
        services.AddScoped<IFacilitiesSpaceAvailabilityApi, FacilitiesSpaceAvailabilityApiAdapter>();
        return services;
    }
}
