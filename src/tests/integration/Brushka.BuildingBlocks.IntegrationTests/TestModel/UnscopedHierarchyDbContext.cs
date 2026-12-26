using Brushka.BuildingBlocks.Application.Callers;
using Brushka.BuildingBlocks.Domain;
using Brushka.BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Brushka.BuildingBlocks.IntegrationTests.TestModel;

// A TPH hierarchy whose root is not family-owned but whose only derived type is: the family filter would never apply.
public sealed class UnscopedHierarchyDbContext : ModuleDbContext
{
    public const string Schema = "unscoped_test";

    public UnscopedHierarchyDbContext(
        DbContextOptions<UnscopedHierarchyDbContext> options,
        ICallerContext callerContext
    )
        : base(options, callerContext) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.Entity<UnscopedRoot>().HasKey(e => e.Id);
        modelBuilder.Entity<FamilyOwnedLeaf>();
    }
}

public class UnscopedRoot
{
    public Guid Id { get; init; }
}

public sealed class FamilyOwnedLeaf : UnscopedRoot, IFamilyOwned
{
    public Guid FamilyId { get; init; }
}
