using Brushka.Shared.Policy.Days;
using Brushka.Usage.Domain.Days;
using Brushka.Usage.UnitTests.Intervals;

namespace Brushka.Usage.UnitTests.Days;

public sealed class DaySharesTests
{
    private const long FiveMinutes = 300_000;

    [Test]
    public void Of_ReturnsOneDay_WhenIntervalIsInside()
    {
        // Act
        var shares = Shares(new DateTimeOffset(2027, 1, 4, 12, 0, 0, TimeSpan.Zero));

        // Assert
        shares.ShouldBe([new DayShare(new DateOnly(2027, 1, 4), FiveMinutes)]);
    }

    [Test]
    public void Of_SplitsAtFamilyMidnight_WhenIntervalCrossesIt()
    {
        // Act
        var shares = Shares(new DateTimeOffset(2027, 1, 3, 22, 58, 0, TimeSpan.Zero));

        // Assert
        shares.ShouldBe([
            new DayShare(new DateOnly(2027, 1, 3), 120_000),
            new DayShare(new DateOnly(2027, 1, 4), 180_000),
        ]);
    }

    [Test]
    public void Of_ReturnsOneDay_WhenIntervalEndsAtMidnight()
    {
        // Act
        var shares = Shares(new DateTimeOffset(2027, 1, 3, 22, 55, 0, TimeSpan.Zero));

        // Assert
        shares.ShouldBe([new DayShare(new DateOnly(2027, 1, 3), FiveMinutes)]);
    }

    [Test]
    public void Of_SplitsAtFamilyMidnight_WhenDayHas23Hours()
    {
        // Act
        var shares = Shares(new DateTimeOffset(2027, 3, 28, 21, 58, 0, TimeSpan.Zero));

        // Assert
        shares.ShouldBe([
            new DayShare(new DateOnly(2027, 3, 28), 120_000),
            new DayShare(new DateOnly(2027, 3, 29), 180_000),
        ]);
    }

    [Test]
    public void Of_ReturnsUnknownTimeZone_WhenIdIsUnknown()
    {
        // Arrange
        var interval = TestIntervals.Create(DateTimeOffset.UnixEpoch, FiveMinutes);

        // Act
        var result = DayShares.Of(interval, "Mars/Olympus");

        // Assert
        result.Value.ShouldBe(new UnknownTimeZoneError("Mars/Olympus"));
    }

    private static IReadOnlyList<DayShare> Shares(DateTimeOffset startedAt)
    {
        var result = DayShares.Of(TestIntervals.Create(startedAt, FiveMinutes), "Europe/Berlin");
        return result.Value.ShouldBeOfType<DayShareList>().Shares;
    }
}
