using System.ComponentModel.DataAnnotations;

namespace Brushka.Shared.Contracts.Families;

public sealed record CreateFamilyRequest(
    [property: Required, StringLength(FamilyFields.NameMaxLength)] string Name,
    [property: Required, StringLength(FamilyFields.TimeZoneMaxLength)] string TimeZone
);
