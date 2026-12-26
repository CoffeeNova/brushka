using Brushka.Identity.Api.Authentication;
using Brushka.Identity.Api.Devices;
using Brushka.Identity.Application.IdentityProvider;
using Brushka.Identity.Contracts.Devices;
using Brushka.Identity.Infrastructure.IdentityProvider;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Brushka.Identity.Api.Bootstrap;

internal static class DeviceAuthenticationBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddDeviceAuthentication()
        {
            services.AddScoped<DeviceTokenEvents>();
            services.AddAuthentication().AddJwtBearer(DevicePolicies.Scheme, _ => { });
            services
                .AddOptions<JwtBearerOptions>(DevicePolicies.Scheme)
                .Configure<IOptions<IdentityProviderOptions>, IProviderMetadata>(ConfigureBearer);
            services
                .AddAuthorizationBuilder()
                .AddPolicy(DevicePolicies.DeviceToken, policy =>
                    policy
                        .AddAuthenticationSchemes(DevicePolicies.Scheme)
                        .AddRequirements(new CallerIdentityRequirement(DeviceClaims.IdentityType))
                );
            return services;
        }
    }

    private static void ConfigureBearer(
        JwtBearerOptions options,
        IOptions<IdentityProviderOptions> provider,
        IProviderMetadata metadata
    ) => BearerValidation.Configure(options, metadata.Manager, provider.Value.Audience, typeof(DeviceTokenEvents));
}
