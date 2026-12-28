using Brushka.BuildingBlocks.Application.Bootstrap;
using Brushka.Devices.Contracts.Accounts;
using Brushka.Families.Contracts.Children;
using Brushka.Policies.Application.Limits;
using Brushka.Policies.Application.Limits.RemovePolicy;
using Brushka.Policies.Application.Limits.ResetUnlinkedDevice;
using Brushka.Policies.Application.Limits.SavePolicy;
using Brushka.Policies.Contracts.Limits;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Policies.Application.Bootstrap;

public static class PoliciesApplicationBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddPoliciesApplication() =>
            services
                .AddScoped<IPolicyRemoval, RemovePolicyHandler>()
                .AddScoped<IUnlinkedDeviceReset, ResetUnlinkedDeviceHandler>()
                .AddScoped<ISavedPolicyCheck, SavedPolicyCheck>()
                .AddScoped<IChildLimits, ChildLimitsReader>()
                .AddScoped<IChildTimeLeft, ChildTimeLeftEvaluator>()
                .AddIntegrationEventHandler<ChildAccountUnmapped, ResetUnlinkedDeviceHandler>()
                .AddIntegrationEventHandler<ChildProfileRemoved, RemovePolicyHandler>();
    }
}
