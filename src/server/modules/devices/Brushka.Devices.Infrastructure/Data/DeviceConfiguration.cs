using Brushka.BuildingBlocks.Infrastructure.Data;
using Brushka.Devices.Domain.Devices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brushka.Devices.Infrastructure.Data;

internal sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.MapAggregate("devices");
        builder.Property<uint>("Version").IsRowVersion();
        builder.Property(device => device.Name).HasMaxLength(Device.NameMaxLength);
        builder.Property(device => device.Platform).HasConversion<string>();
        builder.Property(device => device.OsVersion).HasMaxLength(ClientVersions.OsVersionMaxLength);
        builder.Property(device => device.ClientVersion).HasMaxLength(ClientVersions.ClientVersionMaxLength);
        builder.HasIndex(device => device.FamilyId);
    }
}
