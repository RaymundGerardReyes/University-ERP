namespace Procurement.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Procurement.Application.Abstractions;
using Procurement.Infrastructure.Persistence;
using Procurement.Infrastructure.Repositories;

public static class ProcurementModuleRegistration
{
    public static IServiceCollection AddProcurementModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        services.AddDbContext<ProcurementDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "procurement")));

        return services.AddProcurementInfrastructure();
    }

    public static IServiceCollection AddProcurementInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IPurchaseOrderRepository, PurchaseOrderRepository>();
        return services;
    }
}
