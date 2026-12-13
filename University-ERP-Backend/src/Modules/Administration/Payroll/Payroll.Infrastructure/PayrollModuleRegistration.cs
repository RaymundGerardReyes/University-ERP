namespace Payroll.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Payroll.Application.Abstractions;
using Payroll.Infrastructure.Persistence;
using Payroll.Infrastructure.Repositories;

public static class PayrollModuleRegistration
{
    public static IServiceCollection AddPayrollModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        services.AddDbContext<PayrollDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "payroll")));

        return services.AddPayrollInfrastructure();
    }

    public static IServiceCollection AddPayrollInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IPayslipRepository, PayslipRepository>();
        return services;
    }
}
