using Brushka.BuildingBlocks.Infrastructure.Bootstrap;
using Brushka.Usage.Application;
using Brushka.Usage.Application.Intervals;
using Brushka.Usage.Domain.Days;
using Brushka.Usage.Domain.Intervals;
using Brushka.Usage.Infrastructure.Data;
using Brushka.Usage.Infrastructure.Intervals;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Usage.Infrastructure.Bootstrap;

public static class UsageInfrastructureBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddUsageInfrastructure()
        {
            services.AddModuleDbContext<UsageDbContext>(UsageDbContext.Schema, UsageModule.Key);
            services.AddRepositories<UsageInterval, UsageDbContext>();
            services.AddRepositories<DailyUsage, UsageDbContext>();
            return services.AddScoped<IUsageLock, AdvisoryUsageLock>();
        }
    }
}
