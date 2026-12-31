namespace Brushka.Shared.Contracts.Families;

// These limits mirror the domain's Family and ChildProfile limits; shared contracts cannot reference the domain.
public static class FamilyFields
{
    public const int NameMaxLength = 60;

    public const int TimeZoneMaxLength = 64;

    public const int ChildNameMaxLength = 40;
}
