using Brushka.BuildingBlocks.Api;
using Brushka.Devices.Api.Accounts;
using Brushka.Devices.Api.Devices;
using Brushka.Devices.Api.Pairing;
using Brushka.Devices.Api.RateLimiting;
using Brushka.Devices.Application.Bootstrap;
using Brushka.Devices.Application.Pairing;
using Brushka.Devices.Infrastructure.Bootstrap;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Devices.Api.Bootstrap;

/// <summary>
/// Registration entry point of the Devices module, called by the host.
/// </summary>
public static class DevicesModuleBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddDevicesModule()
        {
            services
                .AddOptions<PairingOptions>()
                .BindConfiguration(PairingOptions.SectionName)
                .ValidateDataAnnotations()
                .ValidateOnStart();
            return services.AddValidation().AddDevicesApplication().AddDevicesInfrastructure().AddDeviceRateLimits();
        }
    }

    extension(IEndpointRouteBuilder endpoints)
    {
        public IEndpointRouteBuilder MapDevicesEndpoints()
        {
            endpoints.MapGroup(ApiRoutes.V1).MapDeviceEndpoints().MapPairingEndpoints().MapAccountEndpoints();
            return endpoints;
        }
    }
}
