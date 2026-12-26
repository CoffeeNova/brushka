using Brushka.Realtime.Application.Bootstrap;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Realtime.Api.Bootstrap;

/// <summary>
/// Registration entry point of the Realtime module, called by the host.
/// </summary>
public static class RealtimeModuleBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddRealtimeModule() => services.AddRealtimeApplication();
    }

    extension(IEndpointRouteBuilder endpoints)
    {
        public IEndpointRouteBuilder MapRealtimeEndpoints() => endpoints;
    }
}
