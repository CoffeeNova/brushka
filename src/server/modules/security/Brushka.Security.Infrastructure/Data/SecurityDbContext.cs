using Brushka.BuildingBlocks.Application.Callers;
using Brushka.BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Brushka.Security.Infrastructure.Data;

internal sealed class SecurityDbContext : ModuleDbContext
{
    public const string Schema = "security";

    public SecurityDbContext(DbContextOptions<SecurityDbContext> options, ICallerContext callerContext)
        : base(options, callerContext) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.HasDefaultSchema(Schema);
}
