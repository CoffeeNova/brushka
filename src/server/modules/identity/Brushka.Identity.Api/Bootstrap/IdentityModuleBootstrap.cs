using Brushka.BuildingBlocks.Api;
using Brushka.Identity.Api.Pages;
using Brushka.Identity.Api.Parents;
using Brushka.Identity.Application.Bootstrap;
using Brushka.Identity.Application.IdentityProvider;
using Brushka.Identity.Infrastructure.Bootstrap;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Identity.Api.Bootstrap;

/// <summary>
/// Registration entry point of the Identity module, called by the host.
/// </summary>
public static class IdentityModuleBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddIdentityModule() =>
            services
                .AddValidation()
                .AddIdentityProviderOptions()
                .AddIdentityApplication()
                .AddIdentityInfrastructure()
                .AddParentAuthentication()
                .AddDeviceAuthentication();

        private IServiceCollection AddIdentityProviderOptions()
        {
            services
                .AddOptions<IdentityProviderOptions>()
                .BindConfiguration(IdentityProviderOptions.SectionName)
                .ValidateOnStart();
            return services;
        }
    }

    extension(IEndpointRouteBuilder endpoints)
    {
        public IEndpointRouteBuilder MapIdentityEndpoints()
        {
            endpoints.MapGroup(ApiRoutes.V1).MapParentEndpoints();
            return endpoints;
        }
    }

    extension(IApplicationBuilder app)
    {
        // Sets the security headers and the page culture before the endpoint renders; the culture is async-local, so an
        // endpoint or an endpoint filter could not pass it on to the result execution.
        public IApplicationBuilder UseIdentityPages() =>
            app.UseWhen(
                context => IdentityPages.Routes.Any(route => context.Request.Path.StartsWithSegments(route)),
                pages =>
                {
                    pages.UseMiddleware<SecurityHeadersMiddleware>();
                    pages.UseRequestLocalization(PageLocalization.Options);
                }
            );
    }
}
