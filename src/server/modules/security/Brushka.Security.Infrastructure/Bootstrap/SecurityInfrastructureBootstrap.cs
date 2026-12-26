using Brushka.BuildingBlocks.Infrastructure.Bootstrap;
using Brushka.Security.Application;
using Brushka.Security.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Security.Infrastructure.Bootstrap;

public static class SecurityInfrastructureBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddSecurityInfrastructure() =>
            services.AddModuleDbContext<SecurityDbContext>(SecurityDbContext.Schema, SecurityModule.Key);
    }
}
