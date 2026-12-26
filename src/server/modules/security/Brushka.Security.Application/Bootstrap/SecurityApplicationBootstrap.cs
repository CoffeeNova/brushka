using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Security.Application.Bootstrap;

public static class SecurityApplicationBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddSecurityApplication() => services;
    }
}
