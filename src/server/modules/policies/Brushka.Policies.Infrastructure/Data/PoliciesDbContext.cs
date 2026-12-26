using Brushka.BuildingBlocks.Application.Callers;
using Brushka.BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Brushka.Policies.Infrastructure.Data;

internal sealed class PoliciesDbContext : ModuleDbContext
{
    public const string Schema = "policies";

    public PoliciesDbContext(DbContextOptions<PoliciesDbContext> options, ICallerContext callerContext)
        : base(options, callerContext) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfiguration(new ChildPolicyConfiguration());
        modelBuilder.ApplyConfiguration(new ChildPolicyVersionConfiguration());
    }
}
