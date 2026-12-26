using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Usage.Application.Bootstrap;

public static class UsageApplicationBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddUsageApplication() => services;
    }
}
