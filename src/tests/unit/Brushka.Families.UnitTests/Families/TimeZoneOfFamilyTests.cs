using Brushka.Families.Application.Families;
using Brushka.Families.Domain.Families;

namespace Brushka.Families.UnitTests.Families;

public sealed class TimeZoneOfFamilyTests
{
    [Test]
    public void IsSatisfiedBy_MatchesOnlyTheFamily_WhenFamiliesDiffer()
    {
        // Arrange
        var own = CreateFamily();
        var other = CreateFamily();
        var specification = new TimeZoneOfFamily(own.Id);

        // Act
        var matching = new[] { own, other }.Where(specification.IsSatisfiedBy);

        // Assert
        matching.ShouldBe([own]);
    }

    private static Family CreateFamily() =>
        Family.Create("Novak", "Europe/Warsaw", Guid.NewGuid()).Value.ShouldBeOfType<Family>();
}
