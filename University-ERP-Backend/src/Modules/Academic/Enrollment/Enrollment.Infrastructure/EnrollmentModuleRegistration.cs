namespace Enrollment.Infrastructure;

using Enrollment.Application.Abstractions;
using Enrollment.Infrastructure.Persistence;
using Enrollment.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

public static class EnrollmentModuleRegistration
{
    public static IServiceCollection AddEnrollmentModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        services.AddDbContext<EnrollmentDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "enrollment")));

        return services.AddEnrollmentInfrastructure();
    }

    public static IServiceCollection AddEnrollmentInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<ITermRegistrationRepository, TermRegistrationRepository>();
        services.AddScoped<IWaitlistRepository, WaitlistRepository>();
        return services;
    }
}
