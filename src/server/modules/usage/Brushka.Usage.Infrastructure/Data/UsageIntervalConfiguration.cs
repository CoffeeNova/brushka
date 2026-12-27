using Brushka.BuildingBlocks.Infrastructure.Data;
using Brushka.Usage.Domain.Intervals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brushka.Usage.Infrastructure.Data;

internal sealed class UsageIntervalConfiguration : IEntityTypeConfiguration<UsageInterval>
{
    public void Configure(EntityTypeBuilder<UsageInterval> builder)
    {
        builder.MapAggregate("usage_intervals");
        // Per PC: with a unique ID across all PCs, one PC could block or probe the IDs of another.
        builder.HasIndex(interval => new { interval.DeviceId, interval.IntervalId }).IsUnique();
        builder.HasIndex(interval => new { interval.ChildId, interval.StartedAt });
    }
}
