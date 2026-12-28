using Brushka.Shared.Policy.Days;
using Brushka.Usage.Application.Status.GetChildStatus;
using Brushka.Usage.Domain.Intervals;
using Brushka.Usage.UnitTests.Intervals;

namespace Brushka.Usage.UnitTests.Status;

public sealed class UsageOfChildOnDayTests
{
    private static readonly FamilyDay _day = new(
        new DateOnly(2027, 1, 4),
        new DateTimeOffset(2027, 1, 3, 23, 0, 0, TimeSpan.Zero),
        new DateTimeOffset(2027, 1, 4, 23, 0, 0, TimeSpan.Zero)
    );
    private readonly Guid _familyId = Guid.NewGuid();
    private readonly Guid _childId = Guid.NewGuid();

    [Test]
    public void IsSatisfiedBy_MatchesIntervalsThatTouchDay_WhenIntervalsDiffer()
    {
        // Arrange
        var earliest = _day.Start.AddMinutes(-15);
        var first = Interval(_familyId, _childId, earliest.AddMilliseconds(1));
        var last = Interval(_familyId, _childId, _day.End.AddMilliseconds(-1));
        var tooEarly = Interval(_familyId, _childId, earliest);
        var tooLate = Interval(_familyId, _childId, _day.End);
        var otherChild = Interval(_familyId, Guid.NewGuid(), _day.Start);
        var otherFamily = Interval(Guid.NewGuid(), _childId, _day.Start);
        var specification = new UsageOfChildOnDay(_familyId, _childId, _day);

        // Act
        var matching = new[] { first, last, tooEarly, tooLate, otherChild, otherFamily }.Where(
            specification.IsSatisfiedBy
        );

        // Assert
        matching.ShouldBe([first, last]);
    }

    private static UsageInterval Interval(Guid familyId, Guid childId, DateTimeOffset startedAt) =>
        TestIntervals.Of(familyId, Guid.NewGuid(), childId, startedAt: startedAt);
}
