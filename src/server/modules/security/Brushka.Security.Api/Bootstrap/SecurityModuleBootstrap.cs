using Brushka.Security.Application.Bootstrap;
using Brushka.Security.Infrastructure.Bootstrap;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Security.Api.Bootstrap;

/// <summary>
/// Registration entry point of the Security module, called by the host.
/// </summary>
public static class SecurityModuleBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddSecurityModule() => services.AddSecurityApplication().AddSecurityInfrastructure();
    }

    extension(IEndpointRouteBuilder endpoints)
    {
        public IEndpointRouteBuilder MapSecurityEndpoints() => endpoints;
    }
}
