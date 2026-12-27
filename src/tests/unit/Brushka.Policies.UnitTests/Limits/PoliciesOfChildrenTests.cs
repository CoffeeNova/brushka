using Brushka.Policies.Application.Limits;
using Brushka.Policies.Domain.Limits;

namespace Brushka.Policies.UnitTests.Limits;

public sealed class PoliciesOfChildrenTests
{
    [Test]
    public void IsSatisfiedBy_MatchesPoliciesOfChildrenInFamily_WhenPoliciesDiffer()
    {
        // Arrange
        var familyId = Guid.NewGuid();
        var childId = Guid.NewGuid();
        var own = ChildPolicy.Create(familyId, childId);
        var otherFamily = ChildPolicy.Create(Guid.NewGuid(), childId);
        var otherChild = ChildPolicy.Create(familyId, Guid.NewGuid());
        var specification = new PoliciesOfChildren(familyId, [childId]);

        // Act
        var matching = new[] { own, otherFamily, otherChild }.Where(specification.IsSatisfiedBy);

        // Assert
        matching.ShouldBe([own]);
    }
}
