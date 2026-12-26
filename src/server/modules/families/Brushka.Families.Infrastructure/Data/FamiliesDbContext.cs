using Brushka.BuildingBlocks.Application.Callers;
using Brushka.BuildingBlocks.Infrastructure.Data;
using Brushka.BuildingBlocks.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;

namespace Brushka.Families.Infrastructure.Data;

internal sealed class FamiliesDbContext : ModuleDbContext
{
    public const string Schema = "families";

    public FamiliesDbContext(DbContextOptions<FamiliesDbContext> options, ICallerContext callerContext)
        : base(options, callerContext) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.AddOutbox();
        modelBuilder.ApplyConfiguration(new FamilyConfiguration());
        modelBuilder.ApplyConfiguration(new FamilyMemberConfiguration());
        modelBuilder.ApplyConfiguration(new ChildProfileConfiguration());
    }
}
