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
        // ADR-0010, sync on the server.
        builder.HasIndex(interval => new { interval.DeviceId, interval.IntervalId }).IsUnique();
        builder.HasIndex(interval => new { interval.ChildId, interval.StartedAt });
    }
}
