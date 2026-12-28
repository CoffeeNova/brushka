using Brushka.BuildingBlocks.Application.Bootstrap;
using Brushka.Families.Contracts.Children;
using Brushka.Usage.Application.Intervals;
using Brushka.Usage.Application.Intervals.RemoveChildUsage;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Usage.Application.Bootstrap;

public static class UsageApplicationBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddUsageApplication() =>
            services
                .AddScoped<IUsageRecorder, UsageRecorder>()
                .AddIntegrationEventHandler<ChildProfileRemoved, RemoveChildUsageHandler>();
    }
}
