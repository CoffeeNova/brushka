using Brushka.Usage.Application.Intervals.RemoveChildUsage;
using Brushka.Usage.Domain.Days;
using Brushka.Usage.UnitTests.Intervals;

namespace Brushka.Usage.UnitTests.Days;

public sealed class DaysOfChildTests
{
    [Test]
    public void IsSatisfiedBy_MatchesDaysOfChildInFamily_WhenDaysDiffer()
    {
        // Arrange
        var familyId = Guid.NewGuid();
        var childId = Guid.NewGuid();
        var own = Day(familyId, childId);
        var otherFamily = Day(Guid.NewGuid(), childId);
        var otherChild = Day(familyId, Guid.NewGuid());
        var specification = new DaysOfChild(familyId, childId);

        // Act
        var matching = new[] { own, otherFamily, otherChild }.Where(specification.IsSatisfiedBy);

        // Assert
        matching.ShouldBe([own]);
    }

    private static DailyUsage Day(Guid familyId, Guid childId) =>
        DailyUsage.Create(TestIntervals.Of(familyId, Guid.NewGuid(), childId), new DateOnly(2027, 1, 4));
}
