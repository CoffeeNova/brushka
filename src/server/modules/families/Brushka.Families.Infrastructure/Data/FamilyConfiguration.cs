using Brushka.BuildingBlocks.Infrastructure.Data;
using Brushka.Families.Domain.Families;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brushka.Families.Infrastructure.Data;

internal sealed class FamilyConfiguration : IEntityTypeConfiguration<Family>
{
    public void Configure(EntityTypeBuilder<Family> builder)
    {
        builder.MapAggregate("families");
        builder.Property(family => family.Name).HasMaxLength(Family.NameMaxLength);
        builder.Property(family => family.TimeZone).HasMaxLength(Family.TimeZoneMaxLength);
        builder
            .HasMany(family => family.Members)
            .WithOne()
            .HasForeignKey(member => member.FamilyId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(family => family.Members).AutoInclude();
    }
}
