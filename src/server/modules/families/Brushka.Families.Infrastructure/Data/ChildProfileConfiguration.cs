using Brushka.BuildingBlocks.Infrastructure.Data;
using Brushka.Families.Domain.Children;
using Brushka.Families.Domain.Families;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brushka.Families.Infrastructure.Data;

internal sealed class ChildProfileConfiguration : IEntityTypeConfiguration<ChildProfile>
{
    public void Configure(EntityTypeBuilder<ChildProfile> builder)
    {
        builder.MapAggregate("child_profiles");
        builder.Property(child => child.DisplayName).HasMaxLength(ChildProfile.DisplayNameMaxLength);
        builder.Property(child => child.Avatar).HasMaxLength(ChildProfile.AvatarMaxLength);
        builder.HasOne<Family>().WithMany().HasForeignKey(child => child.FamilyId).OnDelete(DeleteBehavior.Cascade);
    }
}
