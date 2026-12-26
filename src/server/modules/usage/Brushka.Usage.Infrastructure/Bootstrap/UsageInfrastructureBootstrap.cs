using Brushka.BuildingBlocks.Infrastructure.Bootstrap;
using Brushka.Usage.Application;
using Brushka.Usage.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Usage.Infrastructure.Bootstrap;

public static class UsageInfrastructureBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddUsageInfrastructure() =>
            services.AddModuleDbContext<UsageDbContext>(UsageDbContext.Schema, UsageModule.Key);
    }
}
