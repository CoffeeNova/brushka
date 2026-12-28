using Brushka.Families.Application.Children;
using Brushka.Families.Domain.Children;

namespace Brushka.Families.UnitTests.Children;

public sealed class ChildIdsOfFamilyTests
{
    [Test]
    public void IsSatisfiedBy_MatchesListedChildrenOfFamily_WhenChildrenDiffer()
    {
        // Arrange
        var familyId = Guid.NewGuid();
        var own = CreateChild(familyId);
        var otherFamily = CreateChild(Guid.NewGuid());
        var notListed = CreateChild(familyId);
        var specification = new ChildIdsOfFamily(familyId, [own.Id, otherFamily.Id]);

        // Act
        var matching = new[] { own, otherFamily, notListed }.Where(specification.IsSatisfiedBy);

        // Assert
        matching.ShouldBe([own]);
    }

    private static ChildProfile CreateChild(Guid familyId) =>
        ChildProfile.Create(familyId, "Anna", "fox").Value.ShouldBeOfType<ChildProfile>();
}
