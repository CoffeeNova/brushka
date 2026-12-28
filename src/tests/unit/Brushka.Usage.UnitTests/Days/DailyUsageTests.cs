using Brushka.Usage.Domain.Days;
using Brushka.Usage.UnitTests.Intervals;

namespace Brushka.Usage.UnitTests.Days;

public sealed class DailyUsageTests
{
    private readonly DailyUsage _day = DailyUsage.Create(
        TestIntervals.Create(DateTimeOffset.UnixEpoch, 1),
        new DateOnly(2027, 1, 4)
    );

    [Test]
    public void Add_SumsMilliseconds_WhenCalledTwice()
    {
        // Arrange
        _day.Add(100);

        // Act
        _day.Add(50);

        // Assert
        _day.DurationMilliseconds.ShouldBe(150);
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void Add_Throws_WhenValueIsNotPositive(long milliseconds)
    {
        // Act and Assert
        Should.Throw<ArgumentOutOfRangeException>(() => _day.Add(milliseconds));
    }
}
