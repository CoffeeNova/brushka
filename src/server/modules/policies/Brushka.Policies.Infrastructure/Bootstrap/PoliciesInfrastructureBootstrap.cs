using Brushka.BuildingBlocks.Infrastructure.Bootstrap;
using Brushka.Policies.Application;
using Brushka.Policies.Domain.Limits;
using Brushka.Policies.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Policies.Infrastructure.Bootstrap;

public static class PoliciesInfrastructureBootstrap
{
    private const string PolicyIndex = "ix_child_policies_child_id";
    private const string VersionIndex = "ix_child_policy_versions_child_id_version";

    extension(IServiceCollection services)
    {
        public IServiceCollection AddPoliciesInfrastructure()
        {
            services.AddModuleDbContext<PoliciesDbContext>(PoliciesDbContext.Schema, PoliciesModule.Key);
            services.AddRepositories<ChildPolicy, PoliciesDbContext>();
            services.AddRepositories<ChildPolicyVersion, PoliciesDbContext>();
            return services.AddModuleCommits<PoliciesDbContext>(PoliciesModule.Key, PolicyIndex, VersionIndex);
        }
    }
}
