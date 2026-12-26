using Brushka.BuildingBlocks.Infrastructure.Bootstrap;
using Brushka.Families.Application;
using Brushka.Families.Application.Callers;
using Brushka.Families.Application.Families;
using Brushka.Families.Domain.Children;
using Brushka.Families.Domain.Families;
using Brushka.Families.Infrastructure.Data;
using Brushka.Families.Infrastructure.Families;
using Brushka.Families.Infrastructure.Members;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Families.Infrastructure.Bootstrap;

public static class FamiliesInfrastructureBootstrap
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddFamiliesInfrastructure()
        {
            services.AddModuleDbContext<FamiliesDbContext>(FamiliesDbContext.Schema, FamiliesModule.Key);
            services.AddRepositories<Family, FamiliesDbContext>();
            services.AddRepositories<ChildProfile, FamiliesDbContext>();
            services.AddScoped<IFamilyCreationLock, AdvisoryFamilyCreationLock>();
            return services.AddScoped<IFamilyMemberships, FamilyMemberships>();
        }
    }
}
