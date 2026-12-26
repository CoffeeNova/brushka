using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Realtime.Application.Bootstrap;

public static class RealtimeApplicationBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddRealtimeApplication() => services;
    }
}
