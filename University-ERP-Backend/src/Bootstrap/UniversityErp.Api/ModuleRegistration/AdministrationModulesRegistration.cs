namespace UniversityErp.Api.ModuleRegistration;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Finance.Infrastructure;
using Finance.Application;
using HumanResources.Infrastructure;
using HumanResources.Application;
using Procurement.Infrastructure;
using Procurement.Application;
using AssetManagement.Infrastructure;
using AssetManagement.Application;
using Payroll.Infrastructure;
using Payroll.Application;
using Transport.Infrastructure;
using Transport.Application;
using Facilities.Infrastructure;
using Facilities.Application;
using Inventory.Infrastructure;
using Inventory.Application;
using MessCanteen.Infrastructure;
using MessCanteen.Application;
using Library.Infrastructure;
using Library.Application;

public static class AdministrationModulesRegistration
{
    public static IServiceCollection AddAdministrationCluster(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddFinanceModule(configuration);
        services.AddHumanResourcesModule(configuration);
        services.AddPayrollModule(configuration);
        services.AddFacilitiesModule(configuration);
        services.AddLibraryModule(configuration);
        services.AddAssetManagementModule(configuration);
        services.AddInventoryModule(configuration);
        services.AddMessCanteenModule(configuration);
        services.AddProcurementModule(configuration);
        services.AddTransportModule(configuration);
        services.AddProcurementApplicationModule();
        services.AddAssetManagementApplicationModule();
        services.AddHumanResourcesApplicationModule();
        services.AddFinanceApplicationModule();
        services.AddPayrollApplicationModule();
        services.AddTransportApplicationModule();
        services.AddFacilitiesApplicationModule();
        services.AddInventoryApplicationModule();
        services.AddMessCanteenApplicationModule();
        services.AddLibraryApplicationModule();
        return services;
    }
}
