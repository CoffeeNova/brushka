using Brushka.Usage.Application.Intervals.RemoveChildUsage;

namespace Brushka.Usage.UnitTests.Intervals;

public sealed class IntervalsOfChildTests
{
    [Test]
    public void IsSatisfiedBy_MatchesIntervalsOfChildInFamily_WhenIntervalsDiffer()
    {
        // Arrange
        var familyId = Guid.NewGuid();
        var childId = Guid.NewGuid();
        var own = TestIntervals.Of(familyId, Guid.NewGuid(), childId);
        var otherFamily = TestIntervals.Of(Guid.NewGuid(), Guid.NewGuid(), childId);
        var otherChild = TestIntervals.Of(familyId, Guid.NewGuid(), Guid.NewGuid());
        var specification = new IntervalsOfChild(familyId, childId);

        // Act
        var matching = new[] { own, otherFamily, otherChild }.Where(specification.IsSatisfiedBy);

        // Assert
        matching.ShouldBe([own]);
    }
}
