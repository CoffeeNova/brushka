using System.ComponentModel.DataAnnotations;

namespace Brushka.Shared.Contracts.Families;

// The avatar limits mirror the domain's ChildProfile limits; shared contracts cannot reference the domain.
public sealed record ChildProfileRequest(
    [property: Required, StringLength(FamilyFields.ChildNameMaxLength, MinimumLength = 1)] string DisplayName,
    [property: StringLength(32, MinimumLength = 1), RegularExpression("^[a-z0-9-]+$")] string? Avatar = null
);
