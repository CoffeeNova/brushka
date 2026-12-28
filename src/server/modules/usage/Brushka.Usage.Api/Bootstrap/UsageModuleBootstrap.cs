using Brushka.BuildingBlocks.Api;
using Brushka.Usage.Api.RateLimiting;
using Brushka.Usage.Api.Status;
using Brushka.Usage.Api.Sync;
using Brushka.Usage.Application.Bootstrap;
using Brushka.Usage.Infrastructure.Bootstrap;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Usage.Api.Bootstrap;

/// <summary>
/// Registration entry point of the Usage module, called by the host.
/// </summary>
public static class UsageModuleBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddUsageModule() =>
            services.AddValidation().AddUsageApplication().AddUsageInfrastructure().AddUsageRateLimits();
    }

    extension(IEndpointRouteBuilder endpoints)
    {
        public IEndpointRouteBuilder MapUsageEndpoints()
        {
            endpoints.MapGroup(ApiRoutes.V1).MapSyncEndpoints().MapChildStatusEndpoints();
            return endpoints;
        }
    }
}
