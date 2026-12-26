using Brushka.BuildingBlocks.Application.Callers;
using Brushka.BuildingBlocks.Infrastructure.Data;
using Brushka.BuildingBlocks.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;

namespace Brushka.Devices.Infrastructure.Data;

internal sealed class DevicesDbContext : ModuleDbContext
{
    public const string Schema = "devices";

    public DevicesDbContext(DbContextOptions<DevicesDbContext> options, ICallerContext callerContext)
        : base(options, callerContext) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfiguration(new DeviceConfiguration());
        modelBuilder.ApplyConfiguration(new PairingRequestConfiguration());
        modelBuilder.ApplyConfiguration(new DeviceAccountConfiguration());
        modelBuilder.AddOutbox();
    }
}
