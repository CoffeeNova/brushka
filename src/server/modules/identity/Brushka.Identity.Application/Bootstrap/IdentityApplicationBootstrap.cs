using Brushka.Identity.Application.Devices;
using Brushka.Identity.Application.Parents;
using Brushka.Identity.Contracts.Devices;
using Brushka.Identity.Contracts.Parents;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Identity.Application.Bootstrap;

public static class IdentityApplicationBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddIdentityApplication()
        {
            services.AddScoped<IDeviceIdentities, DeviceIdentities>();
            services.AddSingleton<IDevicePublicKeys, DevicePublicKeys>();
            services.AddScoped<IParentProfiles, ParentProfiles>();
            return services;
        }
    }
}
