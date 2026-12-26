using Brushka.BuildingBlocks.Application.Bootstrap;
using Brushka.Families.Application.Callers;
using Brushka.Families.Application.Children;
using Brushka.Families.Contracts.Callers;
using Brushka.Families.Contracts.Children;
using Brushka.Families.Domain.Children;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Families.Application.Bootstrap;

public static class FamiliesApplicationBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddFamiliesApplication() =>
            services
                .AddScoped<ICallerResolver, CallerResolver>()
                .AddScoped<IChildProfiles, ChildProfiles>()
                .AddIntegrationEvent<ChildProfileRemovedDomainEvent, ChildProfileRemoved>(
                    "families.child-profile-removed",
                    removed => new ChildProfileRemoved(removed.FamilyId, removed.ChildId)
                );
    }
}
