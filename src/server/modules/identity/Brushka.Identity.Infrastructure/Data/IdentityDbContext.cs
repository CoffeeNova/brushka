using Brushka.BuildingBlocks.Application.Callers;
using Brushka.BuildingBlocks.Infrastructure.Data;
using Brushka.Identity.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Brushka.Identity.Infrastructure.Data;

internal sealed class IdentityDbContext : ModuleDbContext
{
    public const string Schema = "identity";

    public IdentityDbContext(DbContextOptions<IdentityDbContext> options, ICallerContext callerContext)
        : base(options, callerContext) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfiguration(new ParentConfiguration());
        modelBuilder.ApplyConfiguration(new DeviceIdentityConfiguration());
    }
}
