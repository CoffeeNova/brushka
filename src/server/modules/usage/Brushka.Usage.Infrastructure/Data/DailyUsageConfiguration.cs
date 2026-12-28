using Brushka.BuildingBlocks.Infrastructure.Data;
using Brushka.Usage.Domain.Days;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brushka.Usage.Infrastructure.Data;

internal sealed class DailyUsageConfiguration : IEntityTypeConfiguration<DailyUsage>
{
    public void Configure(EntityTypeBuilder<DailyUsage> builder)
    {
        builder.MapAggregate("daily_usage");
        builder
            .HasIndex(day => new
            {
                day.DeviceAccountId,
                day.ChildId,
                day.Date,
            })
            .IsUnique();
        builder.HasIndex(day => new { day.ChildId, day.Date });
    }
}
