using Brushka.Usage.Application.Intervals;

namespace Brushka.Usage.UnitTests.Intervals;

public sealed class StoredIntervalIdsTests
{
    [Test]
    public void IsSatisfiedBy_MatchesAskedIdsOfDevice_WhenIntervalsDiffer()
    {
        // Arrange
        var familyId = Guid.NewGuid();
        var deviceId = Guid.NewGuid();
        var intervalId = Guid.NewGuid();
        var asked = TestIntervals.Of(familyId, deviceId, Guid.NewGuid(), intervalId);
        var otherDevice = TestIntervals.Of(familyId, Guid.NewGuid(), Guid.NewGuid(), intervalId);
        var otherId = TestIntervals.Of(familyId, deviceId, Guid.NewGuid());
        var specification = new StoredIntervalIds(deviceId, [intervalId]);

        // Act
        var matching = new[] { asked, otherDevice, otherId }.Where(specification.IsSatisfiedBy);

        // Assert
        matching.ShouldBe([asked]);
    }
}
