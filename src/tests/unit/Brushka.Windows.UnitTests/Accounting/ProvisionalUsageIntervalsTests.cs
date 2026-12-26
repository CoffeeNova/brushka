using Brushka.Windows.Application.Accounting;
using Brushka.Windows.Domain.Accounting;
using static Brushka.Windows.UnitTests.Sessions.TestSessions;

namespace Brushka.Windows.UnitTests.Accounting;

public class ProvisionalUsageIntervalsTests
{
    private static readonly Guid _run = Guid.NewGuid();

    [Test]
    public void IsSatisfiedBy_ReturnsTrue_WhenIntervalBelongsToRun()
    {
        // Act
        var satisfied = new ProvisionalUsageIntervals(_run).IsSatisfiedBy(Interval(_run));

        // Assert
        satisfied.ShouldBeTrue();
    }

    [Test]
    public void IsSatisfiedBy_ReturnsFalse_WhenIntervalBelongsToAnotherRun()
    {
        // Act
        var satisfied = new ProvisionalUsageIntervals(_run).IsSatisfiedBy(Interval(Guid.NewGuid()));

        // Assert
        satisfied.ShouldBeFalse();
    }

    [Test]
    public void IsSatisfiedBy_ReturnsFalse_WhenIntervalIsNotProvisional()
    {
        // Act
        var satisfied = new ProvisionalUsageIntervals(_run).IsSatisfiedBy(Interval(null));

        // Assert
        satisfied.ShouldBeFalse();
    }

    private static UsageInterval Interval(Guid? run) =>
        new(SidA, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), TimeSpan.FromSeconds(5), run);
}
