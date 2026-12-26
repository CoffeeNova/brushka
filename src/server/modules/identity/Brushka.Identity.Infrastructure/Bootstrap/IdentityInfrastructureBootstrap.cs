using Brushka.BuildingBlocks.Infrastructure.Bootstrap;
using Brushka.Identity.Application;
using Brushka.Identity.Application.Devices;
using Brushka.Identity.Application.IdentityProvider;
using Brushka.Identity.Application.Parents;
using Brushka.Identity.Application.Parents.IdentifyParent;
using Brushka.Identity.Domain.Devices;
using Brushka.Identity.Domain.Parents;
using Brushka.Identity.Infrastructure.Data;
using Brushka.Identity.Infrastructure.Devices;
using Brushka.Identity.Infrastructure.IdentityProvider;
using Brushka.Identity.Infrastructure.IdentityProvider.Zitadel;
using Brushka.Identity.Infrastructure.Parents;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Brushka.Identity.Infrastructure.Bootstrap;

public static class IdentityInfrastructureBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddIdentityInfrastructure()
        {
            services.AddModuleDbContext<IdentityDbContext>(IdentityDbContext.Schema, IdentityModule.Key);
            services.AddRepositories<Parent, IdentityDbContext>();
            services.AddScoped<IParentLock, AdvisoryParentLock>();
            services.AddRepositories<DeviceIdentity, IdentityDbContext>();
            services.AddScoped<IDeviceIdentityLock, AdvisoryDeviceIdentityLock>();
            services.AddTransient<BackchannelHandler>();
            services
                .AddApiClient(IdentityProviderHttpClient.Name, options =>
                {
                    options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(10);
                    options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(3);
                })
                .AddHttpMessageHandler<BackchannelHandler>();
            services.AddApiClient(IdentityProviderHttpClient.Management).AddHttpMessageHandler<BackchannelHandler>();
            services.AddHybridCache();
            services.AddSingleton<IProviderMetadata, ProviderMetadata>();
            services.AddSingleton<IProviderAvailability, ProviderAvailability>();
            services.AddSingleton<IValidateOptions<IdentityProviderOptions>, IdentityProviderOptionsValidator>();
            services.AddSingleton<IUserInfoClient, OidcUserInfoClient>();
            services.AddSingleton<IValidateOptions<IdentityProviderOptions>, ZitadelKeyValidator>();
            services.AddSingleton<IZitadelManagementTokens, ZitadelManagementTokens>();
            services.AddSingleton<IZitadelClient, ZitadelClient>();
            services.AddSingleton<IIdentityProviderAccounts, ZitadelAccounts>();
            services.AddSingleton<IMachineIdentities, ZitadelMachineIdentities>();
            services.AddSingleton<IDeviceTokens, ZitadelDeviceTokens>();
            return services;
        }
    }
}
